
using Grpc.Core;
using MySql.Data.MySqlClient;
using Pb;

namespace GrpcService1.Services;

public class FirstRewardServiceHandler
{
    private readonly MySqlConnection _conn;

    public FirstRewardServiceHandler(MySqlConnection conn)
    {
        _conn = conn;
    }

    public async Task<Response> HandleFirstRewardAsync(RequestFirstReward request, ServerCallContext context)
    {
        // 1. 메타데이터에서 토큰 읽기
            var token = context.RequestHeaders.GetValue("user_id")?.Replace("Bearer ", "");
            try
            {
                using (var conn = _conn)
                {
                    await conn.OpenAsync();
                    // 접속했으면 뭐 하나라도 줌 아니면 없음
                    var armyCmd = new MySqlCommand("SELECT COUNT(*) FROM user_army WHERE user_id=@uid", conn);
                    armyCmd.Parameters.AddWithValue("@uid", token);
                    var exists = System.Convert.ToInt32(await armyCmd.ExecuteScalarAsync());
                    if (exists < 1)
                    {
                        // 유닛 하나 주기
                        var insertArmyCmd = new MySqlCommand(
                            "INSERT INTO user_army (user_id, soldier_id) VALUES (@uid, @solid); SELECT LAST_INSERT_ID();",
                            conn);
                        insertArmyCmd.Parameters.AddWithValue("@uid", token);
                        insertArmyCmd.Parameters.AddWithValue("@solid", 10000001);
                        await insertArmyCmd.ExecuteNonQueryAsync();

                        var insertWalletCmd = new MySqlCommand("INSERT INTO user_wallet (user_id, gold) VALUES (@uid, @gold); SELECT LAST_INSERT_ID()", conn);
                        insertWalletCmd.Parameters.AddWithValue("@uid", token);
                        insertWalletCmd.Parameters.AddWithValue("@gold", 10000);
                        await insertWalletCmd.ExecuteNonQueryAsync();
                        return new Response() { Result = (int)E_RESULT.SUCCESS, Message = "초기 보상 지급 완료" };
                    }
                    else
                    {
                        return new Response() { Result = (int)E_RESULT.FAIL, Message = "이미 지급이 완료됨" };
                    }
                }
            }
            catch (System.Exception ex)
            {
                return new Response() { Result = (int)E_RESULT.FAIL, Message = $"DB 에러: {ex.ToString()}" };
            }
    }
    
}