using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.SignalR;
using System;
using System.Threading.Tasks;
using MC.Basic.Infrastructure.Notifications;


namespace MC.Basic.Infrastructure.Notifications
{
    public class NotificationHub : Hub
    {
        private readonly NotificationService _notificationService;

        public NotificationHub(NotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task JoinOrgGroup(string orgId)
        {
            if (string.IsNullOrWhiteSpace(orgId))
            {
                Console.WriteLine("[Hub] JoinOrgGroup called with empty orgId");
                return;
            }

            var groupName = HubGroups.Org(long.Parse(orgId));
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
            Console.WriteLine($"[Hub] Connection {Context.ConnectionId} joined {groupName}");
        }

        public async Task SendNotificationToOrg(string orgId, string message, bool isSuccess = true, string? platform = null)
        {
            if (string.IsNullOrWhiteSpace(orgId)) return;

            var orgIdLong = long.Parse(orgId);

            // Save in DB via NotificationService
            var notification = await _notificationService.SaveNotificationForOrgAsync(message, isSuccess, orgIdLong, platform);

            if (notification == null)
            {
                Console.WriteLine($"[Hub] Duplicate notification skipped for org {orgIdLong}");
                return;
            }

            // Broadcast to group
            var groupName = HubGroups.Org(orgIdLong);
            await Clients.Group(groupName).SendAsync("ReceiveNotification", new
            {
                id = notification.Id,
                orgId = notification.OrgId,
                message = notification.Message,
                isSuccess = notification.IsSuccess,
                createdAt = notification.CreatedAt,
                isRead = notification.IsRead,
                type = notification.Type,
                platform = notification.Platform
            });
        }

        public async Task SendNotificationToAll(string message, bool isSuccess = true, string? platform = null)
        {
            // Save for all orgs in DB
            await _notificationService.SaveNotificationForAllOrgsAsync(message, isSuccess, platform);

            // Broadcast once globally
            await Clients.All.SendAsync("ReceiveNotification", new
            {
                Message = message,
                IsSuccess = isSuccess,
                CreatedAt = DateTime.UtcNow,
                Platform = platform
            });
        }

        public async Task NotifyNotificationRead(long orgId, int notificationId)
        {
            await _notificationService.MarkAsReadAsync(notificationId, orgId);

            // Broadcast to group (already inside service, but keeping explicit here)
            await Clients.Group(HubGroups.Org(orgId)).SendAsync("NotificationMarkedAsRead", new
            {
                NotificationId = notificationId,
                OrgId = orgId
            });
        }



        public async Task NotifyAllRead(long orgId)
        {
            await _notificationService.MarkAllReadByOrgIdAsync(orgId);

            await Clients.Group(HubGroups.Org(orgId)).SendAsync("AllNotificationsMarkedAsRead", new
            {
                OrgId = orgId
            });
        }
    }

    public static class HubGroups
    {
        public static string Org(long orgId) => $"Org_{orgId}";
    }
}
