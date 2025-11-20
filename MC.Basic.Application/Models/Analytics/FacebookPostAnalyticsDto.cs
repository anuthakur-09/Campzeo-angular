using System.Text.Json.Serialization;

namespace MC.Basic.Application.Models.Analytics
{
    public class FacebookPostAnalyticsDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("likes")]
        public FacebookLikesDto? Likes { get; set; }

        [JsonPropertyName("comments")]
        public FacebookCommentsDto? Comments { get; set; }

        [JsonPropertyName("shares")]
        public FacebookSharesDto? Shares { get; set; }
    }

    public class FacebookLikesDto
    {
        [JsonPropertyName("summary")]
        public FacebookSummaryDto? Summary { get; set; }
    }

    public class FacebookCommentsDto
    {
        [JsonPropertyName("summary")]
        public FacebookSummaryDto? Summary { get; set; }
    }

    public class FacebookSharesDto
    {
        [JsonPropertyName("count")]
        public int Count { get; set; }
    }

    public class FacebookSummaryDto
    {
        [JsonPropertyName("total_count")]
        public int TotalCount { get; set; }
    }

    // For insights API
    public class FacebookInsightsDto
    {
        [JsonPropertyName("data")]
        public List<FacebookInsightDataDto> Data { get; set; } = new();
    }

    public class FacebookInsightDataDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("values")]
        public List<FacebookInsightValueDto> Values { get; set; } = new();
    }

    public class FacebookInsightValueDto
    {
        [JsonPropertyName("value")]
        public object Value { get; set; } = new();
    }
}
