using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;

namespace BuildFlow.Client.Services
{
    public interface IProjectClientService
    {
        Task<ApiResponse<IEnumerable<ProjectResponse>>> GetProjectsAsync(long tenantId);
        Task<ApiResponse<ProjectResponse>> CreateProjectAsync(long tenantId, CreateProjectDto request);
        Task<ApiResponse<string>> DeleteProjectAsync(long tenantId, long projectId);
        Task<ApiResponse<IEnumerable<WorkTaskResponse>>> GetTasksAsync(long tenantId, long projectId);
        Task<ApiResponse<WorkTaskResponse>> CreateTaskAsync(long tenantId, long projectId, CreateWorkTaskDto request);
        Task<ApiResponse<string>> UpdateTaskStatusAsync(long tenantId, long taskId, string status);
        Task<ApiResponse<string>> DeleteTaskAsync(long tenantId, long taskId);
    }

    public class ProjectClientService : IProjectClientService
    {
        private readonly HttpClient _http;

        public ProjectClientService(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("AuthorizedApi");
        }

        public async Task<ApiResponse<IEnumerable<ProjectResponse>>> GetProjectsAsync(long tenantId) =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<ProjectResponse>>>($"api/tenants/{tenantId}/projects")
            ?? ApiResponse<IEnumerable<ProjectResponse>>.FailureResponse("Failed to load projects.");

        public async Task<ApiResponse<ProjectResponse>> CreateProjectAsync(long tenantId, CreateProjectDto request)
        {
            var res = await _http.PostAsJsonAsync($"api/tenants/{tenantId}/projects", request);
            return await res.Content.ReadFromJsonAsync<ApiResponse<ProjectResponse>>()
                   ?? ApiResponse<ProjectResponse>.FailureResponse("Failed to create project.");
        }

        public async Task<ApiResponse<string>> DeleteProjectAsync(long tenantId, long projectId)
        {
            var res = await _http.DeleteAsync($"api/tenants/{tenantId}/projects/{projectId}");
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<IEnumerable<WorkTaskResponse>>> GetTasksAsync(long tenantId, long projectId) =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<WorkTaskResponse>>>($"api/tenants/{tenantId}/projects/{projectId}/tasks")
            ?? ApiResponse<IEnumerable<WorkTaskResponse>>.FailureResponse("Failed to load tasks.");

        public async Task<ApiResponse<WorkTaskResponse>> CreateTaskAsync(long tenantId, long projectId, CreateWorkTaskDto request)
        {
            var res = await _http.PostAsJsonAsync($"api/tenants/{tenantId}/projects/{projectId}/tasks", request);
            return await res.Content.ReadFromJsonAsync<ApiResponse<WorkTaskResponse>>()
                   ?? ApiResponse<WorkTaskResponse>.FailureResponse("Failed to create task.");
        }

        public async Task<ApiResponse<string>> UpdateTaskStatusAsync(long tenantId, long taskId, string status)
        {
            var res = await _http.PatchAsync($"api/tenants/{tenantId}/projects/tasks/{taskId}/status?status={Uri.EscapeDataString(status)}", null);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<string>> DeleteTaskAsync(long tenantId, long taskId)
        {
            var res = await _http.DeleteAsync($"api/tenants/{tenantId}/projects/tasks/{taskId}");
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }
    }

}
