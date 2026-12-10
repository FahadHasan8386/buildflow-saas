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
    public class RolesController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RolesController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        [HttpGet]
        public async Task<IActionResult> GetRoles(long tenantId)
        {
            var result = await _roleService.GetTenantRolesAsync(User.GetUserId(), tenantId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCustomRole(long tenantId, [FromBody] RoleDto request)
        {
            var result = await _roleService.CreateCustomRoleAsync(User.GetUserId(), tenantId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("{roleId:long}")]
        public async Task<IActionResult> UpdateCustomRole(long tenantId, long roleId, [FromBody] RoleDto request)
        {
            var result = await _roleService.UpdateCustomRoleAsync(User.GetUserId(), tenantId, roleId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("{roleId:long}")]
        public async Task<IActionResult> DeleteCustomRole(long tenantId, long roleId)
        {
            var result = await _roleService.DeleteCustomRoleAsync(User.GetUserId(), tenantId, roleId);
            return result.Success ? Ok(result) : BadRequest(result);
        }
    }

}
