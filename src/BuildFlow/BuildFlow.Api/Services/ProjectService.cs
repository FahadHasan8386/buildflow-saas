using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IWorkTaskRepository _taskRepository;
        private readonly IMemberRepository _memberRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly INotificationService _notificationService;

        public ProjectService(
            IProjectRepository projectRepository,
            IWorkTaskRepository taskRepository,
            IMemberRepository memberRepository,
            IRoleRepository roleRepository,
            INotificationService notificationService)
        {
            _projectRepository = projectRepository;
            _taskRepository = taskRepository;
            _memberRepository = memberRepository;
            _roleRepository = roleRepository;
            _notificationService = notificationService;
        }

        public async Task<ApiResponse<IEnumerable<ProjectResponse>>> GetProjectsAsync(long userId, long tenantId)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<IEnumerable<ProjectResponse>>.FailureResponse("Access denied.");

            var projects = await _projectRepository.GetByTenantAsync(tenantId);
            return ApiResponse<IEnumerable<ProjectResponse>>.SuccessResponse("Projects retrieved.", projects);
        }

        public async Task<ApiResponse<ProjectResponse>> CreateProjectAsync(long userId, long tenantId, CreateProjectDto request)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<ProjectResponse>.FailureResponse("Access denied.");

            var code = request.Code.Trim().ToUpperInvariant();
            if (await _projectRepository.ExistsByCodeAsync(tenantId, code))
                return ApiResponse<ProjectResponse>.FailureResponse($"Project code '{code}' already exists in this workspace.");

            var project = new Project
            {
                TenantId = tenantId,
                Name = request.Name.Trim(),
                Code = code,
                Description = request.Description?.Trim(),
                Status = "Active",
                CreatedBy = userId.ToString()
            };

            var id = await _projectRepository.CreateAsync(project);

            return ApiResponse<ProjectResponse>.SuccessResponse("Project created.", new ProjectResponse
            {
                Id = id,
                TenantId = tenantId,
                Name = project.Name,
                Code = project.Code,
                Description = project.Description,
                Status = project.Status,
                CreatedAt = project.CreatedAt
            });
        }

        public async Task<ApiResponse<string>> UpdateProjectAsync(long userId, long tenantId, long projectId, UpdateProjectDto request)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<string>.FailureResponse("Access denied.");

            var project = await _projectRepository.GetByIdAsync(projectId);
            if (project is null || project.TenantId != tenantId)
                return ApiResponse<string>.FailureResponse("Project not found.");

            project.Name = request.Name.Trim();
            project.Description = request.Description?.Trim();
            project.Status = request.Status;
            project.ModifiedBy = userId.ToString();

            await _projectRepository.UpdateAsync(project);
            return ApiResponse<string>.SuccessResponse("Project updated.");
        }

        public async Task<ApiResponse<string>> DeleteProjectAsync(long userId, long tenantId, long projectId)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(userId, tenantId);
            if (membership is null || !membership.IsActive)
                return ApiResponse<string>.FailureResponse("Access denied.");

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);
            if (role?.Name is not ("Owner" or "Admin"))
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can delete projects.");

            var project = await _projectRepository.GetByIdAsync(projectId);
            if (project is null || project.TenantId != tenantId)
                return ApiResponse<string>.FailureResponse("Project not found.");

            await _projectRepository.SoftDeleteAsync(projectId, userId.ToString());
            return ApiResponse<string>.SuccessResponse("Project deleted.");
        }

        public async Task<ApiResponse<IEnumerable<WorkTaskResponse>>> GetTasksAsync(long userId, long tenantId, long projectId)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<IEnumerable<WorkTaskResponse>>.FailureResponse("Access denied.");

            var tasks = await _taskRepository.GetByProjectAsync(tenantId, projectId);
            return ApiResponse<IEnumerable<WorkTaskResponse>>.SuccessResponse("Tasks retrieved.", tasks);
        }

        public async Task<ApiResponse<WorkTaskResponse>> CreateTaskAsync(long userId, long tenantId, long projectId, CreateWorkTaskDto request)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<WorkTaskResponse>.FailureResponse("Access denied.");

            var project = await _projectRepository.GetByIdAsync(projectId);
            if (project is null || project.TenantId != tenantId)
                return ApiResponse<WorkTaskResponse>.FailureResponse("Project not found.");

            var task = new WorkTask
            {
                TenantId = tenantId,
                ProjectId = projectId,
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                Status = "Todo",
                Priority = request.Priority,
                AssigneeMemberId = request.AssigneeMemberId,
                DueDate = request.DueDate,
                CreatedBy = userId.ToString()
            };

            var id = await _taskRepository.CreateAsync(task);

            // Notify assigned member if assigned to someone else
            if (request.AssigneeMemberId.HasValue)
            {
                var assigneeMember = await _memberRepository.GetByIdAsync(request.AssigneeMemberId.Value);
                if (assigneeMember is not null && assigneeMember.UserId != userId)
                {
                    await _notificationService.NotifyUserAsync(
                        assigneeMember.UserId,
                        tenantId,
                        $"New Task Assigned [{project.Code}]",
                        $"You were assigned to '{task.Title}' ({task.Priority} priority).",
                        "TaskAssigned",
                        "/projects");
                }
            }

            return ApiResponse<WorkTaskResponse>.SuccessResponse("Task created.", new WorkTaskResponse
            {
                Id = id,
                TenantId = tenantId,
                ProjectId = projectId,
                ProjectCode = project.Code,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                AssigneeMemberId = task.AssigneeMemberId,
                DueDate = task.DueDate,
                CreatedAt = task.CreatedAt
            });
        }

        public async Task<ApiResponse<string>> UpdateTaskAsync(long userId, long tenantId, long taskId, UpdateWorkTaskDto request)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<string>.FailureResponse("Access denied.");

            var task = await _taskRepository.GetByIdAsync(taskId);
            if (task is null || task.TenantId != tenantId)
                return ApiResponse<string>.FailureResponse("Task not found.");

            var previousAssignee = task.AssigneeMemberId;

            task.Title = request.Title.Trim();
            task.Description = request.Description?.Trim();
            task.Status = request.Status;
            task.Priority = request.Priority;
            task.AssigneeMemberId = request.AssigneeMemberId;
            task.DueDate = request.DueDate;
            task.ModifiedBy = userId.ToString();

            await _taskRepository.UpdateAsync(task);

            if (request.AssigneeMemberId.HasValue && request.AssigneeMemberId != previousAssignee)
            {
                var assigneeMember = await _memberRepository.GetByIdAsync(request.AssigneeMemberId.Value);
                if (assigneeMember is not null && assigneeMember.UserId != userId)
                {
                    await _notificationService.NotifyUserAsync(
                        assigneeMember.UserId,
                        tenantId,
                        "Task Assigned to You",
                        $"You have been assigned to task '{task.Title}'.",
                        "TaskAssigned",
                        "/projects");
                }
            }

            return ApiResponse<string>.SuccessResponse("Task updated.");
        }

        public async Task<ApiResponse<string>> UpdateTaskStatusAsync(long userId, long tenantId, long taskId, string status)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<string>.FailureResponse("Access denied.");

            var task = await _taskRepository.GetByIdAsync(taskId);
            if (task is null || task.TenantId != tenantId)
                return ApiResponse<string>.FailureResponse("Task not found.");

            await _taskRepository.UpdateStatusAsync(taskId, status, userId.ToString());
            return ApiResponse<string>.SuccessResponse("Task status updated.");
        }

        public async Task<ApiResponse<string>> DeleteTaskAsync(long userId, long tenantId, long taskId)
        {
            if (!await _memberRepository.IsMemberAsync(userId, tenantId))
                return ApiResponse<string>.FailureResponse("Access denied.");

            var task = await _taskRepository.GetByIdAsync(taskId);
            if (task is null || task.TenantId != tenantId)
                return ApiResponse<string>.FailureResponse("Task not found.");

            await _taskRepository.SoftDeleteAsync(taskId, userId.ToString());
            return ApiResponse<string>.SuccessResponse("Task deleted.");
        }
    }
}
