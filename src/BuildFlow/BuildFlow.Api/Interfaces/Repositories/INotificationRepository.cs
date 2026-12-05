using BuildFlow.Domain.Entities;

namespace BuildFlow.Api.Interfaces.Repositories
{
    public interface INotificationRepository
    {
        Task<IEnumerable<NotificationResponse>> GetByUserIdAsync(long userId, int limit = 30);
        Task<int> GetUnreadCountAsync(long userId);
        Task<long> CreateAsync(Notification notification);
        Task MarkAsReadAsync(long notificationId, long userId);
        Task MarkAllAsReadAsync(long userId);
        Task SoftDeleteAsync(long notificationId, long userId);
    }
}
