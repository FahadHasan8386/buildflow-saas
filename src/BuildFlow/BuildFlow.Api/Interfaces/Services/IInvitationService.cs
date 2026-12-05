using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface IInvitationService
    {
        Task<ApiResponse<string>> SendInvitationAsync(long currentUserId, long tenantId, CreateInvitationDto request);
        Task<ApiResponse<IEnumerable<InvitationResponse>>> GetTenantInvitationsAsync(long currentUserId, long tenantId);
        Task<ApiResponse<IEnumerable<InvitationResponse>>> GetMyPendingInvitationsAsync(long userId);
        Task<ApiResponse<string>> AcceptInvitationAsync(long userId, string token);
        Task<ApiResponse<string>> DeclineInvitationAsync(long userId, string token);
        Task<ApiResponse<string>> RevokeInvitationAsync(long currentUserId, long tenantId, long invitationId);
    }
}
