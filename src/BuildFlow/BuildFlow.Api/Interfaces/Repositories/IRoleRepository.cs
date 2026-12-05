using BuildFlow.Domain.Entities;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface IRoleRepository
    {
        Task<Role?> GetByIdAsync(long id);
        Task<Role?> GetByNameAsync(string name, long? tenantId = null);
        Task<IEnumerable<Role>> GetAvailableRolesForTenantAsync(long tenantId);
        Task<bool> ExistsByNameAsync(string name, long? tenantId, long? excludeRoleId = null);
        Task<long> CreateAsync(Role role);
        Task UpdateAsync(Role role);
        Task SoftDeleteAsync(long roleId, string? modifiedBy = null);
    }
}
