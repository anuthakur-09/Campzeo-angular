using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Hubs;
using MC.Basic.Application.Models.Organisation;
using MC.Basic.Domains.Entities;
using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Persistance;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace MC.Basic.API.Controllers;
[Route("api/[controller]")]
[ApiController]
public class OrganisationController : ControllerBase
{
    private readonly IApplicationService _applicationService;
    private readonly IAuthenticationService _authenticationService;
    private readonly BasicDbContext _context;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly NotificationService _notificationService;
    public OrganisationController(IApplicationService applicationService, BasicDbContext context, IHubContext<NotificationHub> hubContext, NotificationService notificationService)
    {
        _applicationService = applicationService;
        _context = context;
        _hubContext = hubContext;
        _notificationService = notificationService;
    }

    [HttpPost("CreateOrganisation")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CreateOrganisation(ApiRequest<OrganisationCreateDto> request)
    {
        try
        {
            var response = await _applicationService.CreateOrganisation(request);
            var statusMessage = "New user registered";
            var success = true;     
            int? campaignId = null;  
            string? platform = null;

            await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
            {
                message = statusMessage
            });

            //await _notificationService.SaveNotificationAsync(statusMessage, success, campaignId, platform);

            Log.Information("Organization created successfully for organizationName: {OrganizationName} at {Time}", request.Data.Name, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Organization creation failed for organizationName: {OrganizationName}, error: {Exception} at {Time}", DateTime.Now);
            return BadRequest(ex.Message);
        }
    }

    //[HttpPut("UpdateOrganisation/{id}")]
    //public IActionResult UpdateOrganisation(long id, [FromBody] OrganisationUpdateDto request)
    //{
    //    if (request == null)
    //        return BadRequest("Organisation data is null.");

    //    var organisation = _context.Organizations.Find(id);
    //    if (organisation == null)
    //        return NotFound("Organisation not found.");

    //    organisation.Name = request.Name;
    //    organisation.OwnerName = request.OwnerName;
    //    organisation.Phone = request.Phone;
    //    organisation.Email = request.Email;
    //    organisation.Address = request.Address;
    //    organisation.City = request.City;
    //    organisation.State = request.State;
    //    organisation.Country = request.Country;
    //    organisation.PostalCode = request.PostalCode;
    //    _context.SaveChanges();
    //    return Ok(organisation);create
    //}

    [HttpPost("ApproveOrganisation")]
    [Authorize]
    [AdminOnly]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> ApproveOrganisation(ApiRequest<long> request)
    {
        try
        {
            var origin = "https://campzeo.com";

            var requestOrigin = Request.Headers["Origin"].ToString();
            if (!string.IsNullOrEmpty(requestOrigin) && requestOrigin.Contains("localhost"))
            {
                origin = "http://localhost:4200";
            }
            var response = await _applicationService.ApproveOrganisation(request,origin);
            Log.Information("Approved organization by organisationId: {OrganizationId} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error in approving organization by organisationId: {OrganizationId}, error at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }


    [HttpPost("GetOrganisation")]
    [Authorize]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetOrganisation(ApiRequest<FilteredList> request)
    {
        try
        {
            var response = await _applicationService.GetOrganisation(request);
            Log.Information("Organization fetched successfully for organizationid: {OrganisationId} at {Time}",request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error in fetching Organization for organizationid: {OrganisationId}, error: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("SuspendOrRecoverOrganisation")]
    [Authorize]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> SuspendOrRecoverOrganisation([FromBody] ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.SuspendOrRecoverOrganisation(request);
            await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
            {
                message = "User Suspended"
            });
            Log.Information("Organisation suspended/recoverd successfully for organisationId: {OrganisationId} at {time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Organisation was failed to suspended/recoverd for organisationId: {OrganisationId}, error: {Exception} at {time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }
    //ToDO
    //[HttpPost("SelectOrganisation")]
    //[AdminOnly]
    //[EnableCors("CorsPolicy")]
    //public async Task<IActionResult> SelectOrganisation(ApiRequest<long> request)
    //{
    //    try
    //    {
    //        var response = await _authenticationService.updateJwtToken(request);
    //        return Ok(response);
    //    }
    //    catch(Exception ex)
    //    {
    //        return BadRequest(ex);
    //    }
    //}

    [HttpPost("GetOrgenisationById")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetOrgenisationById([FromBody] ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetOrgenisationById(request);
            Log.Information("Organisation Fetched successfully for organisationId: {OrganisationId} at {time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Failed to fetch Organisation for organisationId: {OrganisationId}, error: {Exception} at {time}", request.Data,ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("GetOrganisationByOrganisationId")]
    [Authorize]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetOrganisationByOrganisationId([FromBody] ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetOrganisationByOrganisationId(request);
            Log.Information("Organisation suspended/recoverd successfully for organisationId: {OrganisationId} at {time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Failed to fetch organization for organisationId: {OrganisationId}, error: {Exception} at {time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }
    [HttpPost("GetPlatforms")]
    [Authorize]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetPlatforms([FromBody] ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetPlatforms(request);
            Log.Information("Platforms fetched successfully at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error fetching platforms: {Exception} at {Time}",ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }
    [HttpPost("GetPlatformForOrganisation")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetPlatformForOrganisation([FromBody] ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetPlatformsForOrganisation(request);
            Log.Information("Platform fetched for organization by id: {OrganisationId} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error fetching platforms by organizationId: {OrganisationId}, error: {Exception} at {Time}",request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpPost("AssginPlatformForOrganisation")]
    [Authorize]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> AssginPlatformForOrganisation([FromBody] ApiRequest<OrganisationPlatformRequest> request)
    {
        try
        {
            var response = await _applicationService.AssginPlatformForOrganisation(request);
            Log.Information("Platform assigned for organizationId: {OrganisationId} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error assigning platform for organizationId: {OrganizationId}, error: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }


    [HttpPost("RejectOrganisation")]
    [Authorize]
    [AdminOnly]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> RejectOrganisation([FromBody] RejectOrganisationRequest request)
    {
        try
        {
            var response = await _applicationService.RejectOrganisation(request.OrganisationId, request.Reason);
            Log.Information("Organisation rejected successfully for organisationId: {OrganisationId} at {Time}", request.OrganisationId, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error rejecting organisation for organisationId: {OrganisationId}, error: {Exception} at {Time}", request.OrganisationId, ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }


    [HttpGet("{pinCode}")]
    public async Task<IActionResult> GetLocation(string pinCode)
    {
        try
        {
            string url = $"https://api.postalpincode.in/pincode/{pinCode}";

            using (HttpClient client = new HttpClient())
            {
                var response = await client.GetStringAsync(url);
                var data = Newtonsoft.Json.Linq.JArray.Parse(response);

                if (data[0]["Status"].ToString() == "Success")
                {
                    var postOffice = data[0]["PostOffice"][0];
                    string city = postOffice["District"]?.ToString();
                    string state = postOffice["State"]?.ToString();
                    string country = postOffice["Country"]?.ToString();

                    Log.Information("Location fetched successfully for pincode: {Pincode} at {Time}", pinCode, DateTime.Now);
                    return Ok(new { City = city, State = state, Country = country });
                }
                else
                {
                    return NotFound(new { Error = "Invalid PIN code." });
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Error getting location by pincode: {Pincode}, error: {Exception} at {time}", pinCode, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }

    [HttpGet("autocomplete")]
    public async Task<IActionResult> GetOrganisationAutoComplete(string searchText)
  {
        var response = await _applicationService.GetOrganisationAutoComplete(searchText);

        if (!response.IsSuccess)
            return BadRequest(response.Message);

        return Ok(response);
    }

}
