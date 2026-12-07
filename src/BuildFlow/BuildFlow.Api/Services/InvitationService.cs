using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Security.Cryptography;

namespace BuildFlow.Api.Services
{
    public class InvitationService : IInvitationService
    {
        private readonly ITenantInvitationRepository _invitationRepository;
        private readonly IMemberRepository _memberRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly ITenantRepository _tenantRepository;
        private readonly INotificationService _notificationService;
        private readonly IDbConnectionFactory _connectionFactory;

        public InvitationService(
            ITenantInvitationRepository invitationRepository,
            IMemberRepository memberRepository,
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            ITenantRepository tenantRepository,
            INotificationService notificationService,
            IDbConnectionFactory connectionFactory)
        {
            _invitationRepository = invitationRepository;
            _memberRepository = memberRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _tenantRepository = tenantRepository;
            _notificationService = notificationService;
            _connectionFactory = connectionFactory;
        }

        public async Task<ApiResponse<string>> SendInvitationAsync(long currentUserId, long tenantId, CreateInvitationDto request)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(currentUserId, tenantId);
            if (membership is null || !membership.IsActive)
                return ApiResponse<string>.FailureResponse("Access denied.");

            var currentRole = await _roleRepository.GetByIdAsync(membership.RoleId);
            if (currentRole?.Name is not ("Owner" or "Admin"))
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can send invitations.");

            var email = request.Email.Trim().ToLowerInvariant();
            var existingUser = await _userRepository.GetByEmailAsync(email);
            if (existingUser is not null)
            {
                var alreadyMember = await _memberRepository.GetByUserAndTenantAsync(existingUser.Id, tenantId);
                if (alreadyMember is not null)
                    return ApiResponse<string>.FailureResponse("This user is already a member of the workspace.");
            }

            if (await _invitationRepository.HasPendingInvitationAsync(tenantId, email))
                return ApiResponse<string>.FailureResponse("An active invitation has already been sent to this email.");

            var role = await _roleRepository.GetByIdAsync(request.RoleId);
            if (role is null || (role.TenantId is not null && role.TenantId != tenantId))
                return ApiResponse<string>.FailureResponse("Invalid role selected.");

            var invitation = new TenantInvitation
            {
                TenantId = tenantId,
                Email = email,
                RoleId = role.Id,
                Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant(),
                InvitedByUserId = currentUserId,
                Status = "Pending",
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedBy = currentUserId.ToString()
            };

            await _invitationRepository.CreateAsync(invitation);

            // Trigger In-App Notification if the invited email belongs to a registered user
            if (existingUser is not null)
            {
                var tenant = await _tenantRepository.GetByIdAsync(tenantId);
                await _notificationService.NotifyUserAsync(
                    existingUser.Id,
                    tenantId,
                    "Workspace Invitation",
                    $"You have been invited to join '{tenant?.Name ?? "a workspace"}' as {role.Name}.",
                    "Invitation",
                    "/workspaces");
            }

            return ApiResponse<string>.SuccessResponse($"Invitation sent to {email}.");
        }

        public async Task<ApiResponse<IEnumerable<InvitationResponse>>> GetTenantInvitationsAsync(long currentUserId, long tenantId)
        {
            if (!await _memberRepository.IsMemberAsync(currentUserId, tenantId))
                return ApiResponse<IEnumerable<InvitationResponse>>.FailureResponse("Access denied.");

            var invites = await _invitationRepository.GetPendingByTenantAsync(tenantId);
            return ApiResponse<IEnumerable<InvitationResponse>>.SuccessResponse("Invitations retrieved.", invites);
        }

        public async Task<ApiResponse<IEnumerable<InvitationResponse>>> GetMyPendingInvitationsAsync(long userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
                return ApiResponse<IEnumerable<InvitationResponse>>.FailureResponse("User not found.");

            var invites = await _invitationRepository.GetPendingByEmailAsync(user.Email);
            return ApiResponse<IEnumerable<InvitationResponse>>.SuccessResponse("Pending invitations retrieved.", invites);
        }

        public async Task<ApiResponse<string>> AcceptInvitationAsync(long userId, string token)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
                return ApiResponse<string>.FailureResponse("User not found.");

            var invitation = await _invitationRepository.GetByTokenAsync(token);
            if (invitation is null || invitation.Status != "Pending")
                return ApiResponse<string>.FailureResponse("Invalid or already processed invitation.");

            if (invitation.IsExpired)
                return ApiResponse<string>.FailureResponse("This invitation has expired.");

            if (!string.Equals(invitation.Email, user.Email, StringComparison.OrdinalIgnoreCase))
                return ApiResponse<string>.FailureResponse("This invitation was sent to a different email address.");

            var existingMember = await _memberRepository.GetByUserAndTenantAsync(userId, invitation.TenantId);
            if (existingMember is not null)
            {
                await _invitationRepository.UpdateStatusAsync(invitation.Id, "Accepted");
                return ApiResponse<string>.SuccessResponse("You are already a member of this workspace.");
            }

            using var connection = _connectionFactory.CreateConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                var member = new Member
                {
                    UserId = userId,
                    TenantId = invitation.TenantId,
                    RoleId = invitation.RoleId,
                    IsActive = true,
                    CreatedBy = userId.ToString()
                };

                await _memberRepository.CreateAsync(member, connection, transaction);
                await _invitationRepository.UpdateStatusAsync(invitation.Id, "Accepted", connection, transaction);
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }

            // Notify inviter that user accepted
            var tenant = await _tenantRepository.GetByIdAsync(invitation.TenantId);
            await _notificationService.NotifyUserAsync(
                invitation.InvitedByUserId,
                invitation.TenantId,
                "Invitation Accepted",
                $"{user.FirstName} {user.LastName} accepted your invitation to '{tenant?.Name}'.",
                "MemberJoined",
                "/members");

            return ApiResponse<string>.SuccessResponse("Invitation accepted! Workspace joined.");
        }

        public async Task<ApiResponse<string>> DeclineInvitationAsync(long userId, string token)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            var invitation = await _invitationRepository.GetByTokenAsync(token);

            if (user is null || invitation is null || invitation.Status != "Pending")
                return ApiResponse<string>.FailureResponse("Invalid invitation.");

            if (!string.Equals(invitation.Email, user.Email, StringComparison.OrdinalIgnoreCase))
                return ApiResponse<string>.FailureResponse("Unauthorized.");

            await _invitationRepository.UpdateStatusAsync(invitation.Id, "Declined");
            return ApiResponse<string>.SuccessResponse("Invitation declined.");
        }

        public async Task<ApiResponse<string>> RevokeInvitationAsync(long currentUserId, long tenantId, long invitationId)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(currentUserId, tenantId);
            if (membership is null || !membership.IsActive)
                return ApiResponse<string>.FailureResponse("Access denied.");

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);
            if (role?.Name is not ("Owner" or "Admin"))
                return ApiResponse<string>.FailureResponse("Only Owner or Admin can revoke invitations.");

            var invitation = await _invitationRepository.GetByIdAsync(invitationId);
            if (invitation is null || invitation.TenantId != tenantId)
                return ApiResponse<string>.FailureResponse("Invitation not found.");

            await _invitationRepository.UpdateStatusAsync(invitationId, "Revoked");
            return ApiResponse<string>.SuccessResponse("Invitation revoked.");
        }
    }
}
