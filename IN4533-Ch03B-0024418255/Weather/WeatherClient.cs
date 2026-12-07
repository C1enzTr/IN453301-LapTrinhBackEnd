using System.Net.Http.Json;

namespace EduHub.Api.Weather;

/// <summary>Typed client for the weather API.</summary>
public class WeatherClient(HttpClient http)
{
    private const string Fields = "current=temperature_2m,wind_speed_10m";

    public async Task<WeatherResponse?> GetCurrentAsync(double lat, double lon, CancellationToken ct = default)
    {
        var url = FormattableString.Invariant($"v1/forecast?latitude={lat}&longitude={lon}&{Fields}");
        return await http.GetFromJsonAsync<WeatherResponse>(url, ct);
    }
}
