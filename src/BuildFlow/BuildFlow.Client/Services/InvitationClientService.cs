using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net.Http.Json;

namespace BuildFlow.Client.Services
{
    public interface IInvitationClientService
    {
        Task<ApiResponse<string>> SendInvitationAsync(long tenantId, CreateInvitationDto request);
        Task<ApiResponse<IEnumerable<InvitationResponse>>> GetTenantInvitationsAsync(long tenantId);
        Task<ApiResponse<IEnumerable<InvitationResponse>>> GetMyPendingInvitationsAsync();
        Task<ApiResponse<string>> AcceptInvitationAsync(string token);
        Task<ApiResponse<string>> DeclineInvitationAsync(string token);
        Task<ApiResponse<string>> RevokeInvitationAsync(long tenantId, long invitationId);
    }

    public class InvitationClientService : IInvitationClientService
    {
        private readonly HttpClient _http;

        public InvitationClientService(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("AuthorizedApi");
        }

        public async Task<ApiResponse<string>> SendInvitationAsync(long tenantId, CreateInvitationDto request)
        {
            var res = await _http.PostAsJsonAsync($"api/tenants/{tenantId}/invitations", request);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<IEnumerable<InvitationResponse>>> GetTenantInvitationsAsync(long tenantId) =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<InvitationResponse>>>($"api/tenants/{tenantId}/invitations")
            ?? ApiResponse<IEnumerable<InvitationResponse>>.FailureResponse("Failed.");

        public async Task<ApiResponse<IEnumerable<InvitationResponse>>> GetMyPendingInvitationsAsync() =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<InvitationResponse>>>("api/invitations/pending")
            ?? ApiResponse<IEnumerable<InvitationResponse>>.FailureResponse("Failed.");

        public async Task<ApiResponse<string>> AcceptInvitationAsync(string token)
        {
            var res = await _http.PostAsync($"api/invitations/{token}/accept", null);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<string>> DeclineInvitationAsync(string token)
        {
            var res = await _http.PostAsync($"api/invitations/{token}/decline", null);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<string>> RevokeInvitationAsync(long tenantId, long invitationId)
        {
            var res = await _http.DeleteAsync($"api/tenants/{tenantId}/invitations/{invitationId}");
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }
    }

}
