using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CurrencyConverter.Core.Attributes;

namespace CurrencyConverter.Core.DTOs
{
    /// <summary>
    /// DTO for historical exchange rates requests
    /// </summary>
    public class HistoricalRatesRequestDto
    {
        /// <summary>
        /// The base currency code
        /// </summary>
        [Required]
        [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "Currency code must be 3 uppercase letters")]
        [SupportedCurrency]
        [JsonPropertyName("base")]
        public string BaseCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Start date for historical data
        /// </summary>
        [Required]
        [JsonPropertyName("start_date")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// End date for historical data
        /// </summary>
        [Required]
        [JsonPropertyName("end_date")]
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Page number for pagination (1-based)
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
        [JsonPropertyName("page")]
        public int Page { get; set; } = 1;

        /// <summary>
        /// Number of items per page
        /// </summary>
        [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
        [JsonPropertyName("page_size")]
        public int PageSize { get; set; } = 10;

        /// <summary>
        /// Optional target currencies to filter (if empty, returns all available)
        /// </summary>
        [SupportedCurrencyList]
        [JsonPropertyName("currencies")]
        public List<string> Currencies { get; set; } = [];
    }
}