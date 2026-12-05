using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using System.Data;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface IMemberRepository
    {
        Task<Member?> GetByIdAsync(long id);
        Task<Member?> GetByUserAndTenantAsync(long userId, long tenantId);
        Task<MemberResponse?> GetMemberDetailsAsync(long memberId, long tenantId);
        Task<(IEnumerable<MemberResponse> Items, int TotalCount)> GetPagedByTenantAsync(long tenantId, int pageNumber, int pageSize, string? searchTerm = null);
        Task<bool> IsMemberAsync(long userId, long tenantId);
        Task<bool> IsRoleInUseAsync(long roleId);
        Task<int> CountActiveOwnersAsync(long tenantId);
        Task<long> CreateAsync(Member member, IDbConnection? connection = null, IDbTransaction? transaction = null);
        Task UpdateRoleAsync(long memberId, long roleId, string? modifiedBy = null);
        Task UpdateStatusAsync(long memberId, bool isActive, string? modifiedBy = null);
        Task SoftDeleteAsync(long memberId, string? modifiedBy = null);

    }
}
