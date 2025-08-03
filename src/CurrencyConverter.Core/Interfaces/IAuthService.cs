using CurrencyConverter.Core.Models;

namespace CurrencyConverter.Core.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
}