using BuildFlow.Api.Domain.Entities;
using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using Dapper;

namespace BuildFlow.Api.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public UserRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // Get user by ID
        public async Task<User?> GetByIdAsync(long id)
        {
            const string sql = @"
                SELECT *
                FROM Users
                WHERE Id = @Id
                AND IsDeleted = 0;
            ";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<User>(
                sql,
                new { Id = id }
            );
        }

        // Get user by Email
        public async Task<User?> GetByEmailAsync(string email)
        {
            const string sql = @"
                SELECT *
                FROM Users
                WHERE Email = @Email
                AND IsDeleted = 0;
            ";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<User>(
                sql,
                new { Email = email.Trim() }
            );
        }

        // Check email exists
        public async Task<bool> ExistsByEmailAsync(string email)
        {
            const string sql = @"
                SELECT CASE
                    WHEN EXISTS
                    (
                        SELECT 1
                        FROM Users
                        WHERE Email = @Email
                        AND IsDeleted = 0
                    )
                    THEN CAST(1 AS BIT)
                    ELSE CAST(0 AS BIT)
                END;
            ";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.ExecuteScalarAsync<bool>(
                sql,
                new { Email = email.Trim() }
            );
        }

        public async Task<(IEnumerable<User> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? searchTerm = null)
        {
            var offset = (pageNumber - 1) * pageSize;
            var hasSearch = !string.IsNullOrWhiteSpace(searchTerm);
            var searchPattern = hasSearch ? $"%{searchTerm!.Trim()}%" : null;

            const string sql = @"
            SELECT COUNT(1) FROM Users 
            WHERE IsDeleted = 0 AND (@Search IS NULL OR FirstName LIKE @Search OR LastName LIKE @Search OR Email LIKE @Search);

            SELECT * FROM Users 
            WHERE IsDeleted = 0 AND (@Search IS NULL OR FirstName LIKE @Search OR LastName LIKE @Search OR Email LIKE @Search)
            ORDER BY Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            ";

            using var connection = _connectionFactory.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(sql, new { Search = searchPattern, Offset = offset, PageSize = pageSize });

            var totalCount = await multi.ReadSingleAsync<int>();
            var items = await multi.ReadAsync<User>();
            return (items, totalCount);
        }

        // Create user
        public async Task<long> CreateAsync(User user)
        {
            const string sql = @"
            INSERT INTO Users (FirstName, LastName, Email, PasswordHash, ProfileImageUrl, IsActive, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@FirstName, @LastName, @Email, @PasswordHash, @ProfileImageUrl, @IsActive, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, user);
        }

        // Update user information
        public async Task UpdateAsync(User user)
        {
            const string sql = @"
            UPDATE Users 
            SET FirstName = @FirstName, LastName = @LastName, ProfileImageUrl = @ProfileImageUrl, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy
            WHERE Id = @Id AND IsDeleted = 0;
            ";
            user.ModifiedAt = DateTime.UtcNow;
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, user);
        }

        public async Task UpdatePasswordAsync(long userId, string newPasswordHash)
        {
            const string sql = "UPDATE Users SET PasswordHash = @PasswordHash, ModifiedAt = @ModifiedAt WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = userId, PasswordHash = newPasswordHash, ModifiedAt = DateTime.UtcNow });
        }

        public async Task UpdateStatusAsync(long userId, bool isActive, string? modifiedBy = null)
        {
            const string sql = "UPDATE Users SET IsActive = @IsActive, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = userId, IsActive = isActive, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

        public async Task SoftDeleteAsync(long userId, string? modifiedBy = null)
        {
            const string sql = "UPDATE Users SET IsDeleted = 1, IsActive = 0, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = userId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

    }

}