using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Interfaces.Services
{
    public interface INotificationService
    {
        Task<ApiResponse<IEnumerable<NotificationResponse>>> GetMyNotificationsAsync(long userId, int limit = 30);
        Task<ApiResponse<int>> GetUnreadCountAsync(long userId);
        Task NotifyUserAsync(long userId, long? tenantId, string title, string message, string type = "Info", string? actionUrl = null);
        Task<ApiResponse<string>> MarkAsReadAsync(long userId, long notificationId);
        Task<ApiResponse<string>> MarkAllAsReadAsync(long userId);
        Task<ApiResponse<string>> DeleteNotificationAsync(long userId, long notificationId);
    }
}
