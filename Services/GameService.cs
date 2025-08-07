using System.Threading.Tasks;
using Grpc.Core;
using Pb; // ← 여기! 대문자로 맞춰야 함 (proto package명과 동일)
using MySql.Data.MySqlClient;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace GrpcService1.Services // ← 프로젝트명.Services (csproj/폴더명에 맞춰 수정)
{
    public class GameService : Pb.GameService.GameServiceBase
    {
        // MySQL 연결 문자열 (수정 필요)
        private readonly string _connString = "Server=localhost;Database=user;Uid=root;Pwd=7815;";
        // 핸들러 컨테이너
        private readonly ServiceContainer _services;

        public GameService(ServiceContainer services)
        {
            _services = services;
        }
        #region 로그인 / 회원가입

        public override Task<Response> SendLogin(LoginRequest request, ServerCallContext context)
            => _services.User.HandleLoginAsync(request, context);

        public override Task<Response> SendRegister(RegisterRequest request, ServerCallContext context)
            => _services.User.HandleRegisterAsync(request, context);

        #endregion

        #region 초기 보상

        public override Task<Response> SendFirstReward(RequestFirstReward request, ServerCallContext context)
            => _services.Reward.HandleFirstRewardAsync(request, context);

        #endregion

        #region 유저 재화

        public override Task<Response> SendWalletInfo(RequestWalletInfo request, ServerCallContext context)
            => _services.Wallet.HandleWalletInfoAsync(request, context);

        #endregion

        #region 유저 군단

        public override Task<Response> SendArmyInfo(RequestArmyInfo request, ServerCallContext context)
            => _services.Army.HandleArmyInfoAsync(request, context);

        #endregion

    }
}