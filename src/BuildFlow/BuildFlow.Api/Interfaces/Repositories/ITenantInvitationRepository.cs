using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;
using System.Data;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface ITenantInvitationRepository
    {
        Task<TenantInvitation?> GetByIdAsync(long id);
        Task<TenantInvitation?> GetByTokenAsync(string token);
        Task<bool> HasPendingInvitationAsync(long tenantId, string email);
        Task<IEnumerable<InvitationResponse>> GetPendingByTenantAsync(long tenantId);
        Task<IEnumerable<InvitationResponse>> GetPendingByEmailAsync(string email);
        Task<long> CreateAsync(TenantInvitation invitation);
        Task UpdateStatusAsync(long id, string status, IDbConnection? connection = null, IDbTransaction? transaction = null);
    }
}
