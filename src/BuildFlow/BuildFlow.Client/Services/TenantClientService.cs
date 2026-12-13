using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;

namespace BuildFlow.Client.Services
{
    public interface ITenantClientService
    {
        Task<ApiResponse<IEnumerable<TenantResponse>>> GetMyTenantsAsync();
        Task<ApiResponse<TenantResponse>> CreateTenantAsync(CreateTenantDto request);
        Task<ApiResponse<TenantResponse>> UpdateTenantAsync(long tenantId, UpdateTenantDto request);
        Task<ApiResponse<string>> DeleteTenantAsync(long tenantId);
    }

    public class TenantClientService : ITenantClientService
    {
        private readonly HttpClient _http;

        public TenantClientService(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("AuthorizedApi");
        }

        public async Task<ApiResponse<IEnumerable<TenantResponse>>> GetMyTenantsAsync() =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<TenantResponse>>>("api/tenants/my")
            ?? ApiResponse<IEnumerable<TenantResponse>>.FailureResponse("Failed to load workspaces.");

        public async Task<ApiResponse<TenantResponse>> CreateTenantAsync(CreateTenantDto request)
        {
            var response = await _http.PostAsJsonAsync("api/tenants", request);
            return await response.Content.ReadFromJsonAsync<ApiResponse<TenantResponse>>()
                   ?? ApiResponse<TenantResponse>.FailureResponse("Failed to create workspace.");
        }

        public async Task<ApiResponse<TenantResponse>> UpdateTenantAsync(long tenantId, UpdateTenantDto request)
        {
            var response = await _http.PutAsJsonAsync($"api/tenants/{tenantId}", request);
            return await response.Content.ReadFromJsonAsync<ApiResponse<TenantResponse>>()
                   ?? ApiResponse<TenantResponse>.FailureResponse("Failed to update workspace.");
        }

        public async Task<ApiResponse<string>> DeleteTenantAsync(long tenantId)
        {
            var response = await _http.DeleteAsync($"api/tenants/{tenantId}");
            return await response.Content.ReadFromJsonAsync<ApiResponse<string>>()
                   ?? ApiResponse<string>.FailureResponse("Failed to delete workspace.");
        }
    }
}