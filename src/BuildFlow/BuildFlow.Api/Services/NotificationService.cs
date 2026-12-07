using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Domain.Entities;
using BuildFlow.Shared.Response;

namespace BuildFlow.Api.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationService(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        public async Task<ApiResponse<IEnumerable<NotificationResponse>>> GetMyNotificationsAsync(long userId , int limit = 30)
        {
            var notifications = await _notificationRepository.GetByUserIdAsync(userId, limit);
            return ApiResponse<IEnumerable<NotificationResponse>>.SuccessResponse("Notifications retrieved successfully.", notifications);
        }

        public async Task<ApiResponse<int>> GetUnreadCountAsync(long userId)
        {
            var count = await _notificationRepository.GetUnreadCountAsync(userId);
            return ApiResponse<int>.SuccessResponse("Unread count retrieved.", count);
        }

        public async Task NotifyUserAsync(long userId, long? tenantId, string title, string message, string type = "Info", string? actionUrl = null)
        {
            var notification = new Notification
            {
                UserId = userId,
                TenantId = tenantId,
                Title = title,
                Message = message,
                Type = type,
                ActionUrl = actionUrl,
                IsRead = false,
                CreatedBy = "System"
            };

            await _notificationRepository.CreateAsync(notification);
        }

        public async Task<ApiResponse<string>> MarkAsReadAsync(long userId, long notificationId)
        {
            await _notificationRepository.MarkAsReadAsync(notificationId, userId);
            return ApiResponse<string>.SuccessResponse("Notification marked as read.");
        }

        public async Task<ApiResponse<string>> MarkAllAsReadAsync(long userId)
        {
            await _notificationRepository.MarkAllAsReadAsync(userId);
            return ApiResponse<string>.SuccessResponse("All notifications marked as read.");
        }

        public async Task<ApiResponse<string>> DeleteNotificationAsync(long userId, long notificationId)
        {
            await _notificationRepository.SoftDeleteAsync(notificationId, userId);
            return ApiResponse<string>.SuccessResponse("Notification deleted.");
        }
    }
}
