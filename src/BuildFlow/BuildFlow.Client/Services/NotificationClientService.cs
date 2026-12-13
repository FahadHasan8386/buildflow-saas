using BuildFlow.Shared.Response;
using System.Net.Http.Json;

namespace BuildFlow.Client.Services
{
    public interface INotificationClientService
    {
        Task<ApiResponse<IEnumerable<NotificationResponse>>> GetMyNotificationsAsync(int limit = 30);
        Task<ApiResponse<int>> GetUnreadCountAsync();
        Task<ApiResponse<string>> MarkAsReadAsync(long notificationId);
        Task<ApiResponse<string>> MarkAllAsReadAsync();
        Task<ApiResponse<string>> DeleteAsync(long notificationId);
    }

    public class NotificationClientService : INotificationClientService
    {
        private readonly HttpClient _http;

        public NotificationClientService(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("AuthorizedApi");
        }

        public async Task<ApiResponse<IEnumerable<NotificationResponse>>> GetMyNotificationsAsync(int limit = 30) =>
            await _http.GetFromJsonAsync<ApiResponse<IEnumerable<NotificationResponse>>>($"api/notifications?limit={limit}")
            ?? ApiResponse<IEnumerable<NotificationResponse>>.FailureResponse("Failed to load notifications.");

        public async Task<ApiResponse<int>> GetUnreadCountAsync() =>
            await _http.GetFromJsonAsync<ApiResponse<int>>("api/notifications/unread-count")
            ?? ApiResponse<int>.FailureResponse("Failed to get unread count.");

        public async Task<ApiResponse<string>> MarkAsReadAsync(long notificationId)
        {
            var res = await _http.PatchAsync($"api/notifications/{notificationId}/read", null);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<string>> MarkAllAsReadAsync()
        {
            var res = await _http.PatchAsync("api/notifications/read-all", null);
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }

        public async Task<ApiResponse<string>> DeleteAsync(long notificationId)
        {
            var res = await _http.DeleteAsync($"api/notifications/{notificationId}");
            return await res.Content.ReadFromJsonAsync<ApiResponse<string>>() ?? ApiResponse<string>.FailureResponse("Failed.");
        }
    }
}
