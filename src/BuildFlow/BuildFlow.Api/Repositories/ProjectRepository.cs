using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using Dapper;

namespace BuildFlow.Api.Repositories
{
    public class ProjectRepository : IProjectRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        public ProjectRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<Project?> GetByIdAsync(long id)
        {
            const string sql = "SELECT * FROM Projects WHERE Id = @Id AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Project>(sql, new { Id = id });
        }

        public async Task<bool> ExistsByCodeAsync(long tenantId, string code)
        {
            const string sql = "SELECT COUNT(1) FROM Projects WHERE TenantId = @TenantId AND Code = @Code AND IsDeleted = 0;";
            using var connection = _connectionFactory.CreateConnection();
            var count = await connection.ExecuteScalarAsync<int>(sql, new { TenantId = tenantId, Code = code });
            return count > 0;
        }

        public async Task<IEnumerable<ProjectResponse>> GetByTenantAsync(long tenantId)
        {
            const string sql = @"
            SELECT 
                p.Id, p.TenantId, p.Name, p.Code, p.Description, p.Status, p.CreatedAt,
                (SELECT COUNT(1) FROM WorkTasks wt WHERE wt.ProjectId = p.Id AND wt.IsDeleted = 0) AS TaskCount,
                (SELECT COUNT(1) FROM WorkTasks wt WHERE wt.ProjectId = p.Id AND wt.Status = 'Done' AND wt.IsDeleted = 0) AS CompletedTaskCount
            FROM Projects p
            WHERE p.TenantId = @TenantId AND p.IsDeleted = 0
            ORDER BY p.CreatedAt DESC;
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<ProjectResponse>(sql, new { TenantId = tenantId });
        }

        public async Task<long> CreateAsync(Project project)
        {
            const string sql = @"
            INSERT INTO Projects (TenantId, Name, Code, Description, Status, CreatedAt, CreatedBy, IsDeleted)
            VALUES (@TenantId, @Name, @Code, @Description, @Status, @CreatedAt, @CreatedBy, @IsDeleted);
            SELECT CAST(SCOPE_IDENTITY() as bigint);
            ";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, project);
        }

        public async Task UpdateAsync(Project project)
        {
            const string sql = "UPDATE Projects SET Name = @Name, Description = @Description, Status = @Status, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id AND IsDeleted = 0;";
            project.ModifiedAt = DateTime.UtcNow;
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, project);
        }

        public async Task SoftDeleteAsync(long projectId, string? modifiedBy = null)
        {
            const string sql = "UPDATE Projects SET IsDeleted = 1, ModifiedAt = @ModifiedAt, ModifiedBy = @ModifiedBy WHERE Id = @Id;";
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new { Id = projectId, ModifiedAt = DateTime.UtcNow, ModifiedBy = modifiedBy });
        }

    }
}
