using SmartTaskManagement.Domain.Entities;

namespace SmartTaskManagement.Application.Interfaces;

public interface IJwtTokenService
{
    (string token, DateTime expiresAtUtc) GenerateAccessToken(User user);
    string GenerateRefreshToken();
}
