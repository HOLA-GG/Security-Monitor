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
                using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(6) };
                client.DefaultRequestHeaders.UserAgent.ParseAdd("SecurityMonitor/1.0");

                var providers = new[]
                {
                    "https://ipwhois.app/json/",
                    "http://ip-api.com/json/",
                    "https://ipapi.co/json/"
                };

                foreach (var url in providers)
                {
                    try
                    {
                        var response = await client.GetAsync(url);
                        if (response.IsSuccessStatusCode)
                        {
                            var content = await response.Content.ReadAsStringAsync();
                            using var doc = System.Text.Json.JsonDocument.Parse(content);
                            if (TryParseLatLon(doc.RootElement, out double lat, out double lon))
                            {
                                _logger.LogInformation("Location resolved via IP ({Url}): {Lat}, {Lon}", url, lat, lon);
                                return (lat, lon);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to resolve IP location via provider: {Url}", url);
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

    private static bool TryParseLatLon(System.Text.Json.JsonElement root, out double lat, out double lon)
    {
        lat = 0;
        lon = 0;
        bool foundLat = false;
        bool foundLon = false;

        if (root.TryGetProperty("lat", out var latProp) || root.TryGetProperty("latitude", out latProp))
        {
            if (latProp.ValueKind == System.Text.Json.JsonValueKind.Number)
            {
                lat = latProp.GetDouble();
                foundLat = true;
            }
            else if (latProp.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                foundLat = double.TryParse(latProp.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out lat);
            }
        }

        if (root.TryGetProperty("lon", out var lonProp) || root.TryGetProperty("longitude", out lonProp))
        {
            if (lonProp.ValueKind == System.Text.Json.JsonValueKind.Number)
            {
                lon = lonProp.GetDouble();
                foundLon = true;
            }
            else if (lonProp.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                foundLon = double.TryParse(lonProp.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out lon);
            }
        }

        return foundLat && foundLon && (lat != 0 || lon != 0);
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
