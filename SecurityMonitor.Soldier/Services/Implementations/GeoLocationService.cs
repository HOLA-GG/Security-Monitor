using Windows.Devices.Geolocation;
using SecurityMonitorAgent.Services.Interfaces;
using Polly;

namespace SecurityMonitorAgent.Services.Implementations;

public class GeoLocationService : IGeoLocationService
{
    private readonly ILogger<GeoLocationService> _logger;

    public GeoLocationService(ILogger<GeoLocationService> logger)
    {
        _logger = logger;
    }

    public async Task<(double Latitude, double Longitude)> GetCurrentLocationAsync()
    {
        try
        {
            var geolocator = new Geolocator { DesiredAccuracyInMeters = 50 };
            var position = await geolocator.GetGeopositionAsync(maximumAge: TimeSpan.FromMinutes(5), timeout: TimeSpan.FromSeconds(5));
            return (position.Coordinate.Point.Position.Latitude, position.Coordinate.Point.Position.Longitude);
        }
        catch
        {
            try
            {
                using var client = new System.Net.Http.HttpClient();
                client.DefaultRequestHeaders.UserAgent.ParseAdd("SecurityMonitor/1.0");

                var retryPolicy = Policy
                    .Handle<HttpRequestException>()
                    .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                        (outcome, timespan, retryCount, context) =>
                        {
                            _logger.LogWarning("IP Geo-Location lookup HTTP call failed. Status: {StatusCode}. Retrying in {Delay}s (Attempt {Count}/3)",
                                outcome.Result?.StatusCode, timespan.TotalSeconds, retryCount);
                        });

                var response = await retryPolicy.ExecuteAsync(async () =>
                {
                    return await client.GetAsync("https://ipwhois.app/json/");
                });

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    using var doc = System.Text.Json.JsonDocument.Parse(content);
                    var root = doc.RootElement;
                    if (root.GetProperty("success").GetBoolean())
                    {
                        double lat = root.GetProperty("lat").GetDouble();
                        double lon = root.GetProperty("lon").GetDouble();
                        return (lat, lon);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to determine location via IP lookup");
            }

            return (0, 0);
        }
    }

    public bool IsOutsideGeofence(double currentLat, double currentLon, double originLat, double originLon, double allowedRadiusMeters, bool isOnAuthorizedNetwork)
    {
        if (isOnAuthorizedNetwork) return false;

        if (currentLat == 0 && currentLon == 0) return true;

        var distance = CalculateDistance(currentLat, currentLon, originLat, originLon);
        return distance > allowedRadiusMeters;
    }

    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        var d1 = lat1 * (Math.PI / 180.0);
        var num1 = lon1 * (Math.PI / 180.0);
        var d2 = lat2 * (Math.PI / 180.0);
        var num2 = lon2 * (Math.PI / 180.0) - num1;
        var d3 = Math.Pow(Math.Sin((d2 - d1) / 2.0), 2.0) + Math.Cos(d1) * Math.Cos(d2) * Math.Pow(Math.Sin(num2 / 2.0), 2.0);

        return 6376500.0 * (2.0 * Math.Atan2(Math.Sqrt(d3), Math.Sqrt(1.0 - d3)));
    }
}
