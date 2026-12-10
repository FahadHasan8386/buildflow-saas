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
    public class MembersController : ControllerBase
    {
        private readonly IMemberService _memberService;

        public MembersController(IMemberService memberService)
        {
            _memberService = memberService;
        }

        [HttpGet]
        public async Task<IActionResult> GetMembers(long tenantId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
        {
            var result = await _memberService.GetTenantMembersAsync(User.GetUserId(), tenantId, pageNumber, pageSize, search);
            return result.Success ? Ok(result) : Forbid();
        }

        [HttpPost]
        public async Task<IActionResult> AddMember(long tenantId, [FromBody] AddMemberDto request)
        {
            var result = await _memberService.AddMemberAsync(User.GetUserId(), tenantId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPatch("{memberId:long}/role")]
        public async Task<IActionResult> UpdateRole(long tenantId, long memberId, [FromBody] UpdateMemberRoleDto request)
        {
            var result = await _memberService.UpdateMemberRoleAsync(User.GetUserId(), tenantId, memberId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPatch("{memberId:long}/status")]
        public async Task<IActionResult> UpdateStatus(long tenantId, long memberId, [FromQuery] bool isActive)
        {
            var result = await _memberService.UpdateMemberStatusAsync(User.GetUserId(), tenantId, memberId, isActive);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("{memberId:long}")]
        public async Task<IActionResult> RemoveMember(long tenantId, long memberId)
        {
            var result = await _memberService.RemoveMemberAsync(User.GetUserId(), tenantId, memberId);
            return result.Success ? Ok(result) : BadRequest(result);
        }
    }

}
