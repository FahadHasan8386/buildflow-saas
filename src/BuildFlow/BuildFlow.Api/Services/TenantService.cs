
using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Text.RegularExpressions;

namespace BuildFlow.Api.Services
{
    public class TenantService : ITenantService
    {
        private readonly ITenantRepository _tenantRepository;
        private readonly IMemberRepository _memberRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IDbConnectionFactory _connectionFactory;


        public TenantService(
            ITenantRepository tenantRepository,
            IMemberRepository memberRepository,
            IRoleRepository roleRepository,
            IDbConnectionFactory connectionFactory)
        {
            _tenantRepository = tenantRepository;
            _memberRepository = memberRepository;
            _roleRepository = roleRepository;
            _connectionFactory = connectionFactory;
        }

        public async Task<ApiResponse<TenantResponse>> CreateTenantAsync(long userId, CreateTenantDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return ApiResponse<TenantResponse>.FailureResponse("Tenant name is required.");
            }

            var slug = GenerateSlug(string.IsNullOrWhiteSpace(request.Slug) ? request.Name : request.Slug);
            if (await _tenantRepository.ExistsBySlugAsync(slug))
            {
                slug = $"{slug}-{Guid.NewGuid().ToString("N")[..6]}";
            }

            var ownerRole = await _roleRepository.GetByNameAsync("Owner", null);
            if (ownerRole is null)
            {
                return ApiResponse<TenantResponse>.FailureResponse("System 'Owner' role not found. Please run database seed.");
            }

            var tenant = new Tenant
            {
                Name = request.Name.Trim(),
                Slug = slug,
                IsActive = true,
                CreatedBy = userId.ToString()
            };

            long tenantId;
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                using var transaction = connection.BeginTransaction();
                try
                {
                    tenantId = await _tenantRepository.CreateAsync(tenant, connection, transaction);

                    var ownerMember = new Member
                    {
                        UserId = userId,
                        TenantId = tenantId,
                        RoleId = ownerRole.Id,
                        IsActive = true,
                        CreatedBy = userId.ToString()
                    };

                    await _memberRepository.CreateAsync(ownerMember, connection, transaction);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            var response = new TenantResponse
            {
                Id = tenantId,
                Name = tenant.Name,
                Slug = tenant.Slug,
                IsActive = tenant.IsActive,
                RoleName = ownerRole.Name,
                CreatedAt = tenant.CreatedAt
            };

            return ApiResponse<TenantResponse>.SuccessResponse("Workspace created successfully.", response);
        }

        public async Task<ApiResponse<IEnumerable<TenantResponse>>> GetMyTenantsAsync(long userId)
        {
            var tenants = await _tenantRepository.GetTenantsByUserIdAsync(userId);
            return ApiResponse<IEnumerable<TenantResponse>>.SuccessResponse("Workspaces retrieved.", tenants);
        }

        public async Task<ApiResponse<TenantResponse>> GetTenantByIdAsync(long userId, long tenantId)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(userId, tenantId);
            if (membership is null || !membership.IsActive)
            {
                return ApiResponse<TenantResponse>.FailureResponse("Access denied to this workspace.");
            }

            var tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant is null)
            {
                return ApiResponse<TenantResponse>.FailureResponse("Workspace not found.");
            }

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);

            var response = new TenantResponse
            {
                Id = tenant.Id,
                Name = tenant.Name,
                Slug = tenant.Slug,
                IsActive = tenant.IsActive,
                RoleName = role?.Name,
                CreatedAt = tenant.CreatedAt
            };

            return ApiResponse<TenantResponse>.SuccessResponse("Workspace details retrieved.", response);
        }

        public async Task<ApiResponse<TenantResponse>> UpdateTenantAsync(long userId, long tenantId, UpdateTenantDto request)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(userId, tenantId);
            if (membership is null || !membership.IsActive)
            {
                return ApiResponse<TenantResponse>.FailureResponse("Access denied.");
            }

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);
            if (role?.Name is not ("Owner" or "Admin"))
            {
                return ApiResponse<TenantResponse>.FailureResponse("Only Owner or Admin can update workspace settings.");
            }

            var tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant is null)
            {
                return ApiResponse<TenantResponse>.FailureResponse("Workspace not found.");
            }

            var normalizedSlug = GenerateSlug(request.Slug);
            if (await _tenantRepository.ExistsBySlugAsync(normalizedSlug, tenantId))
            {
                return ApiResponse<TenantResponse>.FailureResponse("Slug is already taken by another workspace.");
            }

            tenant.Name = request.Name.Trim();
            tenant.Slug = normalizedSlug;
            tenant.ModifiedBy = userId.ToString();

            await _tenantRepository.UpdateAsync(tenant);

            var response = new TenantResponse
            {
                Id = tenant.Id,
                Name = tenant.Name,
                Slug = tenant.Slug,
                IsActive = tenant.IsActive,
                RoleName = role.Name,
                CreatedAt = tenant.CreatedAt
            };

            return ApiResponse<TenantResponse>.SuccessResponse("Workspace updated successfully.", response);
        }

        public async Task<ApiResponse<string>> DeleteTenantAsync(long userId, long tenantId)
        {
            var membership = await _memberRepository.GetByUserAndTenantAsync(userId, tenantId);
            if (membership is null || !membership.IsActive)
            {
                return ApiResponse<string>.FailureResponse("Access denied.");
            }

            var role = await _roleRepository.GetByIdAsync(membership.RoleId);
            if (role?.Name != "Owner")
            {
                return ApiResponse<string>.FailureResponse("Only the workspace Owner can delete the workspace.");
            }

            await _tenantRepository.SoftDeleteAsync(tenantId, userId.ToString());
            return ApiResponse<string>.SuccessResponse("Workspace deleted successfully.");
        }

        private static string GenerateSlug(string input)
        {
            var slug = input.Trim().ToLowerInvariant();
            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = Regex.Replace(slug, @"\s+", "-").Trim('-');
            return string.IsNullOrEmpty(slug) ? $"workspace-{Guid.NewGuid().ToString("N")[..6]}" : slug;
        }
    }
}
