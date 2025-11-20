using MC.Basic.Application.Models.Analytics;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;

namespace MC.Basic.Infrastructure.Services
{
    public interface IAnalyticsErrorDiagnosticsService
    {
        AnalyticsErrorDiagnosis DiagnoseError(string platform, HttpResponseMessage response, string requestUrl, string? responseContent = null);
        AnalyticsErrorDiagnosis DiagnoseException(string platform, Exception exception, string requestUrl);
        string GetUserFriendlyErrorMessage(AnalyticsErrorDiagnosis diagnosis);
        bool IsRetryableError(AnalyticsErrorDiagnosis diagnosis);
        TimeSpan? GetRetryDelay(AnalyticsErrorDiagnosis diagnosis);
    }

    public class AnalyticsErrorDiagnosis
    {
        public string Platform { get; set; } = "";
        public string ErrorType { get; set; } = "";
        public string ErrorCode { get; set; } = "";
        public string ErrorMessage { get; set; } = "";
        public string UserFriendlyMessage { get; set; } = "";
        public bool IsRetryable { get; set; }
        public TimeSpan? RetryAfter { get; set; }
        public Dictionary<string, object> Details { get; set; } = new();
        public List<string> SuggestedActions { get; set; } = new();
        public HttpStatusCode? HttpStatusCode { get; set; }
        public DateTime DiagnosedAt { get; set; } = DateTime.UtcNow;
    }

    public class AnalyticsErrorDiagnosticsService : IAnalyticsErrorDiagnosticsService
    {
        private readonly ILogger<AnalyticsErrorDiagnosticsService> _logger;

        public AnalyticsErrorDiagnosticsService(ILogger<AnalyticsErrorDiagnosticsService> logger)
        {
            _logger = logger;
        }

