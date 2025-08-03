using System.Text.Json.Serialization;

namespace CurrencyConverter.Core.DTOs
{
    /// <summary>
    /// DTO for currency conversion responses
    /// </summary>
    public class CurrencyConversionResponseDto
    {
        /// <summary>
        /// The original amount that was converted
        /// </summary>
        [JsonPropertyName("original_amount")]
        public decimal OriginalAmount { get; set; }

        /// <summary>
        /// The converted amount
        /// </summary>
        [JsonPropertyName("converted_amount")]
        public decimal ConvertedAmount { get; set; }

        /// <summary>
        /// The source currency code
        /// </summary>
        [JsonPropertyName("from")]
        public string FromCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The target currency code
        /// </summary>
        [JsonPropertyName("to")]
        public string ToCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The exchange rate used for the conversion
        /// </summary>
        [JsonPropertyName("rate")]
        public decimal ExchangeRate { get; set; }

        /// <summary>
        /// The timestamp of the conversion
        /// </summary>
        [JsonPropertyName("conversion_date")]
        public DateTime ConversionDate { get; set; }

        /// <summary>
        /// The provider used for the exchange rate
        /// </summary>
        [JsonPropertyName("provider")]
        public string Provider { get; set; } = string.Empty;
    }
}