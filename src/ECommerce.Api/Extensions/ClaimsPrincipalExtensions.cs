using System.Security.Claims;
using ECommerce.Core.Exceptions;

namespace ECommerce.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id)
            ? id
            : throw new AuthenticationFailedException("The access token does not contain a valid user id.");
    }
}