        public AnalyticsErrorDiagnosis DiagnoseError(string platform, HttpResponseMessage response, string requestUrl, string? responseContent = null)
        {
            var diagnosis = new AnalyticsErrorDiagnosis
            {
                Platform = platform,
                HttpStatusCode = response.StatusCode
            };

            try
            {
                responseContent ??= response.Content.ReadAsStringAsync().Result;
                diagnosis.Details["responseContent"] = responseContent;
                diagnosis.Details["requestUrl"] = requestUrl;

                switch (platform.ToLower())
                {
                    case "facebook":
                    case "instagram":
                        return DiagnoseFacebookInstagramError(diagnosis, response, responseContent);
                    case "youtube":
                        return DiagnoseYouTubeError(diagnosis, response, responseContent);
                    case "linkedin":
                        return DiagnoseLinkedInError(diagnosis, response, responseContent);
                    case "pinterest":
                        return DiagnosePinterestError(diagnosis, response, responseContent);
                    default:
                        return DiagnoseGenericError(diagnosis, response, responseContent);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error diagnosing {Platform} API error", platform);
                diagnosis.ErrorType = "DiagnosisError";
                diagnosis.ErrorMessage = "Failed to diagnose the original error";
                diagnosis.Details["diagnosisException"] = ex.Message;
                return diagnosis;
            }
        }

        public AnalyticsErrorDiagnosis DiagnoseException(string platform, Exception exception, string requestUrl)
        {
            var diagnosis = new AnalyticsErrorDiagnosis
            {
                Platform = platform,
                ErrorType = "Exception",
                ErrorMessage = exception.Message,
                Details = new Dictionary<string, object>
                {
                    ["exceptionType"] = exception.GetType().Name,
                    ["requestUrl"] = requestUrl,
                    ["stackTrace"] = exception.StackTrace ?? ""
                }
            };

            if (exception is HttpRequestException httpEx)
            {
                diagnosis.ErrorType = "HttpRequestException";
                diagnosis.IsRetryable = IsRetryableHttpException(httpEx);
                
                if (httpEx.Message.Contains("429"))
                {
                    diagnosis.ErrorCode = "RateLimit";
                    diagnosis.RetryAfter = TimeSpan.FromMinutes(5); // Default retry after
                    diagnosis.SuggestedActions.Add("Wait before retrying the request");
                    diagnosis.SuggestedActions.Add("Implement exponential backoff");
                }
            }
            else if (exception is TaskCanceledException)
            {
                diagnosis.ErrorType = "Timeout";
                diagnosis.ErrorCode = "RequestTimeout";
                diagnosis.IsRetryable = true;
                diagnosis.SuggestedActions.Add("Increase request timeout");
                diagnosis.SuggestedActions.Add("Check network connectivity");
            }

            diagnosis.UserFriendlyMessage = GetUserFriendlyErrorMessage(diagnosis);
            return diagnosis;
        }

        private AnalyticsErrorDiagnosis DiagnoseFacebookInstagramError(AnalyticsErrorDiagnosis diagnosis, HttpResponseMessage response, string responseContent)
        {
            try
            {
                var errorData = JsonConvert.DeserializeObject<dynamic>(responseContent);
                var error = errorData?.error;

                if (error != null)
                {
                    diagnosis.ErrorCode = error.code?.ToString() ?? "";
                    diagnosis.ErrorMessage = error.message?.ToString() ?? "";
                    diagnosis.ErrorType = error.type?.ToString() ?? "FacebookError";

                    switch (diagnosis.ErrorCode)
                    {
                        case "190": // Invalid access token
                            diagnosis.SuggestedActions.Add("Refresh or regenerate the access token");
                            diagnosis.SuggestedActions.Add("Check token permissions and scopes");
                            diagnosis.UserFriendlyMessage = "Access token is invalid or expired";
                            break;
                        case "100": // Invalid parameter
                            diagnosis.SuggestedActions.Add("Verify the post ID format");
                            diagnosis.SuggestedActions.Add("Check if the post exists and is accessible");
                            diagnosis.UserFriendlyMessage = "Invalid post ID or parameters";
                            break;
                        case "4": // Rate limit
                            diagnosis.IsRetryable = true;
                            diagnosis.RetryAfter = TimeSpan.FromMinutes(5);
                            diagnosis.SuggestedActions.Add("Reduce request frequency");
                            diagnosis.UserFriendlyMessage = "Rate limit exceeded";
                            break;
                        case "200": // Permission denied
                            diagnosis.SuggestedActions.Add("Check token permissions");
                            diagnosis.SuggestedActions.Add("Verify access to the page/post");
                            diagnosis.UserFriendlyMessage = "Permission denied - insufficient access rights";
                            break;
                        default:
                            diagnosis.UserFriendlyMessage = $"Facebook/Instagram API error: {diagnosis.ErrorMessage}";
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse Facebook/Instagram error response");
                diagnosis.Details["parseError"] = ex.Message;
            }

            return diagnosis;
        }

        private AnalyticsErrorDiagnosis DiagnoseYouTubeError(AnalyticsErrorDiagnosis diagnosis, HttpResponseMessage response, string responseContent)
        {
            try
            {
                var errorData = JsonConvert.DeserializeObject<dynamic>(responseContent);
                var error = errorData?.error;

                if (error != null)
                {
                    diagnosis.ErrorCode = error.code?.ToString() ?? "";
                    diagnosis.ErrorMessage = error.message?.ToString() ?? "";
                    diagnosis.ErrorType = "YouTubeError";

                    switch (diagnosis.ErrorCode)
                    {
                        case "403":
                            if (diagnosis.ErrorMessage.Contains("quota"))
                            {
                                diagnosis.SuggestedActions.Add("Wait for quota reset (daily)");
                                diagnosis.SuggestedActions.Add("Consider upgrading API quota");
                                diagnosis.UserFriendlyMessage = "YouTube API quota exceeded";
                                diagnosis.IsRetryable = true;
                                diagnosis.RetryAfter = TimeSpan.FromHours(1);
                            }
                            else
                            {
                                diagnosis.SuggestedActions.Add("Check API key permissions");
                                diagnosis.UserFriendlyMessage = "Access forbidden - check API key";
                            }
                            break;
                        case "400":
                            diagnosis.SuggestedActions.Add("Verify video ID format");
                            diagnosis.SuggestedActions.Add("Check if video exists and is public");
                            diagnosis.UserFriendlyMessage = "Invalid video ID or request parameters";
                            break;
                        case "404":
                            diagnosis.SuggestedActions.Add("Verify the video ID");
                            diagnosis.SuggestedActions.Add("Check if video is still available");
                            diagnosis.UserFriendlyMessage = "Video not found";
                            break;
                        default:
                            diagnosis.UserFriendlyMessage = $"YouTube API error: {diagnosis.ErrorMessage}";
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse YouTube error response");
                diagnosis.Details["parseError"] = ex.Message;
            }

            return diagnosis;
        }

        private AnalyticsErrorDiagnosis DiagnoseLinkedInError(AnalyticsErrorDiagnosis diagnosis, HttpResponseMessage response, string responseContent)
        {
            try
            {
                var errorData = JsonConvert.DeserializeObject<dynamic>(responseContent);
                
                diagnosis.ErrorCode = response.StatusCode.ToString();
                diagnosis.ErrorMessage = errorData?.message?.ToString() ?? response.ReasonPhrase ?? "";
                diagnosis.ErrorType = "LinkedInError";

                switch (response.StatusCode)
                {
                    case HttpStatusCode.Unauthorized:
                        diagnosis.SuggestedActions.Add("Refresh access token");
                        diagnosis.SuggestedActions.Add("Check token scopes (r_organization_social, r_ugc_post)");
                        diagnosis.UserFriendlyMessage = "LinkedIn access token is invalid or expired";
                        break;
                    case HttpStatusCode.Forbidden:
                        diagnosis.SuggestedActions.Add("Verify organization access permissions");
                        diagnosis.SuggestedActions.Add("Check if user has admin rights to the organization");
                        diagnosis.UserFriendlyMessage = "Access denied - insufficient permissions";
                        break;
                    case HttpStatusCode.NotFound:
                        diagnosis.SuggestedActions.Add("Verify the share/post URN format");
                        diagnosis.SuggestedActions.Add("Check if the post still exists");
                        diagnosis.UserFriendlyMessage = "LinkedIn post not found";
                        break;
                    case HttpStatusCode.TooManyRequests:
                        diagnosis.IsRetryable = true;
                        diagnosis.RetryAfter = TimeSpan.FromMinutes(10);
                        diagnosis.SuggestedActions.Add("Reduce request frequency");
                        diagnosis.UserFriendlyMessage = "LinkedIn rate limit exceeded";
                        break;
                    default:
                        diagnosis.UserFriendlyMessage = $"LinkedIn API error: {diagnosis.ErrorMessage}";
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse LinkedIn error response");
                diagnosis.Details["parseError"] = ex.Message;
            }

            return diagnosis;
        }

        private AnalyticsErrorDiagnosis DiagnosePinterestError(AnalyticsErrorDiagnosis diagnosis, HttpResponseMessage response, string responseContent)
        {
            try
            {
                var errorData = JsonConvert.DeserializeObject<dynamic>(responseContent);
                
                diagnosis.ErrorCode = response.StatusCode.ToString();
                diagnosis.ErrorMessage = errorData?.message?.ToString() ?? response.ReasonPhrase ?? "";
                diagnosis.ErrorType = "PinterestError";

                switch (response.StatusCode)
                {
                    case HttpStatusCode.Unauthorized:
                        diagnosis.SuggestedActions.Add("Check Pinterest access token");
                        diagnosis.SuggestedActions.Add("Verify token scopes");
                        diagnosis.UserFriendlyMessage = "Pinterest access token is invalid";
                        break;
                    case HttpStatusCode.NotFound:
                        diagnosis.SuggestedActions.Add("Verify pin ID");
                        diagnosis.SuggestedActions.Add("Check if pin is still available");
                        diagnosis.UserFriendlyMessage = "Pinterest pin not found";
                        break;
                    case HttpStatusCode.TooManyRequests:
                        diagnosis.IsRetryable = true;
                        diagnosis.RetryAfter = TimeSpan.FromMinutes(15);
                        diagnosis.SuggestedActions.Add("Reduce request frequency");
                        diagnosis.UserFriendlyMessage = "Pinterest rate limit exceeded";
                        break;
                    default:
                        diagnosis.UserFriendlyMessage = $"Pinterest API error: {diagnosis.ErrorMessage}";
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse Pinterest error response");
                diagnosis.Details["parseError"] = ex.Message;
            }

            return diagnosis;
        }

        private AnalyticsErrorDiagnosis DiagnoseGenericError(AnalyticsErrorDiagnosis diagnosis, HttpResponseMessage response, string responseContent)
        {
            diagnosis.ErrorCode = response.StatusCode.ToString();
            diagnosis.ErrorMessage = response.ReasonPhrase ?? "Unknown error";
            diagnosis.ErrorType = "HttpError";
            diagnosis.UserFriendlyMessage = $"API request failed with status {response.StatusCode}";

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                diagnosis.IsRetryable = true;
                diagnosis.RetryAfter = TimeSpan.FromMinutes(5);
            }

            return diagnosis;
        }

        public string GetUserFriendlyErrorMessage(AnalyticsErrorDiagnosis diagnosis)
        {
            if (!string.IsNullOrEmpty(diagnosis.UserFriendlyMessage))
            {
                return diagnosis.UserFriendlyMessage;
            }

            return diagnosis.ErrorType switch
            {
                "Exception" => "An unexpected error occurred while fetching analytics",
                "Timeout" => "The request timed out - please try again",
                "HttpRequestException" => "Network error occurred while contacting the API",
                _ => $"Error fetching {diagnosis.Platform} analytics: {diagnosis.ErrorMessage}"
            };
        }

        public bool IsRetryableError(AnalyticsErrorDiagnosis diagnosis)
        {
            return diagnosis.IsRetryable || 
                   diagnosis.ErrorCode == "4" || // Facebook rate limit
                   diagnosis.HttpStatusCode == HttpStatusCode.TooManyRequests ||
                   diagnosis.HttpStatusCode == HttpStatusCode.InternalServerError ||
                   diagnosis.HttpStatusCode == HttpStatusCode.BadGateway ||
                   diagnosis.HttpStatusCode == HttpStatusCode.ServiceUnavailable ||
                   diagnosis.HttpStatusCode == HttpStatusCode.GatewayTimeout;
        }

        public TimeSpan? GetRetryDelay(AnalyticsErrorDiagnosis diagnosis)
        {
            if (diagnosis.RetryAfter.HasValue)
            {
                return diagnosis.RetryAfter.Value;
            }

            return diagnosis.HttpStatusCode switch
            {
                HttpStatusCode.TooManyRequests => TimeSpan.FromMinutes(5),
                HttpStatusCode.InternalServerError => TimeSpan.FromSeconds(30),
                HttpStatusCode.BadGateway => TimeSpan.FromSeconds(30),
                HttpStatusCode.ServiceUnavailable => TimeSpan.FromMinutes(2),
                HttpStatusCode.GatewayTimeout => TimeSpan.FromSeconds(30),
                _ => null
            };
        }

        private static bool IsRetryableHttpException(HttpRequestException ex)
        {
            return ex.Message.Contains("timeout") ||
                   ex.Message.Contains("429") ||
                   ex.Message.Contains("500") ||
                   ex.Message.Contains("502") ||
                   ex.Message.Contains("503") ||
                   ex.Message.Contains("504");
        }
    }
}
