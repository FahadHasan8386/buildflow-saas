using System.Security.Claims;

namespace BuildFlow.Api.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static long GetUserId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!long.TryParse(value, out var userId))
            {
                throw new UnauthorizedAccessException("Invalid user identifier in token.");
            }
            return userId;
        }

        public static long GetSessionId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue("sid");
            return long.TryParse(value, out var sessionId) ? sessionId : 0;
        }

        public static string GetEmail(this ClaimsPrincipal principal)
        {
            return principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        }
    }
}
