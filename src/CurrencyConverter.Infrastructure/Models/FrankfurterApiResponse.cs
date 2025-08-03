using System.Text.Json.Serialization;

namespace CurrencyConverter.Infrastructure.Models;

public class FrankfurterApiResponse
{
    [JsonPropertyName("base")]
    public string Base { get; set; } = string.Empty;

    [JsonPropertyName("date")]
    public DateTime Date { get; set; }

    [JsonPropertyName("rates")]
    public Dictionary<string, decimal> Rates { get; set; } = new();
}