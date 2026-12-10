using BuildFlow.Api.Extensions;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildFlow.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TenantsController : ControllerBase
    {
        private readonly ITenantService _tenantService;

        public TenantsController(ITenantService tenantService)
        {
            _tenantService = tenantService;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTenantDto request)
        {
            var result = await _tenantService.CreateTenantAsync(User.GetUserId(), request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyTenants()
        {
            var result = await _tenantService.GetMyTenantsAsync(User.GetUserId());
            return Ok(result);
        }

        [HttpGet("{tenantId:long}")]
        public async Task<IActionResult> GetById(long tenantId)
        {
            var result = await _tenantService.GetTenantByIdAsync(User.GetUserId(), tenantId);
            return result.Success ? Ok(result) : NotFound(result);
        }

        [HttpPut("{tenantId:long}")]
        public async Task<IActionResult> Update(long tenantId, [FromBody] UpdateTenantDto request)
        {
            var result = await _tenantService.UpdateTenantAsync(User.GetUserId(), tenantId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("{tenantId:long}")]
        public async Task<IActionResult> Delete(long tenantId)
        {
            var result = await _tenantService.DeleteTenantAsync(User.GetUserId(), tenantId);
            return result.Success ? Ok(result) : BadRequest(result);
        }

    }
}
