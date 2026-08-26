using Microsoft.EntityFrameworkCore;
using SmartTaskManagement.Application.DTOs.Auth;
using SmartTaskManagement.Application.Exceptions;
using SmartTaskManagement.Application.Interfaces;
using SmartTaskManagement.Domain.Entities;
using SmartTaskManagement.Domain.Interfaces;

namespace SmartTaskManagement.Application.Services;

public class AuthService : IAuthService
{
    private readonly IRepository<User> _users;
    private readonly IRepository<RefreshToken> _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private const int RefreshTokenLifetimeDays = 7;

    public AuthService(
        IRepository<User> users,
        IRepository<RefreshToken> refreshTokens,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var existing = await _users.Query().FirstOrDefaultAsync(u => u.Email == request.Email, ct);
        if (existing != null)
            throw new ConflictException("An account with this email already exists.");

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = Domain.Enums.UserRole.TeamMember // default role; Admin promotes later
        };

        await _users.AddAsync(user, ct);
        await _users.SaveChangesAsync(ct);

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _users.Query().FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLowerInvariant(), ct);
        if (user == null || !user.IsActive || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var existingToken = await _refreshTokens.Query()
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken, ct);

        if (existingToken == null || !existingToken.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        // Rotate: revoke old, issue new
        existingToken.RevokedAtUtc = DateTime.UtcNow;
        var response = await IssueTokensAsync(existingToken.User, ct);
        existingToken.ReplacedByToken = response.RefreshToken;
        await _refreshTokens.SaveChangesAsync(ct);

        return response;
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var existingToken = await _refreshTokens.Query().FirstOrDefaultAsync(rt => rt.Token == refreshToken, ct);
        if (existingToken != null && existingToken.IsActive)
        {
            existingToken.RevokedAtUtc = DateTime.UtcNow;
            await _refreshTokens.SaveChangesAsync(ct);
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var (accessToken, expiresAtUtc) = _jwtTokenService.GenerateAccessToken(user);
        var refreshTokenValue = _jwtTokenService.GenerateRefreshToken();

        await _refreshTokens.AddAsync(new RefreshToken
        {
            Token = refreshTokenValue,
            UserId = user.Id,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(RefreshTokenLifetimeDays)
        }, ct);
        await _refreshTokens.SaveChangesAsync(ct);

        return new AuthResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), accessToken, refreshTokenValue, expiresAtUtc);
    }
}
