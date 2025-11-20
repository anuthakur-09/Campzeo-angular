using MC.Basic.Application.Models.Hubs;
using MC.Basic.Domains.Entities;
using MC.Basic.Persistance;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace MC.Basic.Infrastructure.Notifications
{
    public class NotificationService
    {
        private readonly BasicDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationService(BasicDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        public async Task SaveNotificationAsync(
     string message,
     bool success,
     long? orgId = null,              // 👈 optional now
     long? referenceId = null,
     string? category = null,
     int? campaignId = null,
     string? platform = null
 )
        {
            var notification = new Notification
            {
                Message = message,
                IsSuccess = success,
                CreatedAt = DateTime.UtcNow,
                Type = success ? "Success" : "Error",
                CampaignId = campaignId,
                Platform = platform,
                IsRead = false,
                IsDelete = false,
                OrgId = orgId,                // 👈 save if provided
                ReferenceId = referenceId,
                Category = category
            };

            await _context.Notifications.AddAsync(notification);
            await _context.SaveChangesAsync();
        }



        public async Task SoftDeleteAsync(int notificationId)
        {
            var notification = await _context.Notifications.FindAsync(notificationId);
            if (notification == null || notification.IsDelete) return;

            notification.IsDelete = true;
            await _context.SaveChangesAsync();
        }

        public async Task SaveNotificationForAllOrgsAsync(string message, bool success, string? platform)
        {
            var orgIds = await _context.Organizations.Select(o => o.Id).ToListAsync();

            var now = DateTime.UtcNow;
            var notifications = orgIds.Select(orgId => new Notification
            {
                Message = message,
                IsSuccess = success,
                CreatedAt = now,
                Type = success ? "Success" : "Error",
                OrgId = orgId,
                Platform = platform,
                IsRead = false,
                IsDelete = false
            });

            await _context.Notifications.AddRangeAsync(notifications);
            await _context.SaveChangesAsync();

            // Optional: broadcast the event once to everyone
            await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
            {
                message,
                isSuccess = success,
                createdAt = now,
                platform
            });
        }

        public async Task<Notification> SaveNotificationForOrgAsync(
     string message, bool success, long orgId, string? platform)
        {
            // check if duplicate in last X seconds
            var exists = await _context.Notifications
                .AnyAsync(n => n.OrgId == orgId && n.Message == message && !n.IsDelete
                               && n.CreatedAt > DateTime.UtcNow.AddSeconds(-5));

            if (exists) return null; // ⚠️ optional: return null if duplicate

            var notification = new Notification
            {
                Message = message,
                IsSuccess = success,
                CreatedAt = DateTime.UtcNow,
                Type = success ? "Success" : "Error",
                OrgId = orgId,
                Platform = platform,
                IsRead = false,
                IsDelete = false
            };

            await _context.Notifications.AddAsync(notification);
            await _context.SaveChangesAsync();

            return notification; // ✅ return DB entity with Id
        }


        public async Task MarkAsReadAsync(int notificationId, long orgId)
        {
            var notification = await _context.Notifications.FindAsync(notificationId);
            if (notification == null) return;

            if (notification.OrgId == orgId)
            {
                if (!notification.IsRead)
                {
                    notification.IsRead = true;
                    await _context.SaveChangesAsync();
                }

                await _hubContext.Clients.Group(HubGroups.Org(orgId)).SendAsync("NotificationMarkedAsRead", new
                {
                    notificationId = notification.Id,
                    orgId
                });
            }
        }

        public async Task MarkAllReadByOrgIdAsync(long orgId)
        {
            var toUpdate = await _context.Notifications
                .Where(n => n.OrgId == orgId && !n.IsRead)
                .ToListAsync();

            if (toUpdate.Count == 0) return;

            foreach (var n in toUpdate) n.IsRead = true;
            await _context.SaveChangesAsync();

            await _hubContext.Clients.Group(HubGroups.Org(orgId))
                .SendAsync("AllNotificationsMarkedAsRead", new { orgId });
        }

        public async Task<List<PlanExpiryNotificationDto>> GetPlanExpiryNotificationsAsync(long orgId)
        {
            try
            {
                // Get active subscription for this org
                var subscription = await _context.Subscriptions
                    .Include(s => s.Plan)
                    .Where(s => s.OrganisationId == orgId)
                    .OrderByDescending(s => s.EndDate)
                    .FirstOrDefaultAsync();

                if (subscription == null)
                {
                    return new List<PlanExpiryNotificationDto>(); // no plan → no notifications
                }

                var today = DateTime.UtcNow.Date;
                var endDate = subscription.EndDate?.Date ?? today;
                var daysLeft = (endDate - today).Days;

                var planName = subscription.IsTrial ? "Free Trial" : subscription.Plan?.Name ?? "Unknown Plan";

                var planNotification = new PlanExpiryNotificationDto
                {
                    Id = 0, // not from DB
                    PlanName = planName,
                    Message = daysLeft <= 0
                        ? $"Your {planName} has expired!"
                        : $"Your {planName} will expire in {daysLeft} day{(daysLeft > 1 ? "s" : "")}.",
                    Timestamp = DateTime.UtcNow,
                    DaysLeft = daysLeft
                };

                // Include saved DB notifications (category PlanExpiry)
                var dbNotifications = await _context.Notifications
                    .Where(n => n.OrgId == orgId && n.Category == "PlanExpiry" && !n.IsDelete)
                    .OrderByDescending(n => n.CreatedAt)
                    .Select(n => new PlanExpiryNotificationDto
                    {
                        Id = n.Id,
                        Message = n.Message,
                        Timestamp = n.CreatedAt,
                        PlanName = planName, // safe fallback
                        DaysLeft = daysLeft
                    })
                    .ToListAsync();

                // Merge
                var result = new List<PlanExpiryNotificationDto>();
                result.Add(planNotification);
                result.AddRange(dbNotifications);

                return result;
            }
            catch (Exception ex)
            {
                // Log error if you have a logging mechanism
                Console.WriteLine($"Error in GetPlanExpiryNotificationsAsync: {ex.Message}");
                return new List<PlanExpiryNotificationDto>();
            }
        }
    }


        public class PlanExpiryNotificationDto
    {
        public int Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string? PlanName { get; set; }
        public int DaysLeft { get; set; }
        public bool IsExpired => DaysLeft <= 0; // convenience flag
    }

}
