using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;
using static System.Net.WebRequestMethods;

namespace BuildFlow.Client.Services
{

    public interface IUserClientService
    {
        Task<ApiResponse<UserProfileResponse>> GetProfileAsync();
        Task<ApiResponse<UserProfileResponse>> UpdateProfileAsync(UpdateProfileDto request);
        Task<ApiResponse<string>> ChangePasswordAsync(ChangePasswordDto request);
    }

    public class UserClientService : IUserClientService
    {
        private readonly HttpClient _httpClient;

        public UserClientService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<ApiResponse<UserProfileResponse>> GetProfileAsync() =>
        await _httpClient.GetFromJsonAsync<ApiResponse<UserProfileResponse>>("api/users/me")
        ?? ApiResponse<UserProfileResponse>.FailureResponse("Failed to load profile.");


        public async Task<ApiResponse<UserProfileResponse>> UpdateProfileAsync(UpdateProfileDto request)
        {
            var res = await _httpClient.PutAsJsonAsync("api/users/me", request);
            return await res.Content.ReadFromJsonAsync<ApiResponse<UserProfileResponse>>()
                   ?? ApiResponse<UserProfileResponse>.FailureResponse("Failed to update profile.");
        }

        public async Task<ApiResponse<string>> ChangePasswordAsync(ChangePasswordDto request)
        {
            var res = await _httpClient.PostAsJsonAsync("api/users/change-password", request);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Failed to change password.");
        }
    }
}
