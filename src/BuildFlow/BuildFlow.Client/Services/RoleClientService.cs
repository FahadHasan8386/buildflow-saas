using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;

namespace BuildFlow.Client.Services
{
    public interface IRoleClientService
    {
        Task<ApiResponse<IEnumerable<RoleResponse>>> GetRolesAsync(long tenantId);
        Task<ApiResponse<RoleResponse>> CreateCustomRoleAsync(long tenantId, RoleDto request);
        Task<ApiResponse<RoleResponse>> UpdateCustomRoleAsync(long tenantId, long roleId, RoleDto request);
        Task<ApiResponse<string>> DeleteCustomRoleAsync(long tenantId, long roleId);
    }

    public class RoleClientService : IRoleClientService
    {
        private readonly HttpClient _http;

        public RoleClientService(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("AuthorizedApi");
        }

        public async Task<ApiResponse<IEnumerable<RoleResponse>>> GetRolesAsync(long tenantId) =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<RoleResponse>>>($"api/tenants/{tenantId}/roles")
            ?? ApiResponse<IEnumerable<RoleResponse>>.FailureResponse("Failed to load roles.");

        public async Task<ApiResponse<RoleResponse>> CreateCustomRoleAsync(long tenantId, RoleDto request)
        {
            var response = await _http.PostAsJsonAsync($"api/tenants/{tenantId}/roles", request);
            return await response.Content.ReadFromJsonAsync<ApiResponse<RoleResponse>>()
                   ?? ApiResponse<RoleResponse>.FailureResponse("Failed to create role.");
        }

        public async Task<ApiResponse<RoleResponse>> UpdateCustomRoleAsync(long tenantId, long roleId, RoleDto request)
        {
            var response = await _http.PutAsJsonAsync($"api/tenants/{tenantId}/roles/{roleId}", request);
            return await response.Content.ReadFromJsonAsync<ApiResponse<RoleResponse>>()
                   ?? ApiResponse<RoleResponse>.FailureResponse("Failed to update role.");
        }

        public async Task<ApiResponse<string>> DeleteCustomRoleAsync(long tenantId, long roleId)
        {
            var response = await _http.DeleteAsync($"api/tenants/{tenantId}/roles/{roleId}");
            return await response.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Failed to delete role.");
        }
    }

}
