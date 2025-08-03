namespace CurrencyConverter.Infrastructure.Configuration
{
    public class FrankfurterApiOptions
    {
        public const string SectionName = "FrankfurterApi";

        public string BaseUrl { get; set; } = "https://api.frankfurter.app";

        public int TimeoutSeconds { get; set; } = 30;

        public int MaxRetryAttempts { get; set; } = 3;

        public int RetryDelayMs { get; set; } = 1000;

        public int CircuitBreakerFailureThreshold { get; set; } = 5;

        public int CircuitBreakerSamplingDurationSeconds { get; set; } = 60;

        public int CircuitBreakerMinimumThroughput { get; set; } = 3;

        public int CircuitBreakerDurationOfBreakSeconds { get; set; } = 30;
    }
}