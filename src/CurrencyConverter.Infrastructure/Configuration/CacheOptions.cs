namespace CurrencyConverter.Infrastructure.Configuration
{
    public class CacheOptions
    {
        public const string SectionName = "Cache";

        public int LatestRatesExpirationMinutes { get; set; } = 60;

        public int HistoricalRatesExpirationHours { get; set; } = 24;

        public bool UseRedis { get; set; } = false;

        public string RedisConnectionString { get; set; } = string.Empty;

        public string KeyPrefix { get; set; } = "currency_converter";

        public int ExpirationSeconds { get; set; } = 300; // Default 5 minutes
    }
}