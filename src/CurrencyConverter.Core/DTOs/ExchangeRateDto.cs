using System.Text.Json.Serialization;

namespace CurrencyConverter.Core.DTOs
{
    /// <summary>
    /// DTO for exchange rate responses
    /// </summary>
    public class ExchangeRateDto
    {
        /// <summary>
        /// The base currency code
        /// </summary>
        [JsonPropertyName("base")]
        public string BaseCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Dictionary of target currencies and their rates
        /// </summary>
        [JsonPropertyName("rates")]
        public Dictionary<string, decimal> Rates { get; set; } = [];

        /// <summary>
        /// The date for which these rates are valid
        /// </summary>
        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        /// <summary>
        /// The provider of the exchange rates
        /// </summary>
        [JsonPropertyName("provider")]
        public string Provider { get; set; } = string.Empty;
    }
}