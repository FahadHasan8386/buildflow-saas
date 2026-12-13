using Blazored.LocalStorage;
using BuildFlow.Client.Auth;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;
using System.Net.NetworkInformation;

namespace BuildFlow.Client.Services
{
    public interface IAuthClientService
    {
        Task<ApiResponse<string>> RegisterAsync(RegisterDto request);
        Task<ApiResponse<AuthResponse>> LoginAsync(LoginDto request);
        Task LogoutAsync();
        Task<ApiResponse<IEnumerable<AuthSessionResponse>>> GetActiveSessionsAsync();
        Task<ApiResponse<string>> RevokeSessionAsync(long sessionId);
        Task<ApiResponse<string>> RevokeOtherSessionsAsync();
    }

    public class AuthClientService : IAuthClientService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILocalStorageService _localStorage;
        private readonly CustomAuthStateProvider _authStateProvider;
        private readonly WorkspaceState _workspaceState;

        public AuthClientService(
            IHttpClientFactory httpClientFactory,
            ILocalStorageService localStorage,
            CustomAuthStateProvider authStateProvider,
            WorkspaceState workspaceState)
        {
            _httpClientFactory = httpClientFactory;
            _localStorage = localStorage;
            _authStateProvider = authStateProvider;
            _workspaceState = workspaceState;
        }

        public async Task<ApiResponse<string>> RegisterAsync(RegisterDto request)
        {
            var client = _httpClientFactory.CreateClient("PublicApi");
            var response = await client.PostAsJsonAsync("api/auth/register", request);
            return await response.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Registration failed.");
        }

        public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginDto request)
        {
            var client = _httpClientFactory.CreateClient("PublicApi");
            var response = await client.PostAsJsonAsync("api/auth/login", request);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();

            if (result?.Success == true && result.Data is not null)
            {
                await _localStorage.SetItemAsStringAsync("accessToken", result.Data.AccessToken);
                await _localStorage.SetItemAsStringAsync("refreshToken", result.Data.RefreshToken);
                _authStateProvider.NotifyUserAuthentication(result.Data.AccessToken);
            }

            return result ?? ApiResponse<AuthResponse>.FailureResponse("Login failed.");
        }

        public async Task LogoutAsync()
        {
            try
            {
                var refreshToken = await _localStorage.GetItemAsStringAsync("refreshToken");
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    var client = _httpClientFactory.CreateClient("AuthorizedApi");
                    await client.PostAsJsonAsync("api/auth/logout", new RefreshTokenDto { RefreshToken = refreshToken.Trim('"') });
                }
            }
            catch { }
            finally
            {
                _workspaceState.Clear();
                await _authStateProvider.ClearAuthStorageAsync();
            }
        }

        public async Task<ApiResponse<IEnumerable<AuthSessionResponse>>> GetActiveSessionsAsync()
        {
            var client = _httpClientFactory.CreateClient("AuthorizedApi");
            return await client.GetFromJsonAsync<ApiResponse<IEnumerable<AuthSessionResponse>>>("api/auth/sessions")
                   ?? ApiResponse<IEnumerable<AuthSessionResponse>>.FailureResponse("Failed to load sessions.");
        }

        public async Task<ApiResponse<string>> RevokeSessionAsync(long sessionId)
        {
            var client = _httpClientFactory.CreateClient("AuthorizedApi");
            var res = await client.DeleteAsync($"api/auth/sessions/{sessionId}");
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<string>> RevokeOtherSessionsAsync()
        {
            var client = _httpClientFactory.CreateClient("AuthorizedApi");
            var res = await client.PostAsync("api/auth/sessions/revoke-others", null);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }
    }

}
