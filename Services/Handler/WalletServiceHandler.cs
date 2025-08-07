using Grpc.Core;
using MySql.Data.MySqlClient;
using Pb;

namespace GrpcService1.Services;

public class WalletServiceHandler
{
    private readonly MySqlConnection _conn;

    public WalletServiceHandler(MySqlConnection conn)
    {
        _conn = conn;
    }

    public async Task<Response> HandleWalletInfoAsync(RequestWalletInfo request, ServerCallContext context)
    {
        // 1. 메타데이터에서 토큰 읽기
        var token = context.RequestHeaders.GetValue("user_id")?.Replace("Bearer ", "");

        // 2. 토큰 검증 및 user_id 등 파싱
        try
        {
            using (var conn = _conn)
            {
                await conn.OpenAsync();
                var selectCmd = new MySqlCommand("SELECT user_id, gold, stardust, diamond FROM user_wallet WHERE user_id=@uid", conn);
                selectCmd.Parameters.AddWithValue("@uid", token);

                using (var rdr = await selectCmd.ExecuteReaderAsync())
                {
                    if (await rdr.ReadAsync())
                    {
                        var dbUid = rdr.GetString(rdr.GetOrdinal("user_id"));
                        if (dbUid == token) // 실제 서비스는 해시로 비교!
                        {
                            var userWallet = new WalletInfoRes()
                            {
                                Wallet = new Wallet()
                                {
                                    Gold = rdr.GetInt32(rdr.GetOrdinal("gold")),
                                    Stardust = rdr.GetInt32(rdr.GetOrdinal("stardust")),
                                    Diamond = rdr.GetInt32(rdr.GetOrdinal("diamond"))
                                }
                            };
                            return new Response() { Result = (int)E_RESULT.SUCCESS, Message = "재화 정보 요청 처리 성공", WalletInfoRes = userWallet };
                        }
                        else
                        {
                            return new Response { Result = (int)E_RESULT.FAIL, Message = "토큰 에러" };
                        }
                    }
                    else
                    {
                        return new Response { Result = (int)E_RESULT.FAIL, Message = "DB 에러 인덱스 없음" };
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            return new Response { Result = (int)E_RESULT.FAIL, Message = $"DB 에러: {ex.Message}" };
        }
    }
}