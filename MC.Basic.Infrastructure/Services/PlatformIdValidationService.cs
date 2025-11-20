using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace MC.Basic.Infrastructure.Services
{
    public interface IPlatformIdValidationService
    {
        IdValidationResult ValidateFacebookPostId(string postId);
        IdValidationResult ValidateInstagramMediaId(string mediaId);
        IdValidationResult ValidateLinkedInUrn(string urn);
        IdValidationResult ValidatePinterestPinId(string pinId);
        IdValidationResult ValidateYouTubeVideoId(string videoId);
        string? ExtractFacebookPostIdFromUrl(string url);
        string? ExtractInstagramMediaIdFromUrl(string url);
        string? ExtractYouTubeVideoIdFromUrl(string url);
        string? ConvertLinkedInUrlToUrn(string url);
        string? ExtractPinterestPinIdFromUrl(string url);
    }

    public class IdValidationResult
    {
        public bool IsValid { get; set; }
        public string? ValidatedId { get; set; }
        public string? ConvertedId { get; set; }
        public string ErrorMessage { get; set; } = "";
        public string Platform { get; set; } = "";
        public Dictionary<string, string> Metadata { get; set; } = new();
    }

    public class PlatformIdValidationService : IPlatformIdValidationService
    {
        private readonly ILogger<PlatformIdValidationService> _logger;

        public PlatformIdValidationService(ILogger<PlatformIdValidationService> logger)
        {
            _logger = logger;
        }

        public IdValidationResult ValidateFacebookPostId(string postId)
        {
            try
            {
                // Facebook post IDs can be in several formats:
                // 1. {page-id}_{post-id} (e.g., "123456789_987654321")
                // 2. Just the post ID (e.g., "987654321")
                // 3. Full URL (extract ID from it)

                if (string.IsNullOrWhiteSpace(postId))
                {
                    return new IdValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Facebook post ID cannot be empty",
                        Platform = "Facebook"
                    };
                }

                // Try to extract from URL first
                var extractedId = ExtractFacebookPostIdFromUrl(postId);
                if (extractedId != null)
                {
                    postId = extractedId;
                }

                // Validate format: should be numeric or page_post format
                var pagePostPattern = @"^\d+_\d+$";
                var numericPattern = @"^\d+$";

                if (Regex.IsMatch(postId, pagePostPattern) || Regex.IsMatch(postId, numericPattern))
                {
                    return new IdValidationResult
                    {
                        IsValid = true,
                        ValidatedId = postId,
                        Platform = "Facebook",
                        Metadata = new Dictionary<string, string>
                        {
                            ["format"] = postId.Contains('_') ? "page_post" : "numeric",
                            ["original"] = postId
                        }
                    };
                }

                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid Facebook post ID format. Expected numeric or page_post format.",
                    Platform = "Facebook"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating Facebook post ID: {PostId}", postId);
                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message,
                    Platform = "Facebook"
                };
            }
        }

        public IdValidationResult ValidateInstagramMediaId(string mediaId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(mediaId))
                {
                    return new IdValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Instagram media ID cannot be empty",
                        Platform = "Instagram"
                    };
                }

                // Try to extract from URL first
                var extractedId = ExtractInstagramMediaIdFromUrl(mediaId);
                if (extractedId != null)
                {
                    mediaId = extractedId;
                }

                // Instagram media IDs are typically long numeric strings
                var pattern = @"^\d{10,}$";

                if (Regex.IsMatch(mediaId, pattern))
                {
                    return new IdValidationResult
                    {
                        IsValid = true,
                        ValidatedId = mediaId,
                        Platform = "Instagram"
                    };
                }

                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid Instagram media ID format. Expected long numeric string.",
                    Platform = "Instagram"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating Instagram media ID: {MediaId}", mediaId);
                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message,
                    Platform = "Instagram"
                };
            }
        }

        public IdValidationResult ValidateLinkedInUrn(string urn)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(urn))
                {
                    return new IdValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "LinkedIn URN cannot be empty",
                        Platform = "LinkedIn"
                    };
                }

                // Try to convert from URL first
                var convertedUrn = ConvertLinkedInUrlToUrn(urn);
                if (convertedUrn != null)
                {
                    urn = convertedUrn;
                }

                // LinkedIn URNs follow specific patterns:
                // urn:li:share:1234567890
                // urn:li:activity:1234567890
                // urn:li:organization:1234567890
                var urnPattern = @"^urn:li:(share|activity|organization):\d+$";

                if (Regex.IsMatch(urn, urnPattern))
                {
                    var match = Regex.Match(urn, @"^urn:li:(\w+):(\d+)$");
                    return new IdValidationResult
                    {
                        IsValid = true,
                        ValidatedId = urn,
                        Platform = "LinkedIn",
                        Metadata = new Dictionary<string, string>
                        {
                            ["type"] = match.Groups[1].Value,
                            ["id"] = match.Groups[2].Value
                        }
                    };
                }

                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid LinkedIn URN format. Expected urn:li:type:id format.",
                    Platform = "LinkedIn"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating LinkedIn URN: {Urn}", urn);
                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message,
                    Platform = "LinkedIn"
                };
            }
        }

        public IdValidationResult ValidatePinterestPinId(string pinId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(pinId))
                {
                    return new IdValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Pinterest pin ID cannot be empty",
                        Platform = "Pinterest"
                    };
                }

                // Try to extract from URL first
                var extractedId = ExtractPinterestPinIdFromUrl(pinId);
                if (extractedId != null)
                {
                    pinId = extractedId;
                }

                // Pinterest pin IDs are typically long numeric strings
                var pattern = @"^\d{10,}$";

                if (Regex.IsMatch(pinId, pattern))
                {
                    return new IdValidationResult
                    {
                        IsValid = true,
                        ValidatedId = pinId,
                        Platform = "Pinterest"
                    };
                }

                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid Pinterest pin ID format. Expected long numeric string.",
                    Platform = "Pinterest"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating Pinterest pin ID: {PinId}", pinId);
                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message,
                    Platform = "Pinterest"
                };
            }
        }

        public IdValidationResult ValidateYouTubeVideoId(string videoId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(videoId))
                {
                    return new IdValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "YouTube video ID cannot be empty",
                        Platform = "YouTube"
                    };
                }

                // Try to extract from URL first
                var extractedId = ExtractYouTubeVideoIdFromUrl(videoId);
                if (extractedId != null)
                {
                    videoId = extractedId;
                }

                // YouTube video IDs are 11 characters long, alphanumeric with dashes and underscores
                var pattern = @"^[a-zA-Z0-9_-]{11}$";

                if (Regex.IsMatch(videoId, pattern))
                {
                    return new IdValidationResult
                    {
                        IsValid = true,
                        ValidatedId = videoId,
                        Platform = "YouTube"
                    };
                }

                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid YouTube video ID format. Expected 11-character alphanumeric string.",
                    Platform = "YouTube"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating YouTube video ID: {VideoId}", videoId);
                return new IdValidationResult
                {
                    IsValid = false,
                    ErrorMessage = ex.Message,
                    Platform = "YouTube"
                };
            }
        }

        public string? ExtractFacebookPostIdFromUrl(string url)
        {
            try
            {
                // Facebook post URLs can be:
                // https://www.facebook.com/page/posts/123456789
                // https://www.facebook.com/123456789/posts/987654321
                // https://facebook.com/permalink.php?story_fbid=123&id=456

                var patterns = new[]
                {
                    @"facebook\.com/[\w.-]+/posts/(\d+)",
                    @"facebook\.com/(\d+)/posts/(\d+)",
                    @"story_fbid=(\d+).*?id=(\d+)",
                    @"facebook\.com/photo\.php\?fbid=(\d+)"
                };

                foreach (var pattern in patterns)
                {
                    var match = Regex.Match(url, pattern, RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        if (match.Groups.Count == 2)
                        {
                            return match.Groups[1].Value;
                        }
                        else if (match.Groups.Count == 3)
                        {
                            return $"{match.Groups[2].Value}_{match.Groups[1].Value}";
                        }
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        public string? ExtractInstagramMediaIdFromUrl(string url)
        {
            try
            {
                // Instagram URLs: https://www.instagram.com/p/SHORTCODE/
                var match = Regex.Match(url, @"instagram\.com/p/([A-Za-z0-9_-]+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    // Note: This returns the shortcode, not the media ID
                    // You would need to convert shortcode to media ID using Instagram API
                    return match.Groups[1].Value;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        public string? ExtractYouTubeVideoIdFromUrl(string url)
        {
            try
            {
                var patterns = new[]
                {
                    @"youtube\.com/watch\?v=([a-zA-Z0-9_-]{11})",
                    @"youtu\.be/([a-zA-Z0-9_-]{11})",
                    @"youtube\.com/embed/([a-zA-Z0-9_-]{11})"
                };

                foreach (var pattern in patterns)
                {
                    var match = Regex.Match(url, pattern, RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        return match.Groups[1].Value;
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        public string? ConvertLinkedInUrlToUrn(string url)
        {
            try
            {
                // LinkedIn URLs can be complex, this is a basic implementation
                var match = Regex.Match(url, @"linkedin\.com/feed/update/urn:li:activity:(\d+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    return $"urn:li:activity:{match.Groups[1].Value}";
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        public string? ExtractPinterestPinIdFromUrl(string url)
        {
            try
            {
                var match = Regex.Match(url, @"pinterest\.com/pin/(\d+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}
