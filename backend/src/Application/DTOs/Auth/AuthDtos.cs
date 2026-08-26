namespace SmartTaskManagement.Application.DTOs.Auth;

public record RegisterRequest(string FullName, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record RefreshTokenRequest(string RefreshToken);
public record AuthResponse(int UserId, string FullName, string Email, string Role, string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAtUtc);
