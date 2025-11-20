using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Hubs;
using MC.Basic.Application.Models.Post;
using MC.Basic.Domains;
using MC.Basic.Domains.Entities;
using MC.Basic.Domains.Entities;
using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Persistance;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
namespace MC.Basic.Infrastructure.HangFire
{
    public class SchedulerService : ISchedulerService
    {
        private readonly BasicDbContext _context;
        private readonly IApplicationService _applicationService;
        private readonly ISocialMediaService _socialMediaService;
        private readonly ICampaignRepository _campaignRepository;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly NotificationService _notificationService;
        private readonly IBillingService _billingService;
        private readonly IEmailService _emailService;
        public SchedulerService(BasicDbContext context, IApplicationService applicationService, ISocialMediaService socialMediaService, ICampaignRepository campaignRepository, IHubContext<NotificationHub> hubContext, NotificationService notificationService, IBillingService billingService, IEmailService emailService)
        {
            _context = context;
            _applicationService = applicationService;
            _socialMediaService = socialMediaService;
            _campaignRepository = campaignRepository;
            _notificationService = notificationService;
            _hubContext = hubContext;
            _billingService = billingService;
            _emailService = emailService;
        }

        public async Task CheckDatabase()
        {
            var now = DateTime.UtcNow;

            var pendingItems = await _context.CampaignPosts
                .Where(i => !i.IsPostSent && i.ScheduledPostTime <= now)
                .ToListAsync();

            foreach (var item in pendingItems)
            {
                var statusMessage = "";
                var platform = item.Type.ToString();
                var success = false;

                try
                {
                    var request = new ApiRequest<CampaignPostRequest>
                    {
                        Data = new CampaignPostRequest
                        {
                            CampaignId = Convert.ToInt16(item.CampaignId ?? 0),
                            Type = item.Type,
                            Message = item.Message ?? string.Empty
                        }
                    };

                    if (item.Type is PlatformType.Email or PlatformType.SMS or PlatformType.WhatsApp)
                    {
                        await _applicationService.SendCampPost(request);
                        success = true;
                        statusMessage = $"Successfully posted to {platform}";
                    }
                    else
                    {
                        success = true;
                        statusMessage = $"{platform} post marked as sent ";
                    }

                    item.IsPostSent = true;
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    success = false;
                    statusMessage = $"Failed to post to {platform}: {ex.Message}";
                }

                await _notificationService.SaveNotificationAsync(
                    statusMessage,
                    success,
                    campaignId: (int?)item.CampaignId,
                    platform: platform,
                    category: "CampaignPost"
                );

                await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
                {
                    message = statusMessage,
                    timestamp = DateTime.UtcNow.ToString("HH:mm:ss")
                });
            }
        }

        public async Task CheckPlanExpiries()
        {
            //var today = DateTime.UtcNow.Date;

            //var activeSubs = await _context.Subscriptions
            //    .Include(s => s.Plan)
            //    .Where(s => s.Status == "Active" || s.Status == "Expired")
            //    .ToListAsync();

            //foreach (var sub in activeSubs)
            //{
            //    if (sub.EndDate == null) continue;
            //    var endDate = sub.EndDate.Value.Date;
            //    int graceDays = 7;
            //    var graceStartDate = endDate.AddDays(-graceDays);

            //    // --- Grace period notifications ---
            //    if (today >= graceStartDate && today <= endDate)
            //    {
            //        int daysLeft = (endDate - today).Days;
            //        await _notificationService.SaveNotificationAsync(
            //            $"Your {sub.Plan.Name} plan will expire in {daysLeft} day(s). Please renew your plan.",
            //            success: true,
            //            orgId: sub.OrganisationId,
            //            category: "PlanExpiry"
            //        );
            //    }
            //    // --- Expired subscriptions ---
            //    else if (today > endDate)
            //    {
            //        if (sub.Plan.IsActive && sub.Plan.AutoRenew) // Auto-renew
            //        {
            //            await _billingService.RenewSubscriptionAsync(sub.Id, isAutoRenew: true);

            //            await _notificationService.SaveNotificationAsync(
            //                $"Your {sub.Plan.Name} plan has been automatically renewed.",
            //                success: true,
            //                orgId: sub.OrganisationId,
            //                category: "PlanRenewal"
            //            );
            //        }
            //        else // Manual renewal required
            //        {
            //            sub.Status = "Expired";

            //            await _notificationService.SaveNotificationAsync(
            //                $"Your {sub.Plan.Name} plan has expired! Please recharge to continue using the services.",
            //                success: false,
            //                orgId: sub.OrganisationId,
            //                category: "PlanExpiry"
            //            );
            //        }
            //    }

            //    await _context.SaveChangesAsync();
            //}
        }

        public async Task CheckTrialExpiries()
        {
            //var now = DateTime.UtcNow;

            //var trialSubscriptions = await _context.Subscriptions
            //    .Where(s => s.IsTrial && s.Status != "Expired")
            //    .ToListAsync();

            //foreach (var trial in trialSubscriptions)
            //{
            //    var org = await _context.Organizations.FindAsync(trial.OrganisationId);
            //    if (org == null) continue;

            //    var daysLeft = (trial.TrialEndDate?.Date - now.Date)?.Days ?? 0;

            //    // Trial is ongoing, show upcoming expiry notification
            //    if (daysLeft > 0)
            //    {
            //        await _notificationService.SaveNotificationAsync(
            //            $"Your free trial will expire in {daysLeft} day(s). Upgrade now to continue using our services.",
            //            success: true,
            //            orgId: org.Id,
            //            category: "PlanExpiry"
            //        );
            //    }
            //    // Trial expired
            //    else
            //    {
            //        trial.Status = "Expired";

            //        await _notificationService.SaveNotificationAsync(
            //            $"Your free trial has ended! Upgrade now to continue using our services.",
            //            success: false,
            //            orgId: org.Id,
            //            category: "PlanExpiry"
            //        );

            //        await _emailService.SendEmailAsync(
            //            org.Email,
            //            "Your Free Trial Has Ended",
            //            $"Hi {org.OwnerName}, your free trial ended on {trial.TrialEndDate?.ToString("yyyy-MM-dd")}. Please upgrade to a paid plan to continue using the service."
            //        );
            //    }
            //}

            //await _context.SaveChangesAsync();
        }



    }
}