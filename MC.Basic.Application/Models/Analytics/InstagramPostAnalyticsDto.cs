using System.Text.Json.Serialization;

namespace MC.Basic.Application.Models.Analytics
{
    public class InstagramPostAnalyticsDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("like_count")]
        public int LikeCount { get; set; }

        [JsonPropertyName("comments_count")]
        public int CommentsCount { get; set; }

        [JsonPropertyName("media_type")]
        public string MediaType { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public string Timestamp { get; set; } = string.Empty;
    }

    // For Instagram Insights API
    public class InstagramInsightsDto
    {
        [JsonPropertyName("data")]
        public List<InstagramInsightDataDto> Data { get; set; } = new();
    }

    public class InstagramInsightDataDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("values")]
        public List<InstagramInsightValueDto> Values { get; set; } = new();
    }

    public class InstagramInsightValueDto
    {
        [JsonPropertyName("value")]
        public int Value { get; set; }
    }
}
