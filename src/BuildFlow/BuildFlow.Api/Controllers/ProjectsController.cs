using BuildFlow.Api.Extensions;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildFlow.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/tenants/{tenantId:long}/[controller]")]
    public class ProjectsController : ControllerBase
    {
        private readonly IProjectService _projectService;

        public ProjectsController(IProjectService projectService)
        {
            _projectService = projectService;
        }

        [HttpGet]
        public async Task<IActionResult> GetProjects(long tenantId)
        {
            var result = await _projectService.GetProjectsAsync(User.GetUserId(), tenantId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateProject(long tenantId, [FromBody] CreateProjectDto request)
        {
            var result = await _projectService.CreateProjectAsync(User.GetUserId(), tenantId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("{projectId:long}")]
        public async Task<IActionResult> UpdateProject(long tenantId, long projectId, [FromBody] UpdateProjectDto request)
        {
            var result = await _projectService.UpdateProjectAsync(User.GetUserId(), tenantId, projectId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("{projectId:long}")]
        public async Task<IActionResult> DeleteProject(long tenantId, long projectId)
        {
            var result = await _projectService.DeleteProjectAsync(User.GetUserId(), tenantId, projectId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpGet("{projectId:long}/tasks")]
        public async Task<IActionResult> GetTasks(long tenantId, long projectId)
        {
            var result = await _projectService.GetTasksAsync(User.GetUserId(), tenantId, projectId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("{projectId:long}/tasks")]
        public async Task<IActionResult> CreateTask(long tenantId, long projectId, [FromBody] CreateWorkTaskDto request)
        {
            var result = await _projectService.CreateTaskAsync(User.GetUserId(), tenantId, projectId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("tasks/{taskId:long}")]
        public async Task<IActionResult> UpdateTask(long tenantId, long taskId, [FromBody] UpdateWorkTaskDto request)
        {
            var result = await _projectService.UpdateTaskAsync(User.GetUserId(), tenantId, taskId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPatch("tasks/{taskId:long}/status")]
        public async Task<IActionResult> UpdateTaskStatus(long tenantId, long taskId, [FromQuery] string status)
        {
            var result = await _projectService.UpdateTaskStatusAsync(User.GetUserId(), tenantId, taskId, status);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("tasks/{taskId:long}")]
        public async Task<IActionResult> DeleteTask(long tenantId, long taskId)
        {
            var result = await _projectService.DeleteTaskAsync(User.GetUserId(), tenantId, taskId);
            return result.Success ? Ok(result) : BadRequest(result);
        }
    }

}
