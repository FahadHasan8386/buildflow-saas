using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using Dapper;
using System.Data;

namespace BuildFlow.Api.Repositories
{
    public class TenantRepository : ITenantRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        public TenantRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }
        public async Task<Tenant?> GetByIdAsync(long id)
        {
            const string sql = "SELECT * FROM Tenants WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Tenant>(sql, new { Id = id });
        }

        public async Task<Tenant?> GetBySlugAsync(string slug)
        {
            const string sql = "SELECT * FROM Tenants WHERE Slug = @Slug AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Tenant>(sql, new { Slug = slug });
        }

        public async Task<bool> ExistsBySlugAsync(string slug, long? excludeTenantId = null)
        {
            const string sql = "SELECT COUNT(1) FROM Tenants WHERE Slug = @Slug AND IsDeleted = 0 AND (@ExcludeTenantId IS NULL OR Id <> @ExcludeTenantId);";
            using var connection = _connectionFactory.CreateConnection();
            var count = await connection.ExecuteScalarAsync<int>(sql, new { Slug = slug, ExcludeTenantId = excludeTenantId });
            return count > 0;
        }

        public async Task<IEnumerable<TenantResponse>> GetTenantsByUserIdAsync(long userId)
        {
            const string sql = @"
            SELECT t.Id, t.Name, t.Slug, t.IsActive, r.Name AS RoleName, t.CreatedAt
            FROM Tenants t
            INNER JOIN Members m ON t.Id = m.TenantId
            INNER JOIN Roles r ON m.RoleId = r.Id
            WHERE m.UserId = @UserId AND m.IsActive = 1 AND m.IsDeleted = 0 AND t.IsDeleted = 0
            ORDER BY t.Name ASC;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<TenantResponse>(sql, new { UserId = userId });
        }

        public async Task<long> CreateAsync(Tenant tenant, IDbConnection? connection = null, IDbTransaction? transaction = null)
        {
            const string sql = @"
            INSERT INTO Tenants (Name, Slug, IsActive, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@Name, @Slug, @IsActive, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            if (connection is not null)
                return await connection.ExecuteScalarAsync<long>(sql, tenant, transaction);

            using var newConnection = _connectionFactory.CreateConnection();
            return await newConnection.ExecuteScalarAsync<long>(sql, tenant);
        }

        public async Task UpdateAsync(Tenant tenant)
        {
            const string sql = "UPDATE Tenants SET Name = @Name, Slug = @Slug, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            tenant.ModifiedAt = DateTime.UtcNow;
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, tenant);
        }

        public async Task UpdateStatusAsync(long tenantId, bool isActive, string? modifiedBy = null)
        {
            const string sql = "UPDATE Tenants SET IsActive = @IsActive, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = tenantId, IsActive = isActive, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

        public async Task SoftDeleteAsync(long tenantId, string? modifiedBy = null)
        {
            const string sql = "UPDATE Tenants SET IsDeleted = 1, IsActive = 0, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = tenantId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }
    }
}
