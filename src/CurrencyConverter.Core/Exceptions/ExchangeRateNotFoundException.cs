namespace CurrencyConverter.Core.Exceptions
{
    /// <summary>
    /// Exception thrown when exchange rate is not found
    /// </summary>
    public class ExchangeRateNotFoundException : CurrencyConverterException
    {
        /// <summary>
        /// Gets the source currency code
        /// </summary>
        public string FromCurrency { get; }

        /// <summary>
        /// Gets the target currency code
        /// </summary>
        public string ToCurrency { get; }

        public ExchangeRateNotFoundException(string message)
            : base(message, "EXCHANGE_RATE_NOT_FOUND")
        {
            FromCurrency = string.Empty;
            ToCurrency = string.Empty;
        }

        public ExchangeRateNotFoundException(string message, Exception innerException)
            : base(message, innerException, "EXCHANGE_RATE_NOT_FOUND")
        {
            FromCurrency = string.Empty;
            ToCurrency = string.Empty;
        }

        public ExchangeRateNotFoundException(string fromCurrency, string toCurrency)
            : base($"Exchange rate not found for {fromCurrency} to {toCurrency}", "EXCHANGE_RATE_NOT_FOUND")
        {
            FromCurrency = fromCurrency;
            ToCurrency = toCurrency;
        }
    }
}