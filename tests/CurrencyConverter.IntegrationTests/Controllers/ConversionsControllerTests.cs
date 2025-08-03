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
    public class ConversionsControllerTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private readonly string _jwtSecret = "development-secret-key-for-testing-only-256bits";

        public ConversionsControllerTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task ConvertCurrency_WithoutAuthentication_ReturnsUnauthorized()
        {
            // Act
            var request = new CurrencyConversionRequestDto
            {
                Amount = 100,
                FromCurrency = "USD",
                ToCurrency = "EUR"
            };
            var response = await _client.PostAsJsonAsync("/api/v1/conversions/convert", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [InlineData("TRY", "USD")]
        [InlineData("USD", "PLN")]
        [InlineData("THB", "EUR")]
        public async Task ConvertCurrency_WithUnsupportedCurrency_ReturnsBadRequest(string fromCurrency, string toCurrency)
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CurrencyConversionRequestDto
            {
                Amount = 100,
                FromCurrency = fromCurrency,
                ToCurrency = toCurrency
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/v1/conversions/convert", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("not supported");
        }

        [Fact]
        public async Task ConvertCurrency_WithValidRequest_ReturnsSuccess()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CurrencyConversionRequestDto
            {
                Amount = 100,
                FromCurrency = "USD",
                ToCurrency = "EUR"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/v1/conversions/convert", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<CurrencyConversionResponseDto>();
            
            result.Should().NotBeNull();
            result!.OriginalAmount.Should().Be(100);
            result.FromCurrency.Should().Be("USD");
            result.ToCurrency.Should().Be("EUR");
            result.ConvertedAmount.Should().BeGreaterThan(0);
            result.ExchangeRate.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task ConvertCurrencyByQuery_WithValidParameters_ReturnsSuccess()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/conversions/convert?amount=100&from=USD&to=EUR");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<CurrencyConversionResponseDto>();
            
            result.Should().NotBeNull();
            result!.OriginalAmount.Should().Be(100);
            result.FromCurrency.Should().Be("USD");
            result.ToCurrency.Should().Be("EUR");
            result.ConvertedAmount.Should().BeGreaterThan(0);
            result.ExchangeRate.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task ConvertCurrencyByQuery_WithInvalidAmount_ReturnsBadRequest()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/v1/conversions/convert?amount=invalid&from=USD&to=EUR");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task ConvertCurrency_WithoutConvertPermission_ReturnsForbidden()
        {
            // Arrange
            // Create a token without the ConvertCurrency permission
            var claims = new Dictionary<string, object>
            {
                { UserClaims.ClientId, "test-client" },
                { UserClaims.Role, "CustomRole" },
                { UserClaims.Permissions, "SomeOtherPermission" }
            };
            string token = GenerateJwtToken("test-client", "CustomRole", claims);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CurrencyConversionRequestDto
            {
                Amount = 100,
                FromCurrency = "USD",
                ToCurrency = "EUR"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/v1/conversions/convert", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        private string GenerateJwtToken(string clientId, string role, Dictionary<string, object>? customClaims = null)
        {
            byte[] key = Encoding.ASCII.GetBytes(_jwtSecret);
            var tokenHandler = new JwtSecurityTokenHandler();

            var claims = new List<Claim>
            {
                new(UserClaims.ClientId, clientId),
                new(UserClaims.Role, role),
                new(ClaimTypes.Role, role)
            };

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