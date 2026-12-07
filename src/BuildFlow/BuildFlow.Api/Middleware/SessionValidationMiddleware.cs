using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Shared.Response;
using System.Security.Claims;

namespace BuildFlow.Api.Middleware
{
    public class SessionValidationMiddleware
    {
        private readonly RequestDelegate _next;

        public SessionValidationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IAuthSessionRepository sessionRepository)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var sidClaim = context.User.FindFirstValue("sid");
                if (long.TryParse(sidClaim, out var sessionId))
                {
                    var session = await sessionRepository.GetByIdAsync(sessionId);
                    if (session is null || !session.IsActive)
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse<string>.FailureResponse("Session has been revoked or expired. Please login again."));
                        return;
                    }
                }
            }

            await _next(context);
        }
    }

}
