using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ControleEstoque.Services;

public sealed class WeatherService(HttpClient httpClient)
{
    public static readonly WeatherLocation DefaultLocation =
        new("Londrina", "PR", -23.3103, -51.1628);

    public async Task<WeatherSnapshot> GetForecastAsync(
        string? city,
        CancellationToken cancellationToken = default)
    {
        var location = string.IsNullOrWhiteSpace(city)
            ? DefaultLocation
            : await GeocodeAsync(city.Trim(), cancellationToken);

        var latitude = location.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
        var longitude = location.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
        var url =
            "https://api.open-meteo.com/v1/forecast" +
            $"?latitude={latitude}&longitude={longitude}" +
            "&current=temperature_2m,relative_humidity_2m,apparent_temperature,precipitation,weather_code,wind_speed_10m" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
            "&timezone=America%2FSao_Paulo&forecast_days=5";

        var payload = await httpClient.GetFromJsonAsync<OpenMeteoForecast>(url, cancellationToken)
            ?? throw new WeatherException("A previsão do tempo voltou vazia.");

        var current = payload.Current
            ?? throw new WeatherException("A previsão do tempo voltou sem dados atuais.");
        var daily = payload.Daily
            ?? throw new WeatherException("A previsão do tempo voltou sem dados diários.");

        var days = new List<WeatherDay>();
        for (var index = 0; index < daily.Time.Count; index++)
        {
            days.Add(new WeatherDay(
                DateTime.Parse(daily.Time[index], CultureInfo.InvariantCulture),
                At(daily.WeatherCode, index),
                At(daily.TemperatureMin, index),
                At(daily.TemperatureMax, index),
                daily.PrecipitationProbability is not null && index < daily.PrecipitationProbability.Count
                    ? daily.PrecipitationProbability[index]
                    : null));
        }

        return new WeatherSnapshot(
            location,
            new WeatherNow(
                current.Temperature,
                current.ApparentTemperature,
                current.Humidity,
                current.WindSpeed,
                current.Precipitation,
                current.WeatherCode),
            days);
    }

    private async Task<WeatherLocation> GeocodeAsync(string city, CancellationToken cancellationToken)
    {
        var url =
            "https://geocoding-api.open-meteo.com/v1/search" +
            $"?name={Uri.EscapeDataString(city)}&count=1&language=pt&format=json";

        var payload = await httpClient.GetFromJsonAsync<OpenMeteoGeocoding>(url, cancellationToken);
        var result = payload?.Results?.FirstOrDefault()
            ?? throw new WeatherException($"Não encontrei a cidade \"{city}\".");

        var region = string.IsNullOrWhiteSpace(result.Region) ? result.Country : result.Region;
        return new WeatherLocation(
            result.Name,
            region ?? string.Empty,
            result.Latitude,
            result.Longitude);
    }

    private static double At(List<double> values, int index) =>
        index < values.Count ? values[index] : 0;

    private static int At(List<int> values, int index) =>
        index < values.Count ? values[index] : 0;

    private sealed class OpenMeteoForecast
    {
        [JsonPropertyName("current")]
        public OpenMeteoCurrent? Current { get; set; }

        [JsonPropertyName("daily")]
        public OpenMeteoDaily? Daily { get; set; }
    }

    private sealed class OpenMeteoCurrent
    {
        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public int Humidity { get; set; }

        [JsonPropertyName("apparent_temperature")]
        public double ApparentTemperature { get; set; }

        [JsonPropertyName("precipitation")]
        public double Precipitation { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed { get; set; }
    }

    private sealed class OpenMeteoDaily
    {
        [JsonPropertyName("time")]
        public List<string> Time { get; set; } = [];

        [JsonPropertyName("weather_code")]
        public List<int> WeatherCode { get; set; } = [];

        [JsonPropertyName("temperature_2m_max")]
        public List<double> TemperatureMax { get; set; } = [];

        [JsonPropertyName("temperature_2m_min")]
        public List<double> TemperatureMin { get; set; } = [];

        [JsonPropertyName("precipitation_probability_max")]
        public List<int?> PrecipitationProbability { get; set; } = [];
    }

    private sealed class OpenMeteoGeocoding
    {
        [JsonPropertyName("results")]
        public List<OpenMeteoGeocodingResult>? Results { get; set; }
    }

    private sealed class OpenMeteoGeocodingResult
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("admin1")]
        public string? Region { get; set; }

        [JsonPropertyName("country")]
        public string? Country { get; set; }

        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }
    }
}

public sealed record WeatherSnapshot(
    WeatherLocation Location,
    WeatherNow Now,
    IReadOnlyList<WeatherDay> Days);

public sealed record WeatherLocation(string Name, string Region, double Latitude, double Longitude)
{
    public string Label => string.IsNullOrWhiteSpace(Region) ? Name : $"{Name}, {Region}";
}

public sealed record WeatherNow(
    double Temperature,
    double FeelsLike,
    int Humidity,
    double WindSpeed,
    double Precipitation,
    int Code);

public sealed record WeatherDay(DateTime Date, int Code, double Min, double Max, int? RainChance);

public sealed class WeatherException(string message) : Exception(message);
