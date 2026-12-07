using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Services
{
    public class MemberService : IMemberService
    {
        private readonly IMemberRepository _memberRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly INotificationService _notificationService;

        public MemberService(
            IMemberRepository memberRepository,
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            INotificationService notificationService)
        {
            _memberRepository = memberRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _notificationService = notificationService;
        }

        public async Task<ApiResponse<PagedResponse<MemberResponse>>> GetTenantMembersAsync(
        long currentUserId, long tenantId, int pageNumber = 1, int pageSize = 20, string? searchTerm = null)
        {
            if (!await _memberRepository.IsMemberAsync(currentUserId, tenantId))
            {
                return ApiResponse<PagedResponse<MemberResponse>>.FailureResponse("Access denied to this workspace.");
            }

            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var (items, totalCount) = await _memberRepository.GetPagedByTenantAsync(tenantId, pageNumber, pageSize, searchTerm);

            var response = new PagedResponse<MemberResponse>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return ApiResponse<PagedResponse<MemberResponse>>.SuccessResponse("Members retrieved.", response);
        }

        public async Task<ApiResponse<MemberResponse>> AddMemberAsync(
            long currentUserId, long tenantId, AddMemberDto request)
        {
            if (!await CanManageMembersAsync(currentUserId, tenantId))
            {
                return ApiResponse<MemberResponse>.FailureResponse("Only Owner or Admin can add members.");
            }

            var userToAdd = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant());
            if (userToAdd is null || !userToAdd.IsActive)
            {
                return ApiResponse<MemberResponse>.FailureResponse("No active user found with this email. Send an invitation instead.");
            }

            var existingMember = await _memberRepository.GetByUserAndTenantAsync(userToAdd.Id, tenantId);
            if (existingMember is not null)
            {
                return ApiResponse<MemberResponse>.FailureResponse("User is already a member of this workspace.");
            }

            var role = await _roleRepository.GetByIdAsync(request.RoleId);
            if (role is null || (role.TenantId is not null && role.TenantId != tenantId))
            {
                return ApiResponse<MemberResponse>.FailureResponse("Invalid role selected for this workspace.");
            }

            var member = new Member
            {
                UserId = userToAdd.Id,
                TenantId = tenantId,
                RoleId = role.Id,
                IsActive = true,
                CreatedBy = currentUserId.ToString()
            };

            var memberId = await _memberRepository.CreateAsync(member);
            var details = await _memberRepository.GetMemberDetailsAsync(memberId, tenantId);

            return ApiResponse<MemberResponse>.SuccessResponse("Member added successfully.", details);
        }

        public async Task<ApiResponse<string>> UpdateMemberRoleAsync(
            long currentUserId, long tenantId, long memberId, UpdateMemberRoleDto request)
        {
            if (!await CanManageMembersAsync(currentUserId, tenantId))
            {
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can update member roles.");
            }

            var targetMember = await _memberRepository.GetByIdAsync(memberId);
            if (targetMember is null || targetMember.TenantId != tenantId)
            {
                return ApiResponse<string>.FailureResponse("Member not found in this workspace.");
            }

            var newRole = await _roleRepository.GetByIdAsync(request.RoleId);
            if (newRole is null || (newRole.TenantId is not null && newRole.TenantId != tenantId))
            {
                return ApiResponse<string>.FailureResponse("Invalid role selected.");
            }

            var currentTargetRole = await _roleRepository.GetByIdAsync(targetMember.RoleId);
            if (currentTargetRole?.Name == "Owner" && newRole.Name != "Owner")
            {
                var ownerCount = await _memberRepository.CountActiveOwnersAsync(tenantId);
                if (ownerCount <= 1)
                {
                    return ApiResponse<string>.FailureResponse("Cannot change role of the last active Owner.");
                }
            }

            await _memberRepository.UpdateRoleAsync(memberId, newRole.Id, currentUserId.ToString());
            if (targetMember.UserId != currentUserId)
            {
                await _notificationService.NotifyUserAsync(
                    targetMember.UserId,
                    tenantId,
                    "Workspace Role Updated",
                    $"Your workspace role has been updated to '{newRole.Name}'.",
                    "RoleUpdated",
                    "/members");
            }
            return ApiResponse<string>.SuccessResponse("Member role updated successfully.");
        }

        public async Task<ApiResponse<string>> UpdateMemberStatusAsync(
            long currentUserId, long tenantId, long memberId, bool isActive)
        {
            if (!await CanManageMembersAsync(currentUserId, tenantId))
            {
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can update member status.");
            }

            var targetMember = await _memberRepository.GetByIdAsync(memberId);
            if (targetMember is null || targetMember.TenantId != tenantId)
            {
                return ApiResponse<string>.FailureResponse("Member not found in this workspace.");
            }

            if (!isActive)
            {
                var targetRole = await _roleRepository.GetByIdAsync(targetMember.RoleId);
                if (targetRole?.Name == "Owner" && await _memberRepository.CountActiveOwnersAsync(tenantId) <= 1)
                {
                    return ApiResponse<string>.FailureResponse("Cannot deactivate the last active Owner.");
                }
            }

            await _memberRepository.UpdateStatusAsync(memberId, isActive, currentUserId.ToString());
            return ApiResponse<string>.SuccessResponse(isActive ? "Member activated." : "Member deactivated.");
        }

        public async Task<ApiResponse<string>> RemoveMemberAsync(
            long currentUserId, long tenantId, long memberId)
        {
            if (!await CanManageMembersAsync(currentUserId, tenantId))
            {
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can remove members.");
            }

            var targetMember = await _memberRepository.GetByIdAsync(memberId);
            if (targetMember is null || targetMember.TenantId != tenantId)
            {
                return ApiResponse<string>.FailureResponse("Member not found in this workspace.");
            }

            var targetRole = await _roleRepository.GetByIdAsync(targetMember.RoleId);
            if (targetRole?.Name == "Owner" && await _memberRepository.CountActiveOwnersAsync(tenantId) <= 1)
            {
                return ApiResponse<string>.FailureResponse("Cannot remove the last active Owner.");
            }

            await _memberRepository.SoftDeleteAsync(memberId, currentUserId.ToString());
            return ApiResponse<string>.SuccessResponse("Member removed from workspace.");
        }

        private async Task<bool> CanManageMembersAsync(long userId, long tenantId)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(userId, tenantId);
            if (membership is null || !membership.IsActive) return false;

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);
            return role?.Name is "Owner" or "Admin";
        }
    }
}
