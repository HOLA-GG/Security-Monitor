using SecurityMonitorAgent.Models;
using SecurityMonitor.Shared.Models;

namespace SecurityMonitorAgent.Services.Interfaces;

public interface IHeartbeatService
{
    Task<HeartbeatResponse?> SendHeartbeatAsync(HeartbeatPayload payload);
}
