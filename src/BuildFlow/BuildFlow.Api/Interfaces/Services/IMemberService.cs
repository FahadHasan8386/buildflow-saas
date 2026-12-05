using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface IMemberService
    {
        Task<ApiResponse<PagedResponse<MemberResponse>>> GetTenantMembersAsync(long currentUserId, long tenantId, int pageNumber = 1, int pageSize = 20, string? searchTerm = null);
        Task<ApiResponse<MemberResponse>> AddMemberAsync(long currentUserId, long tenantId, AddMemberDto request);
        Task<ApiResponse<string>> UpdateMemberRoleAsync(long currentUserId, long tenantId, long memberId, UpdateMemberRoleDto request);
        Task<ApiResponse<string>> UpdateMemberStatusAsync(long currentUserId, long tenantId, long memberId, bool isActive);
        Task<ApiResponse<string>> RemoveMemberAsync(long currentUserId, long tenantId, long memberId);
    }
}
