using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface IRoleService
    {
        Task<ApiResponse<IEnumerable<RoleResponse>>> GetTenantRolesAsync(long currentUserId, long tenantId);
        Task<ApiResponse<RoleResponse>> CreateCustomRoleAsync(long currentUserId, long tenantId, RoleDto request);
        Task<ApiResponse<RoleResponse>> UpdateCustomRoleAsync(long currentUserId, long tenantId, long roleId, RoleDto request);
        Task<ApiResponse<string>> DeleteCustomRoleAsync(long currentUserId, long tenantId, long roleId);
    }
}
