namespace SecurityMonitor.Shared.Models
{
    public class HeartbeatResponse
    {
        public string AuthorizedNetwork { get; set; } = string.Empty;
        public double BaseLatitude { get; set; }
        public double BaseLongitude { get; set; }
        public double AllowedRadiusMeters { get; set; }
    }
}
