using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;

namespace BuildFlow.Client.Services
{
    public interface IMemberClientService
    {
        Task<ApiResponse<PagedResponse<MemberResponse>>> GetMembersAsync(long tenantId, int pageNumber = 1, int pageSize = 20, string? search = null);
        Task<ApiResponse<MemberResponse>> AddMemberAsync(long tenantId, AddMemberDto request);
        Task<ApiResponse<string>> UpdateMemberRoleAsync(long tenantId, long memberId, long roleId);
        Task<ApiResponse<string>> UpdateMemberStatusAsync(long tenantId, long memberId, bool isActive);
        Task<ApiResponse<string>> RemoveMemberAsync(long tenantId, long memberId);
    }

    public class MemberClientService : IMemberClientService
    {
        private readonly HttpClient _http;

        public MemberClientService(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("AuthorizedApi");
        }

        public async Task<ApiResponse<PagedResponse<MemberResponse>>> GetMembersAsync(long tenantId, int pageNumber = 1, int pageSize = 20, string? search = null)
        {
            var url = $"api/tenants/{tenantId}/members?pageNumber={pageNumber}&pageSize={pageSize}";
            if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
            return await _http.GetFromJsonAsync<ApiResponse<PagedResponse<MemberResponse>>>(url)
                   ?? ApiResponse<PagedResponse<MemberResponse>>.FailureResponse("Failed to load members.");
        }

        public async Task<ApiResponse<MemberResponse>> AddMemberAsync(long tenantId, AddMemberDto request)
        {
            var response = await _http.PostAsJsonAsync($"api/tenants/{tenantId}/members", request);
            return await response.Content.ReadFromJsonAsync<ApiResponse<MemberResponse>>()
                   ?? ApiResponse<MemberResponse>.FailureResponse("Failed to add member.");
        }

        public async Task<ApiResponse<string>> UpdateMemberRoleAsync(long tenantId, long memberId, long roleId)
        {
            var response = await _http.PatchAsJsonAsync($"api/tenants/{tenantId}/members/{memberId}/role", new UpdateMemberRoleDto { RoleId = roleId });
            return await response.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Failed to update role.");
        }

        public async Task<ApiResponse<string>> UpdateMemberStatusAsync(long tenantId, long memberId, bool isActive)
        {
            var response = await _http.PatchAsync($"api/tenants/{tenantId}/members/{memberId}/status?isActive={isActive}", null);
            return await response.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Failed to update status.");
        }

        public async Task<ApiResponse<string>> RemoveMemberAsync(long tenantId, long memberId)
        {
            var response = await _http.DeleteAsync($"api/tenants/{tenantId}/members/{memberId}");
            return await response.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Failed to remove member.");
        }
    }

}
