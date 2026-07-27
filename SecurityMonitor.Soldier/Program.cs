using SecurityMonitorAgent.Services.Implementations;
using SecurityMonitorAgent.Services.Interfaces;
using SecurityMonitorAgent.Workers;
using Serilog;

namespace SecurityMonitorAgent;

public class Program
{
    public static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File("logs/soldier-.txt", rollingInterval: RollingInterval.Day)
            .Enrich.FromLogContext()
            .CreateLogger();

        try
        {
            var builder = Host.CreateApplicationBuilder(args);

            builder.Services.AddSerilog();

            builder.Services.AddWindowsService(options =>
            {
                options.ServiceName = "Security Monitor Soldier";
            });

            var heartbeatUrl = builder.Configuration.GetValue<string>("AgentSettings:HeartbeatEndpointUrl")
                               ?? "http://localhost:5000/api/heartbeat";
            var uri = new Uri(heartbeatUrl);
            var baseUrl = $"{uri.Scheme}://{uri.Host}:{uri.Port}";

            builder.Services.AddHttpClient("HeartbeatClient", client =>
            {
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            builder.Services.AddSingleton<INetworkMonitorService, NetworkMonitorService>();
            builder.Services.AddSingleton<IGeoLocationService, GeoLocationService>();
            builder.Services.AddSingleton<ILocalStorageService, LocalStorageService>();
            builder.Services.AddSingleton<IHeartbeatService, HeartbeatService>();
            builder.Services.AddHostedService<CommanderDiscoveryService>();
            builder.Services.AddHostedService<AgentWorker>();

            var host = builder.Build();
            host.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Host terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
