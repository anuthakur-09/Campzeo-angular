using MC.Basic.Application.Interfaces;
using MC.Basic.Application.Models.Analytics;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;

namespace MC.Basic.Infrastructure.Services
{
    public class EnhancedPlatformAnalyticsService : IPlatformAnalyticsService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<EnhancedPlatformAnalyticsService> _logger;
        private readonly ITokenValidationService _tokenValidationService;
        private readonly IPlatformIdValidationService _idValidationService;
        private readonly IRateLimitingService _rateLimitingService;
        private readonly IAnalyticsErrorDiagnosticsService _errorDiagnosticsService;

        public EnhancedPlatformAnalyticsService(
            HttpClient httpClient,
            ILogger<EnhancedPlatformAnalyticsService> logger,
            ITokenValidationService tokenValidationService,
            IPlatformIdValidationService idValidationService,
            IRateLimitingService rateLimitingService,
            IAnalyticsErrorDiagnosticsService errorDiagnosticsService)
        {
            _httpClient = httpClient;
            _logger = logger;
            _tokenValidationService = tokenValidationService;
            _idValidationService = idValidationService;
            _rateLimitingService = rateLimitingService;
            _errorDiagnosticsService = errorDiagnosticsService;
        }

        public async Task<PlatformAnalyticsResult> GetFacebookPostAnalytics(string postId, string accessToken)
        {
            return await _rateLimitingService.ExecuteWithRetryAsync("facebook", async () =>
            {
                // Validate token first
                var tokenValidation = await _tokenValidationService.ValidateFacebookToken(accessToken);
                if (!tokenValidation.IsValid)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        Platform = "Facebook",
                        PostId = postId,
                        ErrorMessage = $"Invalid token: {tokenValidation.ErrorMessage}",
                        PostData = new Dictionary<string, object>
                        {
                            ["tokenIssue"] = true,
                            ["missingScopes"] = tokenValidation.MissingScopes
                        }
                    };
                }

                // Validate and normalize post ID
                var idValidation = _idValidationService.ValidateFacebookPostId(postId);
                if (!idValidation.IsValid)
                {
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        Platform = "Facebook",
                        PostId = postId,
                        ErrorMessage = $"Invalid post ID: {idValidation.ErrorMessage}"
                    };
                }

                var validatedPostId = idValidation.ValidatedId!;

