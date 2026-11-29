using ECommerce.Application.DTOs.Auth;
using ECommerce.Application.Interfaces;
using ECommerce.Core.Constants;
using ECommerce.Core.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace ECommerce.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _tokenService;

    public IdentityService(UserManager<ApplicationUser> userManager, IJwtTokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null)
            throw new ConflictException("An account with this email address already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim()
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            throw new ValidationException(ToErrors(createResult));

        // Public registration always creates a Customer. Admins are provisioned via seeding only.
        var roleResult = await _userManager.AddToRoleAsync(user, Roles.Customer);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            throw new InvalidOperationException(
                "The Customer role could not be assigned: " + string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }

        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        const string invalidCredentials = "Invalid email or password.";

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            throw new AuthenticationFailedException(invalidCredentials);

        if (await _userManager.IsLockedOutAsync(user))
            throw new AuthenticationFailedException("The account is temporarily locked after too many failed sign-in attempts.");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            throw new AuthenticationFailedException(invalidCredentials);
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return await BuildAuthResponseAsync(user);
    }

    public async Task<UserProfileResponse> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("User", userId);

        return await ToProfileAsync(user);
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAtUtc) = _tokenService.CreateToken(user, roles);
        var profile = new UserProfileResponse(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, roles.ToList());
        return new AuthResponse(token, "Bearer", expiresAtUtc, profile);
    }

    private async Task<UserProfileResponse> ToProfileAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new UserProfileResponse(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, roles.ToList());
    }

    private static Dictionary<string, string[]> ToErrors(IdentityResult result) =>
        result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
}
