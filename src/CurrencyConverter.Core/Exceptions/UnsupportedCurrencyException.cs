namespace CurrencyConverter.Core.Exceptions
{
    /// <summary>
    /// Exception thrown when an unsupported currency is used
    /// </summary>
    public class UnsupportedCurrencyException : CurrencyConverterException
    {
        /// <summary>
        /// Gets the unsupported currency code
        /// </summary>
        public string CurrencyCode { get; }

        /// <summary>
        /// Initializes a new instance of the UnsupportedCurrencyException class
        /// </summary>
        /// <param name="currencyCode">The unsupported currency code</param>
        public UnsupportedCurrencyException(string currencyCode)
            : base($"Currency '{currencyCode}' is not supported", "UNSUPPORTED_CURRENCY")
        {
            CurrencyCode = currencyCode;
        }

        /// <summary>
        /// Initializes a new instance of the UnsupportedCurrencyException class
        /// </summary>
        /// <param name="currencyCode">The unsupported currency code</param>
        /// <param name="message">Custom error message</param>
        public UnsupportedCurrencyException(string currencyCode, string message)
            : base(message, "UNSUPPORTED_CURRENCY")
        {
            CurrencyCode = currencyCode;
        }
    }
}