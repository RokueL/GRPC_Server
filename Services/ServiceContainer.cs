namespace GrpcService1.Services;

public class ServiceContainer
{
    public UserServiceHandler User { get; }
    public WalletServiceHandler Wallet { get; }
    public ArmyServiceHandler Army { get; }
    public FirstRewardServiceHandler Reward { get; }
    
    
    public ServiceContainer(
        UserServiceHandler user,
        WalletServiceHandler wallet,
        ArmyServiceHandler army,
        FirstRewardServiceHandler reward
    )
    {
        User = user;
        Wallet = wallet;
        Army = army;
        Reward = reward;
    }
}