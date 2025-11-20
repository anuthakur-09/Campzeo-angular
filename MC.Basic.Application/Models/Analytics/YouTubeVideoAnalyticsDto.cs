using System.Text.Json.Serialization;

namespace MC.Basic.Application.Models.Analytics
{
    public class YouTubeVideoAnalyticsDto
    {
        [JsonPropertyName("items")]
        public List<YouTubeVideoItemDto> Items { get; set; } = new();
    }

    public class YouTubeVideoItemDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("statistics")]
        public YouTubeStatisticsDto? Statistics { get; set; }
    }

    public class YouTubeStatisticsDto
    {
        [JsonPropertyName("viewCount")]
        public string ViewCount { get; set; } = "0";

        [JsonPropertyName("likeCount")]
        public string LikeCount { get; set; } = "0";

        [JsonPropertyName("commentCount")]
        public string CommentCount { get; set; } = "0";

        [JsonPropertyName("favoriteCount")]
        public string FavoriteCount { get; set; } = "0";
    }
}
