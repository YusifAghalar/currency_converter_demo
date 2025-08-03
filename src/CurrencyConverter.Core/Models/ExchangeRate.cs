using System.ComponentModel.DataAnnotations;

namespace CurrencyConverter.Core.Models
{
    /// <summary>
    /// Represents an exchange rate between currencies
    /// </summary>
    public class ExchangeRate
    {
        /// <summary>
        /// The base currency code (e.g., EUR, USD)
        /// </summary>
        [Required]
        public string BaseCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The target currency code (e.g., EUR, USD)
        /// </summary>
        [Required]
        public string TargetCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The exchange rate value
        /// </summary>
        [Required]
        [Range(0.0001, double.MaxValue, ErrorMessage = "Rate must be greater than 0")]
        public decimal Rate { get; set; }

        /// <summary>
        /// The date for which this rate is valid
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// The source provider of this rate
        /// </summary>
        public string Provider { get; set; } = string.Empty;
    }
}