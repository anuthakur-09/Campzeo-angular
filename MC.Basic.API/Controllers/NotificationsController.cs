using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Application.Models.Notifications;
using MC.Basic.Persistance;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;



[Route("api/[controller]")]
[ApiController]
public class NotificationController : ControllerBase
{
    private readonly BasicDbContext _context;
    private readonly NotificationService _notificationService;
    private readonly IHubContext<NotificationHub> _hubContext;

    public NotificationController(
        BasicDbContext context,
        NotificationService notificationService,
        IHubContext<NotificationHub> hubContext)
    {
        _context = context;
        _notificationService = notificationService;
        _hubContext = hubContext;
    }

    [HttpGet("{orgId:long}")]
    public async Task<IActionResult> GetNotifications(long orgId)
    {
        if (orgId <= 0) return BadRequest("Invalid Organization Id");

        var notifications = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.OrgId == orgId && !n.IsDelete)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Message = n.Message,
                CreatedAt = n.CreatedAt,
                Type = n.Type,
                CampaignId = n.CampaignId,
                Platform = n.Platform,
                IsRead = n.IsRead,
                IsSuccess = n.IsSuccess,
                IsDelete = n.IsDelete,
                OrgId = n.OrgId
            })
            .ToListAsync();

        return Ok(notifications);
    }

    [HttpPost("MarkAsRead/{notificationId}/{orgId}")]
    public async Task<IActionResult> MarkAsRead(int notificationId, long orgId)
    {
        // Update DB first
        await _notificationService.MarkAsReadAsync(notificationId, orgId);

        // Then notify all clients in the org group
        await _hubContext.Clients.Group(HubGroups.Org(orgId))
            .SendAsync("NotificationMarkedAsRead", new
            {
                NotificationId = notificationId,
                OrgId = orgId
            });

        return Ok();
    }


    [HttpPost("MarkAllAsRead/{orgId:long}")]
    public async Task<IActionResult> MarkAllAsRead(long orgId)
    {
        await _notificationService.MarkAllReadByOrgIdAsync(orgId);
        return Ok();
    }

    [HttpPost("SoftDelete/{id:int}")]
    public async Task<IActionResult> SoftDelete(int id)
    {
        await _notificationService.SoftDeleteAsync(id);
        return Ok();
    }

    [HttpPost("SendToOrg")]
    public async Task<IActionResult> SendNotificationToOrg([FromBody] SendNotificationRequest request)
    {
        if (request == null || request.OrgId <= 0 || string.IsNullOrEmpty(request.Message))
            return BadRequest("Invalid request data");

        var saved = await _notificationService
            .SaveNotificationForOrgAsync(request.Message, request.IsSuccess, request.OrgId, request.Platform);

        if (saved == null)
            return Ok(new { message = "Duplicate notification skipped" });

        await _hubContext.Clients.Group(HubGroups.Org(request.OrgId))
            .SendAsync("ReceiveNotification", new
            {
                id = saved.Id,
                message = saved.Message,
                createdAt = saved.CreatedAt,
                orgId = saved.OrgId,
                isSuccess = saved.IsSuccess,
                platform = saved.Platform
            });

        return Ok(new { message = $"Notification sent to OrgId: {request.OrgId}" });
    }


    [HttpPost("SendToAllOrgs")]
    public async Task<IActionResult> SendNotificationToAllOrgs([FromBody] SendNotificationRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("Invalid request data");

        await _notificationService.SaveNotificationForAllOrgsAsync(request.Message, request.IsSuccess, request.Platform);

        return Ok(new { message = "Notification sent to all organizations" });
    }


    [HttpGet("plan-expiry/{orgId}")]
    public async Task<IActionResult> GetPlanExpiryNotifications(int orgId)
    {
        var notifications = await _notificationService.GetPlanExpiryNotificationsAsync(orgId);
        return Ok(notifications);
    }
}

public class SendNotificationRequest
{
    public long OrgId { get; set; }           // use long consistently
    public string Message { get; set; } = "";
    public bool IsSuccess { get; set; }
    public string? Platform { get; set; }
}
