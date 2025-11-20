using System.Text.Json.Serialization;

namespace MC.Basic.Application.Models.Analytics
{
    public class PinterestPostAnalyticsDto
    {
        [JsonPropertyName("all_time")]
        public PinterestAllTimeDto? AllTime { get; set; }

        [JsonPropertyName("daily_metrics")]
        public List<PinterestDailyMetricDto> DailyMetrics { get; set; } = new();
    }

    public class PinterestAllTimeDto
    {
        [JsonPropertyName("IMPRESSION")]
        public int Impression { get; set; }

        [JsonPropertyName("SAVE")]
        public int Save { get; set; }

        [JsonPropertyName("PIN_CLICK")]
        public int PinClick { get; set; }

        [JsonPropertyName("OUTBOUND_CLICK")]
        public int OutboundClick { get; set; }
    }

    public class PinterestDailyMetricDto
    {
        [JsonPropertyName("date")]
        public string Date { get; set; } = string.Empty;

        [JsonPropertyName("metrics")]
        public Dictionary<string, int> Metrics { get; set; } = new();
    }
}
