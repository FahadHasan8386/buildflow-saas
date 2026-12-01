using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface IAuthService
    {
        Task<ApiResponse<string>> RegisterAsync(RegisterRequest request);
        Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request, string? deviceInfo = null, string? ipAddress = null);
        Task<ApiResponse<AuthResponse>> RefreshTokenAsync(string refreshToken, string? deviceInfo = null, string? ipAddress = null);
        Task<ApiResponse<string>> LogoutAsync(string refreshToken);
        Task<ApiResponse<IEnumerable<AuthSessionResponse>>> GetActiveSessionsAsync(long userId, long currentSessionId);
        Task<ApiResponse<string>> RevokeSessionAsync(long userId, long sessionId);
        Task<ApiResponse<string>> RevokeAllOtherSessionsAsync(long userId, long currentSessionId);

    }
}
