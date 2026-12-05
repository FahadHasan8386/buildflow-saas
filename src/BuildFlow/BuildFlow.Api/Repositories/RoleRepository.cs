using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using Dapper;
using Microsoft.AspNetCore.Connections;

namespace BuildFlow.Api.Repositories
{
    public class RoleRepository : IRoleRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public RoleRepository(IDbConnectionFactory dbConnectionFactory)
        {
            _connectionFactory = dbConnectionFactory;
        }

        public async Task<Role?> GetByIdAsync(long id)
        {
            const string sql = "SELECT * FROM Roles WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Role>(sql, new { Id = id });
        }

        public async Task<Role?> GetByNameAsync(string name, long? tenantId = null)
        {
            const string sql = "SELECT * FROM Roles WHERE Name = @Name AND IsDeleted = 0 AND ((@TenantId IS NULL AND TenantId IS NULL) OR TenantId = @TenantId);";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Role>(sql, new { Name = name, TenantId = tenantId });
        }

        public async Task<IEnumerable<Role>> GetAvailableRolesForTenantAsync(long tenantId)
        {
            const string sql = "SELECT * FROM Roles WHERE IsDeleted = 0 AND (TenantId IS NULL OR TenantId = @TenantId) ORDER BY TenantId ASC, Id ASC;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<Role>(sql, new { TenantId = tenantId });
        }

        public async Task<bool> ExistsByNameAsync(string name, long? tenantId, long? excludeRoleId = null)
        {
            const string sql = "SELECT COUNT(1) FROM Roles WHERE Name = @Name AND IsDeleted = 0 AND (TenantId IS NULL OR TenantId = @TenantId) AND (@ExcludeRoleId IS NULL OR Id <> @ExcludeRoleId);";
            using var connection = _connectionFactory.CreateConnection();
            var count = await connection.ExecuteScalarAsync<int>(sql, new { Name = name, TenantId = tenantId, ExcludeRoleId = excludeRoleId });
            return count > 0;
        }

        public async Task<long> CreateAsync(Role role)
        {
            const string sql = @"
            INSERT INTO Roles (TenantId, Name, Description, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@TenantId, @Name, @Description, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, role);
        }

        public async Task UpdateAsync(Role role)
        {
            const string sql = "UPDATE Roles SET Name = @Name, Description = @Description, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0 AND TenantId IS NOT NULL;";
            role.ModifiedAt = DateTime.UtcNow;
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, role);
        }

        public async Task SoftDeleteAsync(long roleId, string? modifiedBy = null)
        {
            const string sql = "UPDATE Roles SET IsDeleted = 1, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND TenantId IS NOT NULL;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = roleId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }
    }
}
