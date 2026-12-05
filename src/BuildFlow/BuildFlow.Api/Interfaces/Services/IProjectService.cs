using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface IProjectService
    {
        Task<ApiResponse<IEnumerable<ProjectResponse>>> GetProjectsAsync(long userId, long tenantId);
        Task<ApiResponse<ProjectResponse>> CreateProjectAsync(long userId, long tenantId, CreateProjectDto request);
        Task<ApiResponse<string>> UpdateProjectAsync(long userId, long tenantId, long projectId, UpdateProjectDto request);
        Task<ApiResponse<string>> DeleteProjectAsync(long userId, long tenantId, long projectId);

        Task<ApiResponse<IEnumerable<WorkTaskResponse>>> GetTasksAsync(long userId, long tenantId, long projectId);
        Task<ApiResponse<WorkTaskResponse>> CreateTaskAsync(long userId, long tenantId, long projectId, CreateWorkTaskDto request);
        Task<ApiResponse<string>> UpdateTaskAsync(long userId, long tenantId, long taskId, UpdateWorkTaskDto request);
        Task<ApiResponse<string>> UpdateTaskStatusAsync(long userId, long tenantId, long taskId, string status);
        Task<ApiResponse<string>> DeleteTaskAsync(long userId, long tenantId, long taskId);
    }
}
