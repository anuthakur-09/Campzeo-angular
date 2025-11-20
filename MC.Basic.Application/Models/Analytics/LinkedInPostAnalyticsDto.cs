using System.Text.Json.Serialization;

namespace MC.Basic.Application.Models.Analytics
{
    public class LinkedInPostAnalyticsDto
    {
        [JsonPropertyName("elements")]
        public List<LinkedInShareStatDto> Elements { get; set; } = new();
    }

    public class LinkedInShareStatDto
    {
        [JsonPropertyName("totalShareStatistics")]
        public LinkedInTotalShareStatDto? TotalShareStatistics { get; set; }

        [JsonPropertyName("organizationalEntity")]
        public string OrganizationalEntity { get; set; } = string.Empty;
    }

    public class LinkedInTotalShareStatDto
    {
        [JsonPropertyName("shareCount")]
        public int ShareCount { get; set; }

        [JsonPropertyName("likeCount")]
        public int LikeCount { get; set; }

        [JsonPropertyName("commentCount")]
        public int CommentCount { get; set; }

        [JsonPropertyName("clickCount")]
        public int ClickCount { get; set; }

        [JsonPropertyName("impressionCount")]
        public int ImpressionCount { get; set; }
    }
}