                try
                {
                    // Use latest API version with enhanced fields
                    var insightsUrl = $"https://graph.facebook.com/v21.0/{validatedPostId}/insights?metric=post_impressions,post_impressions_unique,post_engaged_users,post_reactions_like_total,post_reactions_love_total,post_reactions_wow_total,post_reactions_haha_total,post_reactions_sorry_total,post_reactions_anger_total,post_clicks,post_clicks_unique&access_token={accessToken}";
                    var postUrl = $"https://graph.facebook.com/v21.0/{validatedPostId}?fields=shares,comments.summary(true),reactions.summary(true),created_time,message,full_picture,permalink_url,status_type&access_token={accessToken}";

                    var insightsResponse = await _httpClient.GetAsync(insightsUrl);
                    var postResponse = await _httpClient.GetAsync(postUrl);

                    var metrics = new Dictionary<string, object>();

                    // Process insights data with robust parsing
                    if (insightsResponse.IsSuccessStatusCode)
                    {
                        var insightsContent = await insightsResponse.Content.ReadAsStringAsync();
                        var parsedInsights = ParseFacebookInsights(insightsContent);
                        foreach (var kvp in parsedInsights)
                        {
                            metrics[kvp.Key] = kvp.Value;
                        }
                    }
                    else
                    {
                        var diagnosis = _errorDiagnosticsService.DiagnoseError("facebook", insightsResponse, insightsUrl);
                        _logger.LogWarning("Facebook insights request failed: {Error}", diagnosis.ErrorMessage);
                    }

                    // Process post data with robust parsing
                    if (postResponse.IsSuccessStatusCode)
                    {
                        var postContent = await postResponse.Content.ReadAsStringAsync();
                        var parsedPost = ParseFacebookPostData(postContent);
                        foreach (var kvp in parsedPost)
                        {
                            metrics[kvp.Key] = kvp.Value;
                        }
                    }
                    else
                    {
                        var diagnosis = _errorDiagnosticsService.DiagnoseError("facebook", postResponse, postUrl);
                        _logger.LogWarning("Facebook post request failed: {Error}", diagnosis.ErrorMessage);
                    }

                    // Calculate engagement rate
                    if (metrics.ContainsKey("post_impressions") && metrics.ContainsKey("post_engaged_users"))
                    {
                        var impressions = Convert.ToDouble(metrics["post_impressions"]);
                        var engagements = Convert.ToDouble(metrics["post_engaged_users"]);
                        if (impressions > 0)
                        {
                            metrics["engagement_rate"] = Math.Round(engagements / impressions * 100, 2);
                        }
                    }

                    return new PlatformAnalyticsResult
                    {
                        Success = true,
                        Platform = "Facebook",
                        PostId = validatedPostId,
                        Metrics = metrics,
                        PostData = new Dictionary<string, object>
                        {
                            ["isReal"] = true,
                            ["apiVersion"] = "v21.0",
                            ["tokenValid"] = true
                        },
                        FetchedAt = DateTime.UtcNow
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error fetching Facebook analytics for post {PostId}", validatedPostId);
                    var diagnosis = _errorDiagnosticsService.DiagnoseException("facebook", ex, $"Facebook analytics for {validatedPostId}");
                    
                    return new PlatformAnalyticsResult
                    {
                        Success = false,
                        Platform = "Facebook",
                        PostId = validatedPostId,
                        ErrorMessage = diagnosis.UserFriendlyMessage,
                        PostData = new Dictionary<string, object>
                        {
                            ["errorType"] = diagnosis.ErrorType,
                            ["isRetryable"] = diagnosis.IsRetryable,
                            ["suggestedActions"] = diagnosis.SuggestedActions
                        }
                    };
                }
            });
        }

        private Dictionary<string, object> ParseFacebookInsights(string jsonContent)
        {
            var metrics = new Dictionary<string, object>();
            
            try
            {
                var data = JObject.Parse(jsonContent);
                var insights = data["data"]?.ToArray();

                if (insights != null)
                {
                    foreach (var insight in insights)
                    {
                        var name = insight["name"]?.ToString();
                        var values = insight["values"]?.ToArray();

                        if (!string.IsNullOrEmpty(name) && values?.Length > 0)
                        {
                            // Get the most recent value
                            var latestValue = values.Last();
                            var value = latestValue["value"];

                            if (value != null)
                            {
                                // Handle different value types
                                if (value.Type == JTokenType.Integer)
                                {
                                    metrics[name.ToLower()] = value.Value<int>();
                                }
                                else if (value.Type == JTokenType.Float)
                                {
                                    metrics[name.ToLower()] = value.Value<double>();
                                }
                                else if (value.Type == JTokenType.Object)
                                {
                                    // Handle nested objects (like reaction breakdowns)
                                    var objValue = value.ToObject<Dictionary<string, object>>();
                                    if (objValue != null)
                                    {
                                        foreach (var kvp in objValue)
                                        {
                                            metrics[$"{name.ToLower()}_{kvp.Key}"] = kvp.Value;
                                        }
                                    }
                                }
                                else
                                {
                                    metrics[name.ToLower()] = value.ToString();
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error parsing Facebook insights JSON");
                metrics["parsing_error"] = ex.Message;
            }

            return metrics;
        }

        private Dictionary<string, object> ParseFacebookPostData(string jsonContent)
        {
            var metrics = new Dictionary<string, object>();
            
            try
            {
                var data = JObject.Parse(jsonContent);

                // Parse shares
                if (data["shares"]?["count"] != null)
                {
                    metrics["shares"] = data["shares"]["count"].Value<int>();
                }

                // Parse comments
                if (data["comments"]?["summary"]?["total_count"] != null)
                {
                    metrics["comments"] = data["comments"]["summary"]["total_count"].Value<int>();
                }

                // Parse reactions
                if (data["reactions"]?["summary"]?["total_count"] != null)
                {
                    metrics["reactions"] = data["reactions"]["summary"]["total_count"].Value<int>();
                }

                // Parse other fields
                var simpleFields = new[] { "created_time", "message", "full_picture", "permalink_url", "status_type" };
                foreach (var field in simpleFields)
                {
                    if (data[field] != null)
                    {
                        metrics[field] = data[field].ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error parsing Facebook post data JSON");
                metrics["parsing_error"] = ex.Message;
            }

            return metrics;
        }

        // Placeholder implementations for other platforms - would follow similar pattern
        public async Task<PlatformAnalyticsResult> GetInstagramPostAnalytics(string mediaId, string accessToken)
        {
            // Similar implementation to Facebook but for Instagram
            throw new NotImplementedException("Instagram analytics implementation follows same pattern as Facebook");
        }

        public async Task<PlatformAnalyticsResult> GetYouTubeVideoAnalytics(string videoId, string accessToken)
        {
            // Similar implementation with YouTube-specific validation and parsing
            throw new NotImplementedException("YouTube analytics implementation follows same pattern");
        }

        public async Task<PlatformAnalyticsResult> GetLinkedInShareAnalytics(string shareId, string accessToken)
        {
            // Similar implementation with LinkedIn-specific validation and parsing
            throw new NotImplementedException("LinkedIn analytics implementation follows same pattern");
        }

        public async Task<PlatformAnalyticsResult> GetPinterestPinAnalytics(string pinId, string accessToken)
        {
            // Similar implementation with Pinterest-specific validation and parsing
            throw new NotImplementedException("Pinterest analytics implementation follows same pattern");
        }

        public async Task<List<PlatformAnalyticsResult>> GetAllPostAnalytics(long organisationId)
        {
            // Implementation would use the enhanced individual platform methods
            throw new NotImplementedException("Organization analytics would use enhanced platform methods");
        }
    }
}
