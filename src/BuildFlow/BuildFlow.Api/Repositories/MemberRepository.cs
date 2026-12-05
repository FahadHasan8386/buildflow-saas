using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using Dapper;
using System.Data;

namespace BuildFlow.Api.Repositories
{
    public class MemberRepository : IMemberRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public MemberRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<Member?> GetByIdAsync(long id)
        {
            const string sql = "SELECT * FROM Members WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Member>(sql, new { Id = id });
        }

        public async Task<Member?> GetByUserAndTenantAsync(long userId, long tenantId)
        {
            const string sql = "SELECT * FROM Members WHERE UserId = @UserId AND TenantId = @TenantId AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Member>(sql, new { UserId = userId, TenantId = tenantId });
        }

        public async Task<MemberResponse?> GetMemberDetailsAsync(long memberId, long tenantId)
        {
            const string sql = @"
            SELECT m.Id AS MemberId, u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.ProfileImageUrl,
                   r.Id AS RoleId, r.Name AS RoleName, m.IsActive, m.CreatedAt AS JoinedAt
            FROM Members m
            INNER JOIN Users u ON m.UserId = u.Id
            INNER JOIN Roles r ON m.RoleId = r.Id
            WHERE m.Id = @MemberId AND m.TenantId = @TenantId AND m.IsDeleted = 0 AND u.IsDeleted = 0;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<MemberResponse>(sql, new { MemberId = memberId, TenantId = tenantId });
        }

        public async Task<(IEnumerable<MemberResponse> Items, int TotalCount)> GetPagedByTenantAsync(
            long tenantId, int pageNumber, int pageSize, string? searchTerm = null)
        {
            var offset = (pageNumber - 1) * pageSize;
            var hasSearch = !string.IsNullOrWhiteSpace(searchTerm);
            var searchPattern = hasSearch ? $"%{searchTerm!.Trim()}%" : null;

            const string sql = @"
            SELECT COUNT(1) FROM Members m
            INNER JOIN Users u ON m.UserId = u.Id
            WHERE m.TenantId = @TenantId AND m.IsDeleted = 0 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search OR u.LastName LIKE @Search OR u.Email LIKE @Search);

            SELECT m.Id AS MemberId, u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.ProfileImageUrl,
                   r.Id AS RoleId, r.Name AS RoleName, m.IsActive, m.CreatedAt AS JoinedAt
            FROM Members m
            INNER JOIN Users u ON m.UserId = u.Id
            INNER JOIN Roles r ON m.RoleId = r.Id
            WHERE m.TenantId = @TenantId AND m.IsDeleted = 0 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search OR u.LastName LIKE @Search OR u.Email LIKE @Search)
            ORDER BY m.CreatedAt ASC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            ";

            using var connection = _connectionFactory.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(sql, new { TenantId = tenantId, Search = searchPattern, Offset = offset, PageSize = pageSize });

            var totalCount = await multi.ReadSingleAsync<int>();
            var items = await multi.ReadAsync<MemberResponse>();
            return (items, totalCount);
        }

        public async Task<bool> IsMemberAsync(long userId, long tenantId)
        {
            const string sql = "SELECT COUNT(1) FROM Members WHERE UserId = @UserId AND TenantId = @TenantId AND IsActive = 1 AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            var count = await connection.ExecuteScalarAsync<int>(sql, new { UserId = userId, TenantId = tenantId });
            return count > 0;
        }

        public async Task<bool> IsRoleInUseAsync(long roleId)
        {
            const string sql = "SELECT COUNT(1) FROM Members WHERE RoleId = @RoleId AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            var count = await connection.ExecuteScalarAsync<int>(sql, new { RoleId = roleId });
            return count > 0;
        }

        public async Task<int> CountActiveOwnersAsync(long tenantId)
        {
            const string sql = @"
            SELECT COUNT(1) FROM Members m
            INNER JOIN Roles r ON m.RoleId = r.Id
            WHERE m.TenantId = @TenantId AND r.Name = 'Owner' AND r.TenantId IS NULL AND m.IsActive = 1 AND m.IsDeleted = 0;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>(sql, new { TenantId = tenantId });
        }

        public async Task<long> CreateAsync(Member member, IDbConnection? connection = null, IDbTransaction? transaction = null)
        {
            const string sql = @"
            INSERT INTO Members (UserId, TenantId, RoleId, IsActive, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@UserId, @TenantId, @RoleId, @IsActive, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            if (connection is not null)
                return await connection.ExecuteScalarAsync<long>(sql, member, transaction);

            using var newConnection = _connectionFactory.CreateConnection();
            return await newConnection.ExecuteScalarAsync<long>(sql, member);
        }

        public async Task UpdateRoleAsync(long memberId, long roleId, string? modifiedBy = null)
        {
            const string sql = "UPDATE Members SET RoleId = @RoleId, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = memberId, RoleId = roleId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

        public async Task UpdateStatusAsync(long memberId, bool isActive, string? modifiedBy = null)
        {
            const string sql = "UPDATE Members SET IsActive = @IsActive, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = memberId, IsActive = isActive, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

        public async Task SoftDeleteAsync(long memberId, string? modifiedBy = null)
        {
            const string sql = "UPDATE Members SET IsDeleted = 1, IsActive = 0, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = memberId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }
    }
}
