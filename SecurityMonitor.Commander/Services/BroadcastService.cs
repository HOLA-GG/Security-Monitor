using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SecurityMonitor.Commander.Services
{
    /// <summary>
    /// Transmite la presencia del Comandante en la red mediante UDP Broadcast.
    /// El Soldado escucha este broadcast y se auto-configura para reportarse.
    /// Puerto UDP: 47777
    /// Mensaje: "SECURITY_MONITOR_COMMANDER:http://[IP]:5000"
    /// </summary>
    public class BroadcastService : BackgroundService
    {
        private readonly ILogger<BroadcastService> _logger;
        private readonly Microsoft.Extensions.Configuration.IConfiguration _configuration;
        private const int BroadcastPort = 47777;
        private const string MagicHeader = "SECURITY_MONITOR_COMMANDER:";

        public BroadcastService(ILogger<BroadcastService> logger, Microsoft.Extensions.Configuration.IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var serverPort = _configuration.GetValue<int>("AgentSettings:ServerPort", 5001);
            _logger.LogInformation("BroadcastService iniciado. Transmitiendo presencia en UDP:{Port} con URL puerto {WebPort}", BroadcastPort, serverPort);

            using var udpClient = new UdpClient();
            udpClient.EnableBroadcast = true;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var myIp = GetLocalIpAddress();
                    var message = $"{MagicHeader}http://{myIp}:{serverPort}";
                    var data = Encoding.UTF8.GetBytes(message);

                    // Broadcast a toda la subred
                    var endpoint = new IPEndPoint(IPAddress.Broadcast, BroadcastPort);
                    await udpClient.SendAsync(data, data.Length, endpoint);

                    _logger.LogDebug("Broadcast enviado: {Message}", message);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error enviando broadcast UDP.");
                }

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        private static string GetLocalIpAddress()
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
            try
            {
                socket.Connect("8.8.8.8", 65530);
                if (socket.LocalEndPoint is IPEndPoint endPoint)
                    return endPoint.Address.ToString();
            }
            catch { }
            return "127.0.0.1";
        }
    }
}
