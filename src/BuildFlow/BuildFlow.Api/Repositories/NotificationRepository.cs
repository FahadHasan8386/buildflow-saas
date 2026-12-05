
using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using Dapper;

namespace BuildFlow.Api.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public NotificationRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<NotificationResponse>> GetByUserIdAsync(long userId, int limit = 30)
        {
            const string sql = @"
            SELECT TOP (@Limit)
                n.Id, n.TenantId, t.Name AS TenantName, n.Title, n.Message,
                n.Type, n.ActionUrl, n.IsRead, n.CreatedAt
            FROM Notifications n
            LEFT JOIN Tenants t ON n.TenantId = t.Id
            WHERE n.UserId = @UserId AND n.IsDeleted = 0
            ORDER BY n.CreatedAt DESC;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<NotificationResponse>(sql, new { UserId = userId, Limit = limit });
        }

        public async Task<int> GetUnreadCountAsync(long userId)
        {
            const string sql = "SELECT COUNT(1) FROM Notifications WHERE UserId = @UserId AND IsRead = 0 AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>(sql, new { UserId = userId });
        }

        public async Task<long> CreateAsync(Notification notification)
        {
            const string sql = @"
            INSERT INTO Notifications (UserId, TenantId, Title, Message, Type, ActionUrl, IsRead, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@UserId, @TenantId, @Title, @Message, @Type, @ActionUrl, @IsRead, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, notification);
        }

        public async Task MarkAsReadAsync(long notificationId, long userId)
        {
            const string sql = "UPDATE Notifications SET IsRead = 1, ReadAt = @Now, ModifiedAt = @Now WHERE Id = @Id AND UserId = @UserId AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = notificationId, UserId = userId, Now = DateTime.UtcNow });
        }

        public async Task MarkAllAsReadAsync(long userId)
        {
            const string sql = "UPDATE Notifications SET IsRead = 1, ReadAt = @Now, ModifiedAt = @Now WHERE UserId = @UserId AND IsRead = 0 AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { UserId = userId, Now = DateTime.UtcNow });
        }

        public async Task SoftDeleteAsync(long notificationId, long userId)
        {
            const string sql = "UPDATE Notifications SET IsDeleted = 1, ModifiedAt = @Now WHERE Id = @Id AND UserId = @UserId;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = notificationId, UserId = userId, Now = DateTime.UtcNow });
        }
    }
}
