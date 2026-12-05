using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface IWorkTaskRepository
    {
        Task<WorkTask?> GetByIdAsync(long id);
        Task<IEnumerable<WorkTaskResponse>> GetByProjectAsync(long tenantId, long projectId);
        Task<long> CreateAsync(WorkTask task);
        Task UpdateAsync(WorkTask task);
        Task UpdateStatusAsync(long taskId, string status, string? modifiedBy = null);
        Task SoftDeleteAsync(long taskId, string? modifiedBy = null);
    }
}
