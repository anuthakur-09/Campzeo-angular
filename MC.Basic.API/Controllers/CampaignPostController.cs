using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Post;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace MC.Basic.API.Controllers;

[Route("api/[controller]")]
[Authorize]
[ApiController]
public class CampaignPostController  : ControllerBase
{
    private readonly IApplicationService _applicationService;
    public CampaignPostController(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }
    [HttpPost("CreateCampaignPost")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CreateCampaignPost(ApiRequest<CampaignPost> request)
    {
        try
        {
            if (request.Data != null && request.Data.ScheduledPostTime != null)
            {
                if (request.Data.ScheduledPostTime?.Kind != DateTimeKind.Utc)
                {
                    request.Data.ScheduledPostTime = DateTime.SpecifyKind(request.Data.ScheduledPostTime.Value, DateTimeKind.Utc);
                }
            }

            var response = await _applicationService.CreateCampaignPost(request);
            Log.Information("CreateCampaignPost succeeded for campaign ID: {Id} at {Time}", request?.Data?.CampaignId, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error occurred in CreateCampaignPost: {Exeption} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }


    [HttpPost("CreateCampaignPostFromCampain")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CreateCampaignPostFromCampain(long campainId, ApiRequest<MC.Basic.Domains.Entities.CampaignPost> request)
    {
        try
        {
            var response = await _applicationService.CreateCampaignPostFromCampain( campainId, request);
            Log.Information("CreateCampaignPostFromCampain succeeded for campaignId: {CampainId} at {Time}", campainId, DateTime.Now);

            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error occurred in CreateCampaignPostFromCampain: {Exeption} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }


    [HttpPost("GetCampaignPosts")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetCampaignPost(ApiRequest<MC.Basic.Domains.Entities.CampaignPost> request)
    {
        try
        {
            var response = await _applicationService.GetCampaignPosts(request);
            Log.Information("Campaign posts fetched successfully at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch(Exception ex)
        {
            Log.Error("Error fetching campaign posts: {Exeption} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }



    [HttpPost("GetCampaignPostsByCampaignId")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetCampaignPostDetails(ApiRequest<FilteredList> request)
    {
        try
        {
            var response = await _applicationService.GetCampaignPostsByCampaignId(request);

            if (response?.Data?.List != null)
            {
                TimeZoneInfo localTimeZone = TimeZoneInfo.Local; 

                foreach (var item in response.Data.List)
                {
                    DateTime utcDateTime = (DateTime)item.ScheduledPostTime;

                    if (utcDateTime.Kind != DateTimeKind.Utc)
                    {
                        utcDateTime = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
                    }

                    DateTime localTime = TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, localTimeZone);

                    item.ScheduledPostTime = localTime;
                }
            }
            Log.Information("Campaign posts fetched by CampaignId at {Time}", DateTime.Now);

            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error fetching campaign posts by campaignId: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }


    [HttpPost("GetCampaignPostDetails")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetCampaignPostDetails(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetCampaignPostById(request);
            Log.Information("Campaign post details fetched by postId: {PostID} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error fetching in post details for postId {Id}: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(new ApiResponse<string> { IsSuccess = false, Message = ex.Message });
        }
    }

    [HttpPost("GetPostById")]
    public async Task<IActionResult> GetPostById(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetPostById(request);
            Log.Information("Post feched by postId: {PostId} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error feching post: {Exception} for postId: {PostId} at {Time}", ex.Message, request.Data, DateTime.Now);
            return BadRequest(new ApiResponse<string> { IsSuccess = false, Message = ex.Message });
        }
    }

    [HttpPost("DeleteCampaignPost")]
    public async Task<IActionResult> DeleteCampaignPost(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.DeleteCampaignPostById(request);
            Log.Information("Campaign post deleted successfully for PostId: {PostId} at {time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch(Exception ex)
        {
            Log.Error("Error deleting in campaign post for postId: {PostId}, error: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(new ApiResponse<string> { IsSuccess = false, Message = ex.Message });
        }
    }

    [HttpPost("UpdateCampaignPost")]
    public async Task<IActionResult> UpdateCampaignPost(ApiRequest<CampaignPost> request)
    {
        try
        {
            if (request.Data != null && request.Data.ScheduledPostTime != null)
            {
                if (request.Data.ScheduledPostTime?.Kind != DateTimeKind.Utc)
                {
                    request.Data.ScheduledPostTime = request.Data.ScheduledPostTime.Value.ToUniversalTime();
                }
            }

            var response = await _applicationService.UpdateCampaignPost(request);
            Log.Information("Campaign post updated successfully for PostId: {PostId} at {time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error updating campaign post for postId: {PostId}, error: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(new ApiResponse<string>
            {
                IsSuccess = false,
                Message = ex.Message
            });
        }
    }

}
