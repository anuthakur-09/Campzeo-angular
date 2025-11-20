namespace MC.Basic.Application.Models.Notifications
{
    public class NotificationDto
    {
        public long Id { get; set; }          // DB PK is bigint
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? Type { get; set; }
        public long? CampaignId { get; set; } // bigint → long?
        public string? Platform { get; set; }
        public bool IsRead { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsDelete { get; set; }
        public long? OrgId { get; set; }
        // bigint → long
    }

}
