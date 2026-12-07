using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Services
{
    public class RoleService : IRoleService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IMemberRepository _memberRepository;

        public RoleService(IRoleRepository roleRepository, IMemberRepository memberRepository)
        {
            _roleRepository = roleRepository;
            _memberRepository = memberRepository;
        }

        public async Task<ApiResponse<IEnumerable<RoleResponse>>> GetTenantRolesAsync(long currentUserId, long tenantId)
        {
            if (!await _memberRepository.IsMemberAsync(currentUserId, tenantId))
            {
                return ApiResponse<IEnumerable<RoleResponse>>.FailureResponse("Access denied to this workspace.");
            }

            var roles = await _roleRepository.GetAvailableRolesForTenantAsync(tenantId);
            var response = roles.Select(r => new RoleResponse
            {
                Id = r.Id,
                TenantId = r.TenantId,
                Name = r.Name,
                Description = r.Description
            });

            return ApiResponse<IEnumerable<RoleResponse>>.SuccessResponse("Roles retrieved.", response);
        }

        public async Task<ApiResponse<RoleResponse>> CreateCustomRoleAsync(long currentUserId, long tenantId, RoleDto request)
        {
            if (!await CanManageRolesAsync(currentUserId, tenantId))
            {
                return ApiResponse<RoleResponse>.FailureResponse("Only Owner or Admin can create custom roles.");
            }

            var roleName = request.Name.Trim();
            if (string.IsNullOrWhiteSpace(roleName))
            {
                return ApiResponse<RoleResponse>.FailureResponse("Role name is required.");
            }

            if (await _roleRepository.ExistsByNameAsync(roleName, tenantId))
            {
                return ApiResponse<RoleResponse>.FailureResponse("A role with this name already exists.");
            }

            var role = new Role
            {
                TenantId = tenantId,
                Name = roleName,
                Description = request.Description?.Trim(),
                CreatedBy = currentUserId.ToString()
            };

            var roleId = await _roleRepository.CreateAsync(role);

            return ApiResponse<RoleResponse>.SuccessResponse("Custom role created.", new RoleResponse
            {
                Id = roleId,
                TenantId = role.TenantId,
                Name = role.Name,
                Description = role.Description
            });
        }

        public async Task<ApiResponse<RoleResponse>> UpdateCustomRoleAsync(long currentUserId, long tenantId, long roleId, RoleDto request)
        {
            if (!await CanManageRolesAsync(currentUserId, tenantId))
            {
                return ApiResponse<RoleResponse>.FailureResponse("Only Owner or Admin can update custom roles.");
            }

            var role = await _roleRepository.GetByIdAsync(roleId);
            if (role is null || role.TenantId != tenantId)
            {
                return ApiResponse<RoleResponse>.FailureResponse("Custom role not found or cannot modify system roles.");
            }

            var roleName = request.Name.Trim();
            if (await _roleRepository.ExistsByNameAsync(roleName, tenantId, roleId))
            {
                return ApiResponse<RoleResponse>.FailureResponse("Another role with this name already exists.");
            }

            role.Name = roleName;
            role.Description = request.Description?.Trim();
            role.ModifiedBy = currentUserId.ToString();

            await _roleRepository.UpdateAsync(role);

            return ApiResponse<RoleResponse>.SuccessResponse("Custom role updated.", new RoleResponse
            {
                Id = role.Id,
                TenantId = role.TenantId,
                Name = role.Name,
                Description = role.Description
            });
        }

        public async Task<ApiResponse<string>> DeleteCustomRoleAsync(long currentUserId, long tenantId, long roleId)
        {
            if (!await CanManageRolesAsync(currentUserId, tenantId))
            {
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can delete custom roles.");
            }

            var role = await _roleRepository.GetByIdAsync(roleId);
            if (role is null || role.TenantId != tenantId)
            {
                return ApiResponse<string>.FailureResponse("Custom role not found or cannot delete system roles.");
            }

            if (await _memberRepository.IsRoleInUseAsync(roleId))
            {
                return ApiResponse<string>.FailureResponse("Cannot delete role while members are assigned to it.");
            }

            await _roleRepository.SoftDeleteAsync(roleId, currentUserId.ToString());
            return ApiResponse<string>.SuccessResponse("Custom role deleted.");
        }

        private async Task<bool> CanManageRolesAsync(long userId, long tenantId)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(userId, tenantId);
            if (membership is null || !membership.IsActive) return false;

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);
            return role?.Name is "Owner" or "Admin";
        }
    }
}
