using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Client.Services
{

    public interface IAuthClientService
    {
        Task<ApiResponse<string>> RegisterAsync(RegisterDto request);
        Task<ApiResponse<AuthResponse>> LoginAsync(LoginDto request);
        Task LogoutAsync();
        Task<ApiResponse<IEnumerable<AuthSessionResponse>>> GetActiveSessionAsync();
        Task<ApiResponse<string>> RevokeSessionAsync(long sessionId);
        Task<ApiResponse<string>> RevokeOtherSessionAsync();
    }


    public class AuthClientService 
    {

    }
}
