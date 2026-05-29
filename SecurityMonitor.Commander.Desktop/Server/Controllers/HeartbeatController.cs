using Microsoft.AspNetCore.Mvc;
using SecurityMonitor.Commander.Services;
using SecurityMonitor.Shared.Models;
using SecurityMonitor.Shared.Helpers;
using SecurityMonitor.Commander.Desktop;
using SecurityMonitor.Commander.Desktop.Server;
using System.Text.Json;
using System;

namespace SecurityMonitor.Commander.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HeartbeatController : ControllerBase
    {
        private readonly SoldierRegistryService _registryService;
        private readonly CommanderServerHost _serverHost;

        public HeartbeatController(SoldierRegistryService registryService, CommanderServerHost serverHost)
        {
            _registryService = registryService;
            _serverHost = serverHost;
        }

        [HttpPost]
        public IActionResult Post([FromBody] SecurePayload payload)
        {
            if (payload == null || string.IsNullOrEmpty(payload.Data))
            {
                return BadRequest("Invalid secure payload.");
            }

            // 1. Verificar integridad (HMAC-SHA256) - Estilo Cisco
            var expectedSignature = CryptoService.GenerateHmac(payload.Data);
            if (payload.Signature != expectedSignature)
            {
                return Unauthorized("Firma de seguridad no válida (Posible manipulación de tráfico).");
            }

            // 2. Prevenir Ataque de Replay (Anti-Replay)
            var nowTicks = DateTime.UtcNow.Ticks;
            var timeDiff = TimeSpan.FromTicks(Math.Abs(nowTicks - payload.TimestampTicks));
            if (timeDiff.TotalMinutes > 5)
            {
                return Unauthorized("Mensaje expirado (Ataque de Replay detectado).");
            }

            // 3. Desencriptar (AES-256)
            try
            {
                var json = CryptoService.DecryptTraffic(payload.Data);
                var heartbeat = JsonSerializer.Deserialize<HeartbeatDto>(json);

                if (heartbeat == null || string.IsNullOrEmpty(heartbeat.MachineName))
                {
                    return BadRequest("Datos desencriptados inválidos.");
                }

                _registryService.RegisterHeartbeat(heartbeat);
                StaticLog.LogHeartbeat(heartbeat);

                // Retornar configuración del comandante para geocercas dinámicas y centralizadas
                var response = new HeartbeatResponse
                {
                    AuthorizedNetwork = _serverHost.AuthorizedSsid,
                    BaseLatitude = _serverHost.BaseLatitude,
                    BaseLongitude = _serverHost.BaseLongitude,
                    AllowedRadiusMeters = _serverHost.AllowedRadius
                };

                return Ok(response);
            }
            catch (Exception)
            {
                return Unauthorized("Error al desencriptar el paquete (Clave incorrecta).");
            }
        }
    }
}
