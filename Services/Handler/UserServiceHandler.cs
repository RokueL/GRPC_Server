using System.Security.Cryptography;
using System.Text.RegularExpressions;

using Grpc.Core;
using MySql.Data.MySqlClient;
using Pb;

namespace GrpcService1.Services;

public class UserServiceHandler
{
    private readonly MySqlConnection _conn;

    public UserServiceHandler(MySqlConnection conn)
    {
        _conn = conn;
    }

    public async Task<Response> HandleLoginAsync(LoginRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            return new Response { Result = (int)E_RESULT.FAIL, Message = "이메일/비밀번호를 입력해주세요" };

        try
        {
            using (var conn = _conn)
            {
                await conn.OpenAsync();
                var selectCmd = new MySqlCommand("SELECT user_id, nickname, user_token, email, reg_date, password FROM user WHERE email=@em", conn);
                selectCmd.Parameters.AddWithValue("@em", request.Email);

                using (var rdr = await selectCmd.ExecuteReaderAsync())
                {
                    if (await rdr.ReadAsync())
                    {
                        var dbPw = rdr.GetString(rdr.GetOrdinal("password"));
                        if (dbPw == request.Password) // 실제 서비스는 해시로 비교!
                        {
                            var user = new UserInfoRes
                            {
                                User = new User()
                                {
                                    UserId = rdr.GetInt32(rdr.GetOrdinal("user_id")),
                                    Nickname = rdr.GetString(rdr.GetOrdinal("nickname")),
                                    Email = rdr.GetString(rdr.GetOrdinal("email")),
                                    RegDate = rdr.GetDateTime(rdr.GetOrdinal("reg_date")).ToString("yyyy-MM-dd HH:mm:ss"),
                                    UserToken = rdr.GetString(rdr.GetOrdinal("user_token"))
                                }
                            };

                            return new Response { Result = (int)E_RESULT.SUCCESS, Message = "로그인 성공", UserInfoRes = user };
                        }
                        else
                        {
                            return new Response { Result = (int)E_RESULT.FAIL, Message = "비밀번호 불일치" };
                        }
                    }
                    else
                    {
                        return new Response { Result = (int)E_RESULT.FAIL, Message = "존재하지 않는 이메일" };
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            return new Response { Result = (int)E_RESULT.FAIL, Message = $"DB 에러: {ex.Message}" };
        }
    }

    public async Task<Response> HandleRegisterAsync(RegisterRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            return new Response { Result = (int)E_RESULT.SUCCESS, Message = "모든 값을 입력해주세요" };

        try
        {
            using (var conn = _conn)
            {
                await conn.OpenAsync();
                // 이메일 중복 체크
                var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM user WHERE email=@em", conn);
                checkCmd.Parameters.AddWithValue("@em", request.Email);
                var exists = System.Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                if (exists > 0)
                    return new Response { Result = (int)E_RESULT.FAIL, Message = "이미 존재하는 이메일" };
                // 이메일 형식 체크
                if (!Regex.IsMatch(request.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return new Response { Result = (int)E_RESULT.FAIL, Message = "이메일 형식이 올바르지 않습니다." };

                // 회원가입
                // 1. 랜덤 토큰 생성 (Base64로)
                byte[] randomBytes = new byte[32];
                RandomNumberGenerator.Fill(randomBytes);
                string userToken = Convert.ToBase64String(randomBytes);

                var insertCmd = new MySqlCommand(
                    "INSERT INTO user (email, password, user_token) VALUES ( @em, @pw, @ut); SELECT LAST_INSERT_ID();",
                    conn);
                insertCmd.Parameters.AddWithValue("@em", request.Email);
                insertCmd.Parameters.AddWithValue("@pw", request.Password);
                insertCmd.Parameters.AddWithValue("@ut", userToken);


                var userIdObj = await insertCmd.ExecuteScalarAsync();
                var userId = System.Convert.ToInt32(userIdObj);

                // 2. guest + user_id로 nickname 업데이트
                string guestNickname = $"guest{userId}";
                var updateCmd = new MySqlCommand("UPDATE user SET nickname=@nn WHERE user_id=@id", conn);
                updateCmd.Parameters.AddWithValue("@nn", guestNickname);
                updateCmd.Parameters.AddWithValue("@id", userId);
                await updateCmd.ExecuteNonQueryAsync();

                // 유저 정보 반환
                var selectCmd = new MySqlCommand("SELECT user_id, nickname, email, reg_date, user_token FROM user WHERE user_id=@id", conn);
                selectCmd.Parameters.AddWithValue("@id", userId);

                using (var rdr = await selectCmd.ExecuteReaderAsync())
                {
                    if (await rdr.ReadAsync())
                    {
                        var user = new UserInfoRes
                        {
                            User = new User()
                            {
                                UserId = rdr.GetInt32(rdr.GetOrdinal("user_id")),
                                Nickname = rdr.GetString(rdr.GetOrdinal("nickname")),
                                Email = rdr.GetString(rdr.GetOrdinal("email")),
                                RegDate = rdr.GetDateTime(rdr.GetOrdinal("reg_date")).ToString("yyyy-MM-dd HH:mm:ss"),
                                UserToken = rdr.GetString(rdr.GetOrdinal("user_token"))
                            }
                        };

                        return new Response { Result = (int)E_RESULT.SUCCESS, Message = "회원가입 성공", UserInfoRes = user };
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            return new Response { Result = (int)E_RESULT.FAIL, Message = $"DB 에러: {ex.Message}" };
        }

        return new Response { Result = (int)E_RESULT.FAIL, Message = "알 수 없는 에러" };
    }
}