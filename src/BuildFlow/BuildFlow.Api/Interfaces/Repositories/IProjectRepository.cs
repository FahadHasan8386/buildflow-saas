using BuildFlow.Domain.Entities;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface IProjectRepository
    {
        Task<Project?> GetByIdAsync(long id);
        Task<bool> ExistsByCodeAsync(long tenantId, string code);
        Task<IEnumerable<ProjectResponse>> GetByTenantAsync(long tenantId);
        Task<long> CreateAsync(Project project);
        Task UpdateAsync(Project project);
        Task SoftDeleteAsync(long projectId, string? modifiedBy = null);
    }
}
}
