using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using Dapper;
using System.Data;

namespace BuildFlow.Api.Repositories
{
    public class TenantInvitationRepository : ITenantInvitationRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        public TenantInvitationRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }
        // Implement methods for tenant invitation management here

        public async Task<TenantInvitation?> GetByIdAsync(long id)
        {
            const string sql = "SELECT * FROM TenantInvitations WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<TenantInvitation>(sql, new { Id = id });
        }

        public async Task<TenantInvitation?> GetByTokenAsync(string token)
        {
            const string sql = "SELECT * FROM TenantInvitations WHERE Token = @Token AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<TenantInvitation>(sql, new { Token = token });
        }

        public async Task<bool> HasPendingInvitationAsync(long tenantId, string email)
        {
            const string sql = "SELECT COUNT(1) FROM TenantInvitations WHERE TenantId = @TenantId AND Email = @Email AND Status = 'Pending' AND ExpiresAt > GETUTCDATE() AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            var count = await connection.ExecuteScalarAsync<int>(sql, new { TenantId = tenantId, Email = email });
            return count > 0;
        }

        public async Task<IEnumerable<InvitationResponse>> GetPendingByTenantAsync(long tenantId)
        {
            const string sql = @"
            SELECT i.Id, i.TenantId, t.Name AS TenantName, i.Email, i.RoleId, r.Name AS RoleName,
                   (u.FirstName + ' ' + u.LastName) AS InvitedByName, i.Token, i.Status, i.ExpiresAt, i.CreatedAt
            FROM TenantInvitations i
            INNER JOIN Tenants t ON i.TenantId = t.Id
            INNER JOIN Roles r ON i.RoleId = r.Id
            INNER JOIN Users u ON i.InvitedByUserId = u.Id
            WHERE i.TenantId = @TenantId AND i.Status = 'Pending' AND i.IsDeleted = 0
            ORDER BY i.CreatedAt DESC;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<InvitationResponse>(sql, new { TenantId = tenantId });
        }

        public async Task<IEnumerable<InvitationResponse>> GetPendingByEmailAsync(string email)
        {
            const string sql = @"
            SELECT i.Id, i.TenantId, t.Name AS TenantName, i.Email, i.RoleId, r.Name AS RoleName,
                   (u.FirstName + ' ' + u.LastName) AS InvitedByName, i.Token, i.Status, i.ExpiresAt, i.CreatedAt
            FROM TenantInvitations i
            INNER JOIN Tenants t ON i.TenantId = t.Id
            INNER JOIN Roles r ON i.RoleId = r.Id
            INNER JOIN Users u ON i.InvitedByUserId = u.Id
            WHERE i.Email = @Email AND i.Status = 'Pending' AND i.ExpiresAt > GETUTCDATE() AND i.IsDeleted = 0 AND t.IsDeleted = 0
            ORDER BY i.CreatedAt DESC;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<InvitationResponse>(sql, new { Email = email });
        }

        public async Task<long> CreateAsync(TenantInvitation invitation)
        {
            const string sql = @"
            INSERT INTO TenantInvitations (TenantId, Email, RoleId, Token, InvitedByUserId, Status, ExpiresAt, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@TenantId, @Email, @RoleId, @Token, @InvitedByUserId, @Status, @ExpiresAt, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, invitation);
        }

        public async Task UpdateStatusAsync(long id, string status, IDbConnection? connection = null, IDbTransaction? transaction = null)
        {
            const string sql = "UPDATE TenantInvitations SET Status = @Status, ModifiedAt = @ModifiedAt WHERE Id = @Id;";
            var parameters = new { Id = id, Status = status, ModifiedAt = DateTime.UtcNow };

            if (connection is not null)
            {
                await connection.ExecuteAsync(sql, parameters, transaction);
                return;
            }

            using var newConnection = _connectionFactory.CreateConnection();
            await newConnection.ExecuteAsync(sql, parameters);
        }
    }
}
