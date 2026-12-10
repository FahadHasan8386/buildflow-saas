using BuildFlow.Api.Extensions;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildFlow.Api.Controllers
{

    [Authorize]
    [ApiController]
    [Route("api")]
    public class InvitationsController : ControllerBase
    {
        private readonly IInvitationService _invitationService;

        public InvitationsController(IInvitationService invitationService)
        {
            _invitationService = invitationService;
        }

        [HttpPost("tenants/{tenantId:long}/invitations")]
        public async Task<IActionResult> SendInvitation(long tenantId, [FromBody] CreateInvitationDto request)
        {
            var result = await _invitationService.SendInvitationAsync(User.GetUserId(), tenantId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpGet("tenants/{tenantId:long}/invitations")]
        public async Task<IActionResult> GetTenantInvitations(long tenantId)
        {
            var result = await _invitationService.GetTenantInvitationsAsync(User.GetUserId(), tenantId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("tenants/{tenantId:long}/invitations/{invitationId:long}")]
        public async Task<IActionResult> RevokeInvitation(long tenantId, long invitationId)
        {
            var result = await _invitationService.RevokeInvitationAsync(User.GetUserId(), tenantId, invitationId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpGet("invitations/pending")]
        public async Task<IActionResult> GetMyPendingInvitations()
        {
            var result = await _invitationService.GetMyPendingInvitationsAsync(User.GetUserId());
            return Ok(result);
        }

        [HttpPost("invitations/{token}/accept")]
        public async Task<IActionResult> AcceptInvitation(string token)
        {
            var result = await _invitationService.AcceptInvitationAsync(User.GetUserId(), token);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("invitations/{token}/decline")]
        public async Task<IActionResult> DeclineInvitation(string token)
        {
            var result = await _invitationService.DeclineInvitationAsync(User.GetUserId(), token);
            return result.Success ? Ok(result) : BadRequest(result);
        }
    }

}
