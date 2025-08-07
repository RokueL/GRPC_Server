using Grpc.Core;
using MySql.Data.MySqlClient;
using Pb;

namespace GrpcService1.Services;

public class ArmyServiceHandler
{
    private readonly MySqlConnection _conn;

    public ArmyServiceHandler(MySqlConnection conn)
    {
        _conn = conn;
    }

    public async Task<Response> HandleArmyInfoAsync(RequestArmyInfo request, ServerCallContext context)
    {
        // 1. 메타데이터에서 토큰 읽기
        var token = context.RequestHeaders.GetValue("user_id")?.Replace("Bearer ", "");

        try
        {
            using (var conn = _conn)
            {
                await conn.OpenAsync();

                // ✅ 군단 테이블 쿼리 수정
                var selectCmd = new MySqlCommand(@"SELECT soldier_id, soldier_amount, soldier_reinforce, soldier_upgrade
                FROM user_army 
                WHERE user_id = @uid", conn);
                selectCmd.Parameters.AddWithValue("@uid", token);

                using (var rdr = await selectCmd.ExecuteReaderAsync())
                {
                    var armies = new List<Army>();

                    while (await rdr.ReadAsync())
                    {
                        armies.Add(new Army
                        {
                            SoliderId = rdr.GetInt32(rdr.GetOrdinal("soldier_id")),
                            SoliderAmount = rdr.GetInt32(rdr.GetOrdinal("soldier_amount")),
                            SoliderReinforce = rdr.GetInt32(rdr.GetOrdinal("soldier_reinforce")),
                            SoliderUpgrade = rdr.GetInt32(rdr.GetOrdinal("soldier_upgrade"))
                        });
                    }

                    if (armies.Count == 0)
                    {
                        return new Response { Result = (int)E_RESULT.FAIL, Message = "군단 정보 없음" };
                    }

                    var userArmy = new ArmyInfoRes();
                    userArmy.Armies.AddRange(armies); // ✅ repeated 필드에 리스트 추가

                    return new Response
                    {
                        Result = (int)E_RESULT.SUCCESS,
                        Message = "군단 정보 요청 처리 성공",
                        ArmyInfoRes = userArmy
                    };
                }
            }
        }
        catch (Exception ex)
        {
            return new Response { Result = (int)E_RESULT.FAIL, Message = $"DB 에러: {ex.Message}" };
        }
    }
    
}