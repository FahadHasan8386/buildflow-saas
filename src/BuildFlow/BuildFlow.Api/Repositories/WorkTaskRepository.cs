using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using Dapper;

namespace BuildFlow.Api.Repositories
{
    public class WorkTaskRepository : IWorkTaskRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public WorkTaskRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<WorkTask?> GetByIdAsync(long id)
        {
            const string sql = "SELECT * FROM WorkTasks WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<WorkTask>(sql, new { Id = id });
        }

        public async Task<IEnumerable<WorkTaskResponse>> GetByProjectAsync(long tenantId, long projectId)
        {
            const string sql = @"
            SELECT 
                wt.Id, wt.TenantId, wt.ProjectId, p.Code AS ProjectCode, wt.Title, wt.Description,
                wt.Status, wt.Priority, wt.AssigneeMemberId,
                CASE WHEN u.Id IS NOT NULL THEN (u.FirstName + ' ' + u.LastName) ELSE NULL END AS AssigneeName,
                wt.DueDate, wt.CreatedAt
            FROM WorkTasks wt
            INNER JOIN Projects p ON wt.ProjectId = p.Id
            LEFT JOIN Members m ON wt.AssigneeMemberId = m.Id
            LEFT JOIN Users u ON m.UserId = u.Id
            WHERE wt.TenantId = @TenantId AND wt.ProjectId = @ProjectId AND wt.IsDeleted = 0
            ORDER BY wt.CreatedAt DESC;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<WorkTaskResponse>(sql, new { TenantId = tenantId, ProjectId = projectId });
        }

        public async Task<long> CreateAsync(WorkTask task)
        {
            const string sql = @"
            INSERT INTO WorkTasks (TenantId, ProjectId, Title, Description, Status, Priority, AssigneeMemberId, DueDate, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@TenantId, @ProjectId, @Title, @Description, @Status, @Priority, @AssigneeMemberId, @DueDate, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, task);
        }

        public async Task UpdateAsync(WorkTask task)
        {
            const string sql = @"
            UPDATE WorkTasks 
            SET Title = @Title, Description = @Description, Status = @Status, Priority = @Priority,
                AssigneeMemberId = @AssigneeMemberId, DueDate = @DueDate, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy
            WHERE Id = @Id AND IsDeleted = 0;
            ";
            task.ModifiedAt = DateTime.UtcNow;
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, task);
        }

        public async Task UpdateStatusAsync(long taskId, string status, string? modifiedBy = null)
        {
            const string sql = "UPDATE WorkTasks SET Status = @Status, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = taskId, Status = status, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

        public async Task SoftDeleteAsync(long taskId, string? modifiedBy = null)
        {
            const string sql = "UPDATE WorkTasks SET IsDeleted = 1, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = taskId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }
    }
}
