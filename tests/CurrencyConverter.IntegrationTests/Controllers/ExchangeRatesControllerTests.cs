using System.IdentityModel.Tokens.Jwt;
using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Infrastructure.Authentication;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace CurrencyConverter.IntegrationTests.Controllers
{
    public class ExchangeRatesControllerTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private readonly string _jwtSecret = "development-secret-key-for-testing-only-256bits";

        public ExchangeRatesControllerTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task GetLatestRates_WithoutAuthentication_ReturnsUnauthorized()
        {
            // Act
            var response = await _client.GetAsync("/api/v1/exchangerates/latest?baseCurrency=USD");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [InlineData("TRY")]
        [InlineData("PLN")]
        [InlineData("THB")]
        [InlineData("MXN")]
        public async Task GetLatestRates_WithUnsupportedCurrency_ReturnsBadRequest(string currency)
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync($"/api/v1/exchangerates/latest?baseCurrency={currency}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetLatestRates_WithValidAuthentication_ReturnsSuccess()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/exchangerates/latest?baseCurrency=USD");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var result = await response.Content.ReadFromJsonAsync<ExchangeRateDto>();
            
            result.Should().NotBeNull();
            result!.BaseCurrency.Should().Be("USD");
            result.Rates.Should().NotBeEmpty();
        }

        [Fact]
        public async Task GetLatestRates_WithSpecificSymbols_ReturnsFilteredRates()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/exchangerates/latest?baseCurrency=USD&symbols=EUR,GBP");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var result = await response.Content.ReadFromJsonAsync<ExchangeRateDto>();
            
            result.Should().NotBeNull();
            result!.BaseCurrency.Should().Be("USD");
            result.Rates.Should().HaveCount(2);
            result.Rates.Should().ContainKeys("EUR", "GBP");
        }

        [Fact]
        public async Task GetLatestRates_WithInvalidFormatBaseCurrency_ReturnsNotFound()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/exchangerates/latest?baseCurrency=INVALID");

            // Assert - External API returns 404 for truly invalid currencies
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Theory]
        [InlineData("TRY,EUR")]
        [InlineData("EUR,PLN")]
        [InlineData("USD,THB,MXN")]
        public async Task GetLatestRates_WithUnsupportedTargetCurrencies_ReturnsBadRequest(string symbols)
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync($"/api/v1/exchangerates/latest?baseCurrency=USD&symbols={symbols}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]  
        public async Task GetLatestRates_WithSupportedCurrencies_ReturnsSuccess()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/exchangerates/latest?baseCurrency=EUR&symbols=USD,GBP,JPY");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task GetLatestRates_ValidatesUnsupportedCurrency_Early()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/exchangerates/latest?baseCurrency=TRY");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            
            string content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("Currency 'TRY' is not supported");
        }

        private string GenerateJwtToken(string clientId, string role, Dictionary<string, object>? customClaims = null)
        {
            var key = Encoding.ASCII.GetBytes(_jwtSecret);
            var tokenHandler = new JwtSecurityTokenHandler();

            var claims = new List<Claim>
            {
                new(UserClaims.ClientId, clientId),
                new(UserClaims.Role, role),
                new(ClaimTypes.Role, role)
            };

            // Add permissions based on role if custom claims are not provided
            if (customClaims == null)
            {
                switch (role)
                {
                    case UserRoles.Administrator:
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadLatestRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ConvertCurrency));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadHistoricalRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ViewSystemHealth));
                        break;
                    case UserRoles.Premium:
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadLatestRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ConvertCurrency));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadHistoricalRates));
                        break;
                    case UserRoles.Basic:
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadLatestRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ConvertCurrency));
                        break;
                }
            }
            else
            {
                foreach (var claim in customClaims)
                {
                    claims.Add(new Claim(claim.Key, claim.Value.ToString()!));
                }
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(1),
                Issuer = "CurrencyConverter.Api.Dev",
                Audience = "CurrencyConverter.Client.Dev",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}