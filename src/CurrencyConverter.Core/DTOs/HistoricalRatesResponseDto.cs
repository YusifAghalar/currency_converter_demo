using System.Text.Json.Serialization;

namespace CurrencyConverter.Core.DTOs
{
    /// <summary>
    /// DTO for paginated historical exchange rates responses
    /// </summary>
    public class HistoricalRatesResponseDto
    {
        /// <summary>
        /// The base currency code
        /// </summary>
        [JsonPropertyName("base")]
        public string BaseCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Start date for the historical data
        /// </summary>
        [JsonPropertyName("start_date")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// End date for the historical data
        /// </summary>
        [JsonPropertyName("end_date")]
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Historical exchange rates data
        /// </summary>
        [JsonPropertyName("rates")]
        public Dictionary<DateTime, Dictionary<string, decimal>> Rates { get; set; } = [];

        /// <summary>
        /// Current page number
        /// </summary>
        [JsonPropertyName("page")]
        public int Page { get; set; }

        /// <summary>
        /// Items per page
        /// </summary>
        [JsonPropertyName("page_size")]
        public int PageSize { get; set; }

        /// <summary>
        /// Total number of days with data
        /// </summary>
        [JsonPropertyName("total_count")]
        public int TotalCount { get; set; }

        /// <summary>
        /// Total number of pages
        /// </summary>
        [JsonPropertyName("total_pages")]
        public int TotalPages { get; set; }

        /// <summary>
        /// Whether there is a next page
        /// </summary>
        [JsonPropertyName("has_next")]
        public bool HasNext { get; set; }

        /// <summary>
        /// Whether there is a previous page
        /// </summary>
        [JsonPropertyName("has_previous")]
        public bool HasPrevious { get; set; }

        /// <summary>
        /// The provider of the exchange rates
        /// </summary>
        [JsonPropertyName("provider")]
        public string Provider { get; set; } = string.Empty;
    }
}