using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface ITenantService
    {
        Task<ApiResponse<TenantResponse>> CreateTenantAsync(long userId, CreateTenantDto request);
        Task<ApiResponse<IEnumerable<TenantResponse>>> GetMyTenantsAsync(long userId);
        Task<ApiResponse<TenantResponse>> GetTenantByIdAsync(long userId, long tenantId);
        Task<ApiResponse<TenantResponse>> UpdateTenantAsync(long userId, long tenantId, UpdateTenantDto request);
        Task<ApiResponse<string>> DeleteTenantAsync(long userId, long tenantId);
    }
}
