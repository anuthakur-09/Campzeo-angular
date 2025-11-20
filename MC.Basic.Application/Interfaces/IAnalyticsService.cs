using MC.Basic.Application.Models.Analytics;
using MC.Basic.Application.Models.DataModel;

namespace MC.Basic.Application.Interfaces
{
    public interface IAnalyticsService
    {
        Task<ApiResponse<FacebookPostAnalyticsDto>> GetFacebookPostAnalytics(string accessToken, string postId);
        Task<ApiResponse<InstagramPostAnalyticsDto>> GetInstagramPostAnalytics(string accessToken, string mediaId);
        Task<ApiResponse<LinkedInPostAnalyticsDto>> GetLinkedInPostAnalytics(string accessToken, string postUrn);
        Task<ApiResponse<PinterestPostAnalyticsDto>> GetPinterestPostAnalytics(string accessToken, string pinId);
        Task<ApiResponse<YouTubeVideoAnalyticsDto>> GetYouTubeVideoAnalytics(string apiKey, string videoId);
        
       
        Task<ApiResponse<FacebookInsightsDto>> GetFacebookPostInsights(string accessToken, string postId);
        Task<ApiResponse<InstagramInsightsDto>> GetInstagramPostInsights(string accessToken, string mediaId);
        
     
        Task<List<PlatformAnalyticsResult>> GetAllPostAnalytics(long organisationId);
    }
}
