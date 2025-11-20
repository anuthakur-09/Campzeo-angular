
using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.Calender;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Post;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.Globalization;

namespace MC.Basic.API.Controllers;

[Route("api/[controller]")]
[Authorize]
[ApiController]
public class CampaignController : ControllerBase
{
    private readonly IApplicationService _applicationService;
    public CampaignController(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }
    [HttpPost("CreateCampaign")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CreateCampaign(ApiRequest<Campaign> request)
    {
        try
        {
            var response = await _applicationService.CreateCampaign(request);
            Log.Information("Campaign created successfully: {CampaignName} at {Time}", request.Data?.Name, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Campaign creation failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }

    //[HttpPost("CreateCampaignMessageTemplate")]
    //[EnableCors("CorsPolicy")]
    //public async Task<IActionResult> CreateCampaignMessageTemplate(ApiRequest<List<CampaignPostDto>> request)
    //{
    //    try
    //    {
    //        var response = await _applicationService.CreateCampaignMessageTemplate(request);
    //        return Ok(response);
    //    }
    //    catch (Exception ex)
    //    {
    //        return BadRequest(ex);
    //    }
    //}

    [HttpPost("GetCampaigns")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetCampaign(ApiRequest<FilteredList> request)
    {
        try
        {
            var response = await _applicationService.GetCampaigns(request);
            Log.Information("Fetched campaigns successfully at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Fetching campaigns failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }


    //[HttpPost("GetCampaignTemplates")]
    //[EnableCors("CorsPolicy")]
    //public async Task<IActionResult> GetCampaignTemplates(ApiRequest<long> request)
    //{
    //    try
    //    {
    //        var response = await _applicationService.GetCampaignsTemplates(request);
    //        return Ok(response);
    //    }
    //    catch (Exception ex)
    //    {
    //        return BadRequest(ex);
    //    }
    //}

    [HttpPost("GetCampaignDetails")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetCampaignDetails(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetCampaignById(request);
            Log.Information("Fetched campaign details for ID {Id} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Fetching campaign details failed for ID {Id}: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }


    [HttpPost("GetEventForCampaignPost")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetEventForCampaign(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetEventForCampaignPost(request);
            Log.Information("Fetched events for campaign ID {Id} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Fetching events for campaign ID {Id} failed: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    //[HttpPost("SendBulkMessagetoContacts")]
    //[EnableCors("CorsPolicy")]
    //public async Task<IActionResult> SendBulkMessagetoContacts(ApiRequest<BulkMessageRequest> request)
    //{
    //    try
    //    {
    //        var response = await _applicationService.SendBulkMessagetoContacts(request);
    //        return Ok(response);
    //    }
    //    catch (Exception ex)
    //    {
    //        return BadRequest(ex);
    //    }
    //}

    [HttpPost("CheckEmailLogs")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CheckEmailStatus(ApiRequest<ReportLogRequest> request)
    {
        try
        {
            var response = await _applicationService.GetMailgunReports(request.Data.Email, request.Data.Events);
            Log.Information("Checked email logs for {Email} at {Time}", request.Data.Email, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Checking email logs failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("CheckMessageLogs")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CheckMessageLogs(ApiRequest<ReportLogRequest> request)
    {
        try
        {
            var response = await _applicationService.GetMessageinLogs();
            Log.Information("Checked message logs at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Checking message logs failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("CheckInstagramLogs")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CheckInstagramLogs(ApiRequest<ReportLogRequest> request)
    {
        try
        {
            var response = await _applicationService.GetInstagraminLogs();
            Log.Information("Checked Instagram logs at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Checking Instagram logs failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }
    [HttpPost("CheckSmsLogs")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CheckSmsLogs()
    {
        try
        {
            var response = await _applicationService.GetSmsLogs();
            Log.Information("Checked SMS logs at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Checking SMS logs failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("CheckWhatsappLogs")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CheckWhatsappLogs()
    {
        try
        {
            Log.Information("Checked WhatsApp logs at {Time}", DateTime.Now);
            var response = await _applicationService.GetWhatsappLogs();
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Checking WhatsApp logs failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("CheckRcsLogs")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CheckRcsLogs()
    {
        try
        {
            var response = await _applicationService.GetRcsLogs();
            Log.Information("Checked RCS logs at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Checking RCS logs failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }
    [HttpPost("TestDevloper")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> TestPrompt(ApiRequest<string> request)
    {
        try
        {
            var response = await _applicationService.GetAnswerForQuestion(request);
            Log.Information("Prompt tested successfully at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Test prompt failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }



    [HttpPost("GetScheduledPosts")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetScheduledPosts(ApiRequest<CalenderPostRequest> request)
    {
        try
        {
            var response = await _applicationService.GetScheduledPosts(request);
            Log.Information("Fetched scheduled posts at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Fetching scheduled posts failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("send-campaign-post")]
    public async Task<IActionResult> SendCampaignPost(ApiRequest<CampaignPostRequest> request)
    {
        try
        {
            var response = await _applicationService.SendCampPost(request);
            Log.Information("Sent campaign post for CampaignId {Id} at {Time}", request.Data?.CampaignId, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Sending campaign post failed: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("DeleteCampaign")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> DeleteCampaign(ApiRequest<long> Id)
    {
        try
        {
            var response = await _applicationService.DeleteCampaignById(Id);
            Log.Information("Deleted campaign with ID {Id} at {Time}", Id.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Deleting campaign with ID {Id} failed: {Exception} at {Time}", Id.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }
}
