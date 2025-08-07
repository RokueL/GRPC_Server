using GrpcService1.Services;
using MySql.Data.MySqlClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<MySqlConnection>(provider =>
    new MySqlConnection(builder.Configuration.GetConnectionString("Default")!));


builder.Services.AddScoped<UserServiceHandler>();
builder.Services.AddScoped<WalletServiceHandler>();
builder.Services.AddScoped<ArmyServiceHandler>();
builder.Services.AddScoped<FirstRewardServiceHandler>();
builder.Services.AddScoped<ServiceContainer>();
builder.Services.AddGrpc();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.MapGrpcService<GameService>();
app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client. To learn how to create a client, visit: https://go.microsoft.com/fwlink/?linkid=2086909");

app.Run();