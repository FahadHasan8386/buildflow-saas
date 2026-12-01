using BuildFlow.Shared.Response;
using BuildFlow.Shared.Requests;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface IUserService
    {
        Task<ApiResponse<UserProfileResponse>> GetProfileAsync(long userId);
        Task<ApiResponse<UserProfileResponse>> UpdateProfileAsync(long userId, UpdateProfileRequest request);
        Task<ApiResponse<string>> ChangePasswordAsync(long userId, ChangePasswordRequest request);
    }
}
