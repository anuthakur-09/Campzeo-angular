using MC.Basic.Application.Models.Analytics;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net.Http.Headers;

namespace MC.Basic.Infrastructure.Services
{
    public interface ITokenValidationService
    {
        Task<TokenValidationResult> ValidateFacebookToken(string accessToken);
        Task<TokenValidationResult> ValidateInstagramToken(string accessToken);
        Task<TokenValidationResult> ValidateLinkedInToken(string accessToken);
        Task<TokenValidationResult> ValidatePinterestToken(string accessToken);
        Task<TokenValidationResult> ValidateYouTubeApiKey(string apiKey);
        Task<string?> RefreshFacebookToken(string accessToken);
    }

    public class TokenValidationResult
    {
        public bool IsValid { get; set; }
        public bool IsExpired { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public List<string> Scopes { get; set; } = new();
        public List<string> MissingScopes { get; set; } = new();
        public string ErrorMessage { get; set; } = "";
        public string? RefreshedToken { get; set; }
    }

    public class TokenValidationService : ITokenValidationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TokenValidationService> _logger;

        public TokenValidationService(HttpClient httpClient, ILogger<TokenValidationService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<TokenValidationResult> ValidateFacebookToken(string accessToken)
        {
            try
            {
                var url = $"https://graph.facebook.com/v20.0/me?fields=id,name&access_token={accessToken}";
                var debugUrl = $"https://graph.facebook.com/v20.0/debug_token?input_token={accessToken}&access_token={accessToken}";

                // First check if token works
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var error = JsonConvert.DeserializeObject<dynamic>(content);
                    return new TokenValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = error?.error?.message ?? "Token validation failed"
                    };
                }

                // Check token details and expiration
                var debugResponse = await _httpClient.GetAsync(debugUrl);
                var debugContent = await debugResponse.Content.ReadAsStringAsync();

                if (debugResponse.IsSuccessStatusCode)
                {
                    var debugData = JsonConvert.DeserializeObject<dynamic>(debugContent);
                    var tokenData = debugData?.data;

                    var result = new TokenValidationResult
                    {
                        IsValid = tokenData?.is_valid == true,
                        IsExpired = tokenData?.expires_at != null && 
                                   DateTimeOffset.FromUnixTimeSeconds((long)tokenData.expires_at) < DateTimeOffset.UtcNow
                    };

                    if (tokenData?.expires_at != null)
                    {
                        result.ExpiresAt = DateTimeOffset.FromUnixTimeSeconds((long)tokenData.expires_at).DateTime;
                    }

                    if (tokenData?.scopes != null)
                    {
                        result.Scopes = ((Newtonsoft.Json.Linq.JArray)tokenData.scopes).ToObject<List<string>>() ?? new();
                    }

                    // Check for required scopes
                    var requiredScopes = new[] { "pages_read_engagement", "read_insights", "pages_show_list" };
                    result.MissingScopes = requiredScopes.Where(scope => !result.Scopes.Contains(scope)).ToList();

                    return result;
                }

                return new TokenValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating Facebook token");
                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<TokenValidationResult> ValidateInstagramToken(string accessToken)
        {
            try
            {
                // Instagram uses Facebook Graph API
                var url = $"https://graph.facebook.com/v20.0/me/accounts?access_token={accessToken}";
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var error = JsonConvert.DeserializeObject<dynamic>(content);
                    return new TokenValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = error?.error?.message ?? "Instagram token validation failed"
                    };
                }

                // Check for Instagram business accounts
                var data = JsonConvert.DeserializeObject<dynamic>(content);
                var hasInstagramAccess = data?.data != null;

                var result = new TokenValidationResult
                {
                    IsValid = hasInstagramAccess
                };

                if (!hasInstagramAccess)
                {
                    result.ErrorMessage = "No Instagram business accounts found";
                    result.MissingScopes.Add("instagram_basic");
                    result.MissingScopes.Add("instagram_manage_insights");
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating Instagram token");
                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<TokenValidationResult> ValidateLinkedInToken(string accessToken)
        {
            try
            {
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                var url = "https://api.linkedin.com/v2/me";
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var error = JsonConvert.DeserializeObject<dynamic>(content);
                    return new TokenValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = error?.message ?? "LinkedIn token validation failed"
                    };
                }

                // LinkedIn tokens don't have built-in scope checking, so we test specific endpoints
                var orgUrl = "https://api.linkedin.com/v2/organizationAcls?q=roleAssignee";
                var orgResponse = await _httpClient.GetAsync(orgUrl);

                var result = new TokenValidationResult
                {
                    IsValid = true
                };

                if (!orgResponse.IsSuccessStatusCode)
                {
                    result.MissingScopes.Add("r_organization_social");
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating LinkedIn token");
                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<TokenValidationResult> ValidatePinterestToken(string accessToken)
        {
            try
            {
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                var url = "https://api.pinterest.com/v5/user_account";
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var error = JsonConvert.DeserializeObject<dynamic>(content);
                    return new TokenValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = error?.message ?? "Pinterest token validation failed"
                    };
                }

                return new TokenValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating Pinterest token");
                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<TokenValidationResult> ValidateYouTubeApiKey(string apiKey)
        {
            try
            {
                var url = $"https://www.googleapis.com/youtube/v3/channels?part=id&mine=true&key={apiKey}";
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var error = JsonConvert.DeserializeObject<dynamic>(content);
                    return new TokenValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = error?.error?.message ?? "YouTube API key validation failed"
                    };
                }

                return new TokenValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating YouTube API key");
                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<string?> RefreshFacebookToken(string accessToken)
        {
            try
            {
                // For long-lived tokens, Facebook provides a refresh mechanism
                var url = $"https://graph.facebook.com/v20.0/oauth/access_token?grant_type=fb_exchange_token&client_id=YOUR_APP_ID&client_secret=YOUR_APP_SECRET&fb_exchange_token={accessToken}";
                
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var data = JsonConvert.DeserializeObject<dynamic>(content);
                    return data?.access_token;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing Facebook token");
                return null;
            }
        }
    }
}
