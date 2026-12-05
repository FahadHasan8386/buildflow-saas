using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using System.Data;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface ITenantRepository
    {
        Task<Tenant?> GetByIdAsync(long id);
        Task<Tenant?> GetBySlugAsync(string slug);
        Task<bool> ExistsBySlugAsync(string slug, long? excludeTenantId = null);
        Task<IEnumerable<TenantResponse>> GetTenantsByUserIdAsync(long userId);
        Task<long> CreateAsync(Tenant tenant, IDbConnection? connection = null, IDbTransaction? transaction = null);
        Task UpdateAsync(Tenant tenant);
        Task UpdateStatusAsync(long tenantId, bool isActive, string? modifiedBy = null);
        Task SoftDeleteAsync(long tenantId, string? modifiedBy = null);
    }
}
