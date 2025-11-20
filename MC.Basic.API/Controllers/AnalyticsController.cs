using MC.Basic.Infrastructure.Services;
using MC.Basic.Application.Interfaces;
using MC.Basic.Application.Models.Analytics;
using Microsoft.AspNetCore.Mvc;
using MC.Basic.API.Helpers;
using MC.Basic.Application.Models.DataModel;
using Microsoft.AspNetCore.Cors;

public class FacebookAnalyticsRequest
{
    public string PostId { get; set; } = "";
    public string AccessToken { get; set; } = "";
}

public class InstagramAnalyticsRequest
{
    public string MediaId { get; set; } = "";
    public string AccessToken { get; set; } = "";
}

public class YouTubeAnalyticsRequest
{
    public string VideoId { get; set; } = "";
    public string AccessToken { get; set; } = "";
}

public class LinkedInAnalyticsRequest
{
    public string ShareId { get; set; } = "";
    public string AccessToken { get; set; } = "";
}

public class PinterestAnalyticsRequest
{
    public string PinId { get; set; } = "";
    public string AccessToken { get; set; } = "";
}

namespace MC.Basic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AnalyticsController : ControllerBase
    {
        private readonly IPlatformAnalyticsService _platformAnalyticsService;
        private readonly IAnalyticsService _analyticsService;
        private readonly ILogger<AnalyticsController> _logger;
        private readonly ITokenValidationService _tokenValidationService;
        private readonly IPlatformIdValidationService _idValidationService;

        public AnalyticsController(
            IPlatformAnalyticsService platformAnalyticsService,
            IAnalyticsService analyticsService,
            ILogger<AnalyticsController> logger)
        {
            _platformAnalyticsService = platformAnalyticsService;
            _analyticsService = analyticsService;
            _logger = logger;
        }

        /// <summary>
        /// Get Facebook post analytics
        /// </summary>
        [HttpGet("facebook/{postId}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetFacebookAnalytics(string postId, [FromQuery] string accessToken)
        {
            try
            {
                if (string.IsNullOrEmpty(accessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetFacebookPostAnalytics(postId, accessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "Facebook analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Facebook analytics for post {PostId}", postId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get Instagram post analytics
        /// </summary>
        [HttpGet("instagram/{mediaId}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetInstagramAnalytics(string mediaId, [FromQuery] string accessToken)
        {
            try
            {
                if (string.IsNullOrEmpty(accessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetInstagramPostAnalytics(mediaId, accessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "Instagram analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Instagram analytics for media {MediaId}", mediaId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get YouTube video analytics
        /// </summary>
        [HttpGet("youtube/{videoId}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetYouTubeAnalytics(string videoId, [FromQuery] string accessToken)
        {
            try
            {
                if (string.IsNullOrEmpty(accessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetYouTubeVideoAnalytics(videoId, accessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "YouTube analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting YouTube analytics for video {VideoId}", videoId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get LinkedIn share analytics
        /// </summary>
        [HttpGet("linkedin/{shareId}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetLinkedInAnalytics(string shareId, [FromQuery] string accessToken)
        {
            try
            {
                if (string.IsNullOrEmpty(accessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetLinkedInShareAnalytics(shareId, accessToken);
                
                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "LinkedIn analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting LinkedIn analytics for share {ShareId}", shareId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get Pinterest pin analytics
        /// </summary>
        [HttpGet("pinterest/{pinId}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetPinterestAnalytics(string pinId, [FromQuery] string accessToken)
        {
            try
            {
                if (string.IsNullOrEmpty(accessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetPinterestPinAnalytics(pinId, accessToken);
                
                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "Pinterest analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Pinterest analytics for pin {PinId}", pinId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get analytics for all posts in an organisation
        /// </summary>
        [HttpPost("organisation")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetOrganisationAnalytics([FromBody] ApiRequest<long> request)
        {
            try
            {
                var organisationId = request.Data;
                var results = await _analyticsService.GetAllPostAnalytics(organisationId);
                
                var summary = new
                {
                    TotalPosts = results.Count,
                    SuccessfulFetches = results.Count(r => r.Success),
                    FailedFetches = results.Count(r => !r.Success),
                    PlatformBreakdown = results.GroupBy(r => r.Platform)
                        .ToDictionary(g => g.Key, g => new
                        {
                            Count = g.Count(),
                            Successful = g.Count(r => r.Success),
                            Failed = g.Count(r => !r.Success)
                        }),
                    LastFetched = DateTime.UtcNow
                };

                return Ok(new ApiResponse<object>
                {
                    Data = new
                    {
                        Summary = summary,
                        Results = results
                    },
                    IsSuccess = true,
                    Message = "Organisation analytics retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting organisation analytics for {OrganisationId}", request.Data);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get Facebook post analytics (POST version for frontend)
        /// </summary>
        [HttpPost("facebook-analytics")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> PostFacebookAnalytics([FromBody] FacebookAnalyticsRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.AccessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetFacebookPostAnalytics(request.PostId, request.AccessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "Facebook analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Facebook analytics for post {PostId}", request.PostId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get Instagram post analytics (POST version for frontend)
        /// </summary>
        [HttpPost("instagram-analytics")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> PostInstagramAnalytics([FromBody] InstagramAnalyticsRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.AccessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetInstagramPostAnalytics(request.MediaId, request.AccessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "Instagram analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Instagram analytics for media {MediaId}", request.MediaId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get YouTube video analytics (POST version for frontend)
        /// </summary>
        [HttpPost("youtube-analytics")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> PostYouTubeAnalytics([FromBody] YouTubeAnalyticsRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.AccessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetYouTubeVideoAnalytics(request.VideoId, request.AccessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "YouTube analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting YouTube analytics for video {VideoId}", request.VideoId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get LinkedIn share analytics (POST version for frontend)
        /// </summary>
        [HttpPost("linkedin-analytics")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> PostLinkedInAnalytics([FromBody] LinkedInAnalyticsRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.AccessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetLinkedInShareAnalytics(request.ShareId, request.AccessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "LinkedIn analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting LinkedIn analytics for share {ShareId}", request.ShareId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get Pinterest pin analytics (POST version for frontend)
        /// </summary>
        [HttpPost("pinterest-analytics")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> PostPinterestAnalytics([FromBody] PinterestAnalyticsRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.AccessToken))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Message = "Access token is required"
                    });
                }

                var result = await _platformAnalyticsService.GetPinterestPinAnalytics(request.PinId, request.AccessToken);

                return Ok(new ApiResponse<PlatformAnalyticsResult>
                {
                    Data = result,
                    IsSuccess = result.Success,
                    Message = result.Success ? "Pinterest analytics retrieved successfully" : result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Pinterest analytics for pin {PinId}", request.PinId);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get analytics summary for dashboard
        /// </summary>
        [HttpPost("summary")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetAnalyticsSummary([FromBody] ApiRequest<long> request)
        {
            try
            {
                var organisationId = request.Data;
                var results = await _analyticsService.GetAllPostAnalytics(organisationId);
                var successfulResults = results.Where(r => r.Success).ToList();

                var totalEngagements = successfulResults.Sum(r => 
                    r.Metrics.ContainsKey("total_engagements") ? 
                    Convert.ToInt32(r.Metrics["total_engagements"]) : 0);

                var totalImpressions = successfulResults.Sum(r => 
                    r.Metrics.ContainsKey("impressions") ? 
                    Convert.ToInt32(r.Metrics["impressions"]) : 0);

                var averageEngagementRate = successfulResults.Any() ? 
                    successfulResults.Average(r => 
                        r.Metrics.ContainsKey("engagement_rate") ? 
                        Convert.ToDouble(r.Metrics["engagement_rate"]) : 0) : 0;

                var summary = new
                {
                    TotalPosts = successfulResults.Count,
                    TotalEngagements = totalEngagements,
                    TotalImpressions = totalImpressions,
                    AverageEngagementRate = Math.Round(averageEngagementRate, 2),
                    PlatformBreakdown = successfulResults.GroupBy(r => r.Platform)
                        .ToDictionary(g => g.Key, g => new
                        {
                            PostCount = g.Count(),
                            TotalEngagements = g.Sum(r => 
                                r.Metrics.ContainsKey("total_engagements") ? 
                                Convert.ToInt32(r.Metrics["total_engagements"]) : 0),
                            AverageEngagementRate = g.Average(r => 
                                r.Metrics.ContainsKey("engagement_rate") ? 
                                Convert.ToDouble(r.Metrics["engagement_rate"]) : 0)
                        }),
                    TopPosts = successfulResults
                        .OrderByDescending(r => 
                            r.Metrics.ContainsKey("engagement_rate") ? 
                            Convert.ToDouble(r.Metrics["engagement_rate"]) : 0)
                        .Take(5)
                        .Select(r => new
                        {
                            r.PostTransactionId,
                            r.Platform,
                            Message = r.Message?.Length > 100 ? r.Message.Substring(0, 100) + "..." : r.Message,
                            EngagementRate = r.Metrics.ContainsKey("engagement_rate") ? 
                                Convert.ToDouble(r.Metrics["engagement_rate"]) : 0,
                            TotalEngagements = r.Metrics.ContainsKey("total_engagements") ? 
                                Convert.ToInt32(r.Metrics["total_engagements"]) : 0
                        })
                };

                return Ok(new ApiResponse<object>
                {
                    Data = summary,
                    IsSuccess = true,
                    Message = "Analytics summary retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting analytics summary for organisation {OrganisationId}", request.Data);
                return StatusCode(500, new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Internal server error"
                });
            }
        }
    }
}
