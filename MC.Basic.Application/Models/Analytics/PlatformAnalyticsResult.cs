namespace MC.Basic.Application.Models.Analytics
{
    /// <summary>
    /// Result model for platform analytics
    /// </summary>
    public class PlatformAnalyticsResult
    {
        public bool Success { get; set; }
        public string Platform { get; set; } = "";
        public string PostId { get; set; } = "";
        public string PostTransactionId { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public Dictionary<string, object> Metrics { get; set; } = new();
        public Dictionary<string, object> PostData { get; set; } = new();
        public DateTime FetchedAt { get; set; }
        public string ErrorMessage { get; set; } = "";
    }
}
