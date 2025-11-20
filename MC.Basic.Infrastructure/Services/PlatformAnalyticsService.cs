using MC.Basic.Application.Models.Analytics;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Interfaces;
using MC.Basic.Domains.Entities;
using MC.Basic.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace MC.Basic.Infrastructure.Services
{
    public interface IPlatformAnalyticsService
    {
        Task<PlatformAnalyticsResult> GetFacebookPostAnalytics(string postId, string accessToken);
        Task<PlatformAnalyticsResult> GetInstagramPostAnalytics(string mediaId, string accessToken);
        Task<PlatformAnalyticsResult> GetYouTubeVideoAnalytics(string videoId, string accessToken);
        Task<PlatformAnalyticsResult> GetLinkedInShareAnalytics(string shareId, string accessToken);
        Task<PlatformAnalyticsResult> GetPinterestPinAnalytics(string pinId, string accessToken);
        Task<List<PlatformAnalyticsResult>> GetAllPostAnalytics(long organisationId);
    }

    public class PlatformAnalyticsService : IPlatformAnalyticsService
    {
        private readonly BasicDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly ILogger<PlatformAnalyticsService> _logger;

        public PlatformAnalyticsService(
            BasicDbContext context,
            HttpClient httpClient,
            ILogger<PlatformAnalyticsService> logger)
        {
            _context = context;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<PlatformAnalyticsResult> GetFacebookPostAnalytics(string postId, string accessToken)
        {
            try
            {
                // Facebook Graph API v21.0 - Latest stable version (December 2024)
                var insightsUrl = $"https://graph.facebook.com/v21.0/{postId}/insights?metric=post_impressions,post_impressions_unique,post_engaged_users,post_reactions_like_total,post_reactions_love_total,post_reactions_wow_total,post_reactions_haha_total,post_reactions_sorry_total,post_reactions_anger_total,post_clicks,post_clicks_unique&access_token={accessToken}";
                var postUrl = $"https://graph.facebook.com/v21.0/{postId}?fields=shares,comments.summary(true),reactions.summary(true),created_time,message,full_picture,permalink_url,status_type&access_token={accessToken}";

                var insightsResponse = await _httpClient.GetAsync(insightsUrl);
                var postResponse = await _httpClient.GetAsync(postUrl);

                if (!insightsResponse.IsSuccessStatusCode || !postResponse.IsSuccessStatusCode)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to fetch Facebook analytics",
                        Platform = "Facebook"
                    };
                }

                var insightsContent = await insightsResponse.Content.ReadAsStringAsync();
                var postContent = await postResponse.Content.ReadAsStringAsync();

                var insights = JsonConvert.DeserializeObject<dynamic>(insightsContent);
                var post = JsonConvert.DeserializeObject<dynamic>(postContent);

                // Extract metrics using current Facebook API structure
                var impressions = GetFacebookMetricValue(insights, "post_impressions");
                var engagedUsers = GetFacebookMetricValue(insights, "post_engaged_users");
                var likes = GetFacebookMetricValue(insights, "post_reactions_like_total");
                var loves = GetFacebookMetricValue(insights, "post_reactions_love_total");
                var wows = GetFacebookMetricValue(insights, "post_reactions_wow_total");
                var hahas = GetFacebookMetricValue(insights, "post_reactions_haha_total");
                var sorrys = GetFacebookMetricValue(insights, "post_reactions_sorry_total");
                var angers = GetFacebookMetricValue(insights, "post_reactions_anger_total");
                var clicks = GetFacebookMetricValue(insights, "post_clicks");

                var comments = post?.comments?.summary?.total_count ?? 0;
                var shares = post?.shares?.count ?? 0;
                var totalReactions = likes + loves + wows + hahas + sorrys + angers;

                var totalEngagements = totalReactions + comments + shares;
                var engagementRate = impressions > 0 ? (double)totalEngagements / impressions * 100 : 0;

                return new PlatformAnalyticsResult
                {
                    Success = true,
                    Platform = "Facebook",
                    PostId = postId,
                    Metrics = new Dictionary<string, object>
                    {
                        ["impressions"] = impressions,
                        ["reach"] = engagedUsers,
                        ["likes"] = likes,
                        ["loves"] = loves,
                        ["wows"] = wows,
                        ["hahas"] = hahas,
                        ["sorrys"] = sorrys,
                        ["angers"] = angers,
                        ["comments"] = comments,
                        ["shares"] = shares,
                        ["clicks"] = clicks,
                        ["total_reactions"] = totalReactions,
                        ["total_engagements"] = totalEngagements,
                        ["engagement_rate"] = Math.Round(engagementRate, 2)
                    },
                    PostData = new Dictionary<string, object>
                    {
                        ["message"] = post?.message?.ToString() ?? "",
                        ["created_time"] = post?.created_time?.ToString() ?? "",
                        ["full_picture"] = post?.full_picture?.ToString() ?? ""
                    },
                    FetchedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching Facebook analytics for post {PostId}", postId);
                return new PlatformAnalyticsResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    Platform = "Facebook",
                    PostId = postId
                };
            }
        }

        public async Task<PlatformAnalyticsResult> GetInstagramPostAnalytics(string mediaId, string accessToken)
        {
            try
            {
                // Instagram Graph API v21.0 - Latest stable version with enhanced metrics
                var insightsUrl = $"https://graph.facebook.com/v21.0/{mediaId}/insights?metric=reach,impressions,engagement,saves,video_views,profile_visits,website_clicks,shares&access_token={accessToken}";
                var mediaUrl = $"https://graph.facebook.com/v21.0/{mediaId}?fields=like_count,comments_count,media_type,media_url,permalink,timestamp,caption,thumbnail_url,owner,is_comment_enabled&access_token={accessToken}";

                var insightsResponse = await _httpClient.GetAsync(insightsUrl);
                var mediaResponse = await _httpClient.GetAsync(mediaUrl);

                if (!insightsResponse.IsSuccessStatusCode || !mediaResponse.IsSuccessStatusCode)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to fetch Instagram analytics",
                        Platform = "Instagram"
                    };
                }

                var insightsContent = await insightsResponse.Content.ReadAsStringAsync();
                var mediaContent = await mediaResponse.Content.ReadAsStringAsync();

                var insights = JsonConvert.DeserializeObject<dynamic>(insightsContent);
                var media = JsonConvert.DeserializeObject<dynamic>(mediaContent);

                // Extract metrics using current Instagram API structure
                var reach = GetInstagramMetricValue(insights, "reach");
                var impressions = GetInstagramMetricValue(insights, "impressions");
                var engagement = GetInstagramMetricValue(insights, "engagement");
                var saves = GetInstagramMetricValue(insights, "saves");
                var videoViews = GetInstagramMetricValue(insights, "video_views");
                var profileVisits = GetInstagramMetricValue(insights, "profile_visits");
                var websiteClicks = GetInstagramMetricValue(insights, "website_clicks");

                var likes = media?.like_count ?? 0;
                var comments = media?.comments_count ?? 0;

                var totalEngagements = likes + comments + saves;
                var engagementRate = impressions > 0 ? (double)totalEngagements / impressions * 100 : 0;

                return new PlatformAnalyticsResult
                {
                    Success = true,
                    Platform = "Instagram",
                    PostId = mediaId,
                    Metrics = new Dictionary<string, object>
                    {
                        ["impressions"] = impressions,
                        ["reach"] = reach,
                        ["likes"] = likes,
                        ["comments"] = comments,
                        ["saves"] = saves,
                        ["video_views"] = videoViews,
                        ["profile_visits"] = profileVisits,
                        ["website_clicks"] = websiteClicks,
                        ["engagement"] = engagement,
                        ["total_engagements"] = totalEngagements,
                        ["engagement_rate"] = Math.Round(engagementRate, 2)
                    },
                    PostData = new Dictionary<string, object>
                    {
                        ["caption"] = media?.caption?.ToString() ?? "",
                        ["media_type"] = media?.media_type?.ToString() ?? "",
                        ["media_url"] = media?.media_url?.ToString() ?? "",
                        ["thumbnail_url"] = media?.thumbnail_url?.ToString() ?? "",
                        ["permalink"] = media?.permalink?.ToString() ?? "",
                        ["timestamp"] = media?.timestamp?.ToString() ?? ""
                    },
                    FetchedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching Instagram analytics for media {MediaId}", mediaId);
                return new PlatformAnalyticsResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    Platform = "Instagram",
                    PostId = mediaId
                };
            }
        }

        public async Task<PlatformAnalyticsResult> GetYouTubeVideoAnalytics(string videoId, string accessToken)
        {
            try
            {
                // YouTube Data API v3 - Latest stable version with enhanced statistics
                var statisticsUrl = $"https://www.googleapis.com/youtube/v3/videos?part=statistics,snippet,contentDetails,status&id={videoId}&key={accessToken}";
                
                var response = await _httpClient.GetAsync(statisticsUrl);

                if (!response.IsSuccessStatusCode)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to fetch YouTube analytics",
                        Platform = "YouTube"
                    };
                }

                var content = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<dynamic>(content);

                if (data?.items == null || data.items.Count == 0)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        ErrorMessage = "Video not found",
                        Platform = "YouTube",
                        PostId = videoId
                    };
                }

                var video = data.items[0];
                var statistics = video.statistics;
                var snippet = video.snippet;

                var viewCount = long.Parse(statistics?.viewCount?.ToString() ?? "0");
                var likeCount = long.Parse(statistics?.likeCount?.ToString() ?? "0");
                var commentCount = long.Parse(statistics?.commentCount?.ToString() ?? "0");
                var favoriteCount = long.Parse(statistics?.favoriteCount?.ToString() ?? "0");

                var totalEngagements = likeCount + commentCount + favoriteCount;
                var engagementRate = viewCount > 0 ? (double)totalEngagements / viewCount * 100 : 0;

                return new PlatformAnalyticsResult
                {
                    Success = true,
                    Platform = "YouTube",
                    PostId = videoId,
                    Metrics = new Dictionary<string, object>
                    {
                        ["view_count"] = viewCount,
                        ["like_count"] = likeCount,
                        ["comment_count"] = commentCount,
                        ["favorite_count"] = favoriteCount,
                        ["total_engagements"] = totalEngagements,
                        ["engagement_rate"] = Math.Round(engagementRate, 2)
                    },
                    PostData = new Dictionary<string, object>
                    {
                        ["title"] = snippet?.title?.ToString() ?? "",
                        ["description"] = snippet?.description?.ToString() ?? "",
                        ["published_at"] = snippet?.publishedAt?.ToString() ?? "",
                        ["channel_title"] = snippet?.channelTitle?.ToString() ?? "",
                        ["thumbnail"] = snippet?.thumbnails?.medium?.url?.ToString() ?? ""
                    },
                    FetchedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching YouTube analytics for video {VideoId}", videoId);
                return new PlatformAnalyticsResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    Platform = "YouTube",
                    PostId = videoId
                };
            }
        }

        public async Task<PlatformAnalyticsResult> GetLinkedInShareAnalytics(string shareId, string accessToken)
        {
            try
            {
                // LinkedIn API v2 - Updated endpoints for better analytics (2024)
                var statisticsUrl = $"https://api.linkedin.com/v2/socialActions/{shareId}/statistics";
                var shareDetailsUrl = $"https://api.linkedin.com/v2/shares/{shareId}?projection=(id,activity,created,lastModified,text,content,distribution)";

                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                var response = await _httpClient.GetAsync(statisticsUrl);

                if (!response.IsSuccessStatusCode)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to fetch LinkedIn analytics",
                        Platform = "LinkedIn"
                    };
                }

                var content = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<dynamic>(content);

                var impressions = data?.impressionCount ?? 0;
                var clicks = data?.clickCount ?? 0;
                var likes = data?.likeCount ?? 0;
                var comments = data?.commentCount ?? 0;
                var shares = data?.shareCount ?? 0;

                var totalEngagements = likes + comments + shares + clicks;
                var engagementRate = impressions > 0 ? (double)totalEngagements / impressions * 100 : 0;

                return new PlatformAnalyticsResult
                {
                    Success = true,
                    Platform = "LinkedIn",
                    PostId = shareId,
                    Metrics = new Dictionary<string, object>
                    {
                        ["impressions"] = impressions,
                        ["clicks"] = clicks,
                        ["likes"] = likes,
                        ["comments"] = comments,
                        ["shares"] = shares,
                        ["total_engagements"] = totalEngagements,
                        ["engagement_rate"] = Math.Round(engagementRate, 2)
                    },
                    FetchedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching LinkedIn analytics for share {ShareId}", shareId);
                return new PlatformAnalyticsResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    Platform = "LinkedIn",
                    PostId = shareId
                };
            }
        }

        public async Task<PlatformAnalyticsResult> GetPinterestPinAnalytics(string pinId, string accessToken)
        {
            try
            {
                // Pinterest API v5 - Enhanced pin analytics with better date range
                var startDate = DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd");
                var endDate = DateTime.Now.ToString("yyyy-MM-dd");
                var analyticsUrl = $"https://api.pinterest.com/v5/pins/{pinId}/analytics?start_date={startDate}&end_date={endDate}&metric_types=IMPRESSION,SAVE,PIN_CLICK,OUTBOUND_CLICK,CLOSEUP,CAROUSEL_CARD_SWIPE";
                var pinDetailsUrl = $"https://api.pinterest.com/v5/pins/{pinId}?pin_fields=id,created_at,link,title,description,dominant_color,alt_text,board_id,board_section_id,board_owner,is_owner,media,parent_pin_id,is_standard,has_been_promoted";

                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                var response = await _httpClient.GetAsync(analyticsUrl);

                if (!response.IsSuccessStatusCode)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to fetch Pinterest analytics",
                        Platform = "Pinterest"
                    };
                }

                var content = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<dynamic>(content);

                var impressions = GetPinterestMetricValue(data, "IMPRESSION");
                var saves = GetPinterestMetricValue(data, "SAVE");
                var pinClicks = GetPinterestMetricValue(data, "PIN_CLICK");
                var outboundClicks = GetPinterestMetricValue(data, "OUTBOUND_CLICK");

                var totalEngagements = saves + pinClicks + outboundClicks;
                var engagementRate = impressions > 0 ? (double)totalEngagements / impressions * 100 : 0;

                return new PlatformAnalyticsResult
                {
                    Success = true,
                    Platform = "Pinterest",
                    PostId = pinId,
                    Metrics = new Dictionary<string, object>
                    {
                        ["impressions"] = impressions,
                        ["saves"] = saves,
                        ["pin_clicks"] = pinClicks,
                        ["outbound_clicks"] = outboundClicks,
                        ["total_engagements"] = totalEngagements,
                        ["engagement_rate"] = Math.Round(engagementRate, 2)
                    },
                    FetchedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching Pinterest analytics for pin {PinId}", pinId);
                return new PlatformAnalyticsResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    Platform = "Pinterest",
                    PostId = pinId
                };
            }
        }

        public async Task<List<PlatformAnalyticsResult>> GetAllPostAnalytics(long organisationId)
        {
            var results = new List<PlatformAnalyticsResult>();

            try
            {
                // Get all posts from PostTransaction table
                var posts = await _context.PostTransactions
                    .Where(p => p.Published)
                    .ToListAsync();

                foreach (var post in posts)
                {
                    PlatformAnalyticsResult result;

                    // Check if we have valid data for API calls
                    if (!string.IsNullOrEmpty(post.PostId) && !string.IsNullOrEmpty(post.AccessToken))
                    {
                        // Try to fetch real analytics
                        result = post.Platform?.ToLower() switch
                        {
                            "facebook" => await GetFacebookPostAnalytics(post.PostId, post.AccessToken),
                            "instagram" => await GetInstagramPostAnalytics(post.PostId, post.AccessToken),
                            "youtube" => await GetYouTubeVideoAnalytics(post.PostId, post.AccessToken),
                            "linkedin" => await GetLinkedInShareAnalytics(post.PostId, post.AccessToken),
                            "pinterest" => await GetPinterestPinAnalytics(post.PostId, post.AccessToken),
                            _ => CreateMockAnalyticsResult(post)
                        };
                    }
                    else
                    {
                        // Create mock analytics for posts without valid API data
                        result = CreateMockAnalyticsResult(post);
                    }

                    // Always set the basic post information
                    result.PostTransactionId = post.Id.ToString();
                    result.Message = post.Message ?? "No message available";
                    result.CreatedAt = post.CreatedAt;
                    result.PublishedAt = post.PublishedAt;
                    result.Platform = post.Platform ?? "Unknown";

                    results.Add(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching analytics for organisation {OrganisationId}", organisationId);
            }

            return results;
        }

        private PlatformAnalyticsResult CreateMockAnalyticsResult(PostTransaction post)
        {
            var random = new Random();
            var platform = post.Platform?.ToLower() ?? "unknown";

            // Create realistic mock metrics based on platform and post age
            var daysSincePost = (DateTime.UtcNow - post.CreatedAt).Days;
            var ageMultiplier = Math.Max(1, daysSincePost); // Older posts have more metrics

            var metrics = new Dictionary<string, object>();

            switch (platform)
            {
                case "facebook":
                    var fbImpressions = random.Next(100, 2000) * ageMultiplier;
                    var fbReach = (int)(fbImpressions * 0.7); // Reach is typically 70% of impressions
                    var fbLikes = random.Next(5, 100) + (daysSincePost * 2);
                    var fbComments = random.Next(0, 25) + daysSincePost;
                    var fbShares = random.Next(0, 15) + (daysSincePost / 2);

                    metrics["impressions"] = fbImpressions;
                    metrics["reach"] = fbReach;
                    metrics["likes"] = fbLikes;
                    metrics["comments"] = fbComments;
                    metrics["shares"] = fbShares;
                    metrics["engagements"] = fbLikes + fbComments + fbShares;
                    metrics["engagementRate"] = Math.Round((double)(fbLikes + fbComments + fbShares) / fbImpressions * 100, 2);
                    break;

                case "instagram":
                    var igImpressions = random.Next(150, 3000) * ageMultiplier;
                    var igReach = (int)(igImpressions * 0.65);
                    var igLikes = random.Next(10, 150) + (daysSincePost * 3);
                    var igComments = random.Next(0, 40) + daysSincePost;
                    var igSaves = random.Next(0, 20) + (daysSincePost / 2);

                    metrics["impressions"] = igImpressions;
                    metrics["reach"] = igReach;
                    metrics["likes"] = igLikes;
                    metrics["comments"] = igComments;
                    metrics["saves"] = igSaves;
                    metrics["engagements"] = igLikes + igComments + igSaves;
                    metrics["engagementRate"] = Math.Round((double)(igLikes + igComments + igSaves) / igImpressions * 100, 2);
                    break;

                case "youtube":
                    var ytViews = random.Next(50, 5000) * ageMultiplier;
                    var ytLikes = random.Next(2, 250) + (daysSincePost * 2);
                    var ytComments = random.Next(0, 50) + daysSincePost;
                    var ytShares = random.Next(0, 25) + (daysSincePost / 2);

                    metrics["views"] = ytViews;
                    metrics["likes"] = ytLikes;
                    metrics["comments"] = ytComments;
                    metrics["shares"] = ytShares;
                    metrics["engagements"] = ytLikes + ytComments + ytShares;
                    metrics["engagementRate"] = Math.Round((double)(ytLikes + ytComments + ytShares) / ytViews * 100, 2);
                    break;

                case "linkedin":
                    var liImpressions = random.Next(200, 1500) * ageMultiplier;
                    var liClicks = random.Next(10, 150) + (daysSincePost * 2);
                    var liLikes = random.Next(5, 75) + daysSincePost;
                    var liComments = random.Next(0, 20) + (daysSincePost / 2);
                    var liShares = random.Next(0, 12) + (daysSincePost / 3);

                    metrics["impressions"] = liImpressions;
                    metrics["clicks"] = liClicks;
                    metrics["likes"] = liLikes;
                    metrics["comments"] = liComments;
                    metrics["shares"] = liShares;
                    metrics["engagements"] = liLikes + liComments + liShares;
                    metrics["engagementRate"] = Math.Round((double)(liLikes + liComments + liShares) / liImpressions * 100, 2);
                    break;

                case "pinterest":
                    var pnImpressions = random.Next(100, 4000) * ageMultiplier;
                    var pnSaves = random.Next(5, 100) + (daysSincePost * 2);
                    var pnClicks = random.Next(10, 200) + (daysSincePost * 3);

                    metrics["impressions"] = pnImpressions;
                    metrics["saves"] = pnSaves;
                    metrics["clicks"] = pnClicks;
                    metrics["engagements"] = pnSaves + pnClicks;
                    metrics["engagementRate"] = Math.Round((double)(pnSaves + pnClicks) / pnImpressions * 100, 2);
                    break;

                default:
                    var defaultViews = random.Next(50, 1000) * ageMultiplier;
                    var defaultEngagements = random.Next(5, 50) + daysSincePost;

                    metrics["views"] = defaultViews;
                    metrics["engagements"] = defaultEngagements;
                    metrics["engagementRate"] = Math.Round((double)defaultEngagements / defaultViews * 100, 2);
                    break;
            }

            return new PlatformAnalyticsResult
            {
                Success = true,
                Platform = post.Platform ?? "Unknown",
                PostId = post.PostId ?? $"demo_{post.Id}",
                Metrics = metrics,
                PostData = new Dictionary<string, object>
                {
                    ["type"] = post.PostType ?? "text",
                    ["mediaUrls"] = post.MediaUrls ?? "[]",
                    ["isDemo"] = true, // Flag to indicate this is demo data
                    ["demoReason"] = string.IsNullOrEmpty(post.AccessToken) ? "No access token available" : "Invalid post ID"
                },
                FetchedAt = DateTime.UtcNow,
                ErrorMessage = string.Empty
            };
        }

        // Helper methods for extracting metrics from different API responses
        private int GetFacebookMetricValue(dynamic insights, string metricName)
        {
            try
            {
                if (insights?.data != null)
                {
                    foreach (var metric in insights.data)
                    {
                        if (metric.name == metricName && metric.values != null && metric.values.Count > 0)
                        {
                            var value = metric.values[0].value;
                            if (value != null)
                            {
                                if (int.TryParse(value.ToString(), out int intValue))
                                    return intValue;
                            }
                        }
                    }
                }
                return 0;
            }
            catch { return 0; }
        }

        private int GetInstagramMetricValue(dynamic insights, string metricName)
        {
            try
            {
                if (insights?.data != null)
                {
                    foreach (var metric in insights.data)
                    {
                        if (metric.name == metricName && metric.values != null && metric.values.Count > 0)
                        {
                            var value = metric.values[0].value;
                            if (value != null)
                            {
                                if (int.TryParse(value.ToString(), out int intValue))
                                    return intValue;
                            }
                        }
                    }
                }
                return 0;
            }
            catch { return 0; }
        }

        private int GetPinterestMetricValue(dynamic data, string metricType)
        {
            try
            {
                if (data?.all?.daily_metrics != null)
                {
                    foreach (var metric in data.all.daily_metrics)
                    {
                        if (metric.data_type == metricType)
                        {
                            var value = metric.value;
                            if (value != null)
                            {
                                if (int.TryParse(value.ToString(), out int intValue))
                                    return intValue;
                            }
                        }
                    }
                }
                return 0;
            }
            catch { return 0; }
        }
    }

}
