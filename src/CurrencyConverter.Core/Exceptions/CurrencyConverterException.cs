namespace CurrencyConverter.Core.Exceptions
{
    /// <summary>
    /// Base exception for currency converter operations
    /// </summary>
    public class CurrencyConverterException : Exception
    {
        /// <summary>
        /// Gets the error code
        /// </summary>
        public string ErrorCode { get; }

        /// <summary>
        /// Initializes a new instance of the CurrencyConverterException class
        /// </summary>
        /// <param name="message">Exception message</param>
        /// <param name="errorCode">Error code</param>
        public CurrencyConverterException(string message, string errorCode = "CURRENCY_CONVERTER_ERROR")
            : base(message)
        {
            ErrorCode = errorCode;
        }

        /// <summary>
        /// Initializes a new instance of the CurrencyConverterException class
        /// </summary>
        /// <param name="message">Exception message</param>
        /// <param name="innerException">Inner exception</param>
        /// <param name="errorCode">Error code</param>
        public CurrencyConverterException(string message, Exception innerException, string errorCode = "CURRENCY_CONVERTER_ERROR")
            : base(message, innerException)
        {
            ErrorCode = errorCode;
        }
    }
}