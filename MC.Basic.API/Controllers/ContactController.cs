using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace MC.Basic.API.Controllers;

[Route("api/[controller]")]
[Authorize]
[ApiController]
public class ContactController  : ControllerBase
{
    private readonly IApplicationService _applicationService;
    private readonly ILogger<ContactController> _logger;
    public ContactController(IApplicationService applicationService, ILogger<ContactController> logger)
    {
        _applicationService = applicationService;
        _logger = logger;
    }
    [HttpPost("CreateContact")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> CreateContact(ApiRequest<Contact> request)
    {
        try
        {
            var response = await _applicationService.CreateContact(request);
            Log.Information("User {UserName} created at {Time}", request?.Data?.ContactName, DateTime.Now);
            return Ok(response);
        }
        catch(Exception ex)
        {
            Log.Error("Error creating user: {UserName}, error: {Exception} at {Time}", request?.Data?.ContactName, ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }


    [HttpPost("GetContacts")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetContact(ApiRequest<Contact> request)
    {
        try
        {
            var response = await _applicationService.GetContacts(request);
            Log.Information("Contacts fetched successfully at {Time}", DateTime.Now);
            return Ok(response);
        }
        catch(Exception ex)
        {
            Log.Error("Error fetching contacts: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    } 
    [HttpPost("GetContact")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> GetContact(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.GetContactById(request);
            Log.Information("Contact fetched by id: {Id} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch(Exception ex)
        {
            Log.Error("Error fetching in contact by id: {Id}, error: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex);
        }
    }
    [HttpPost("ImportContact")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> ImportContact([FromForm]ApiRequest<IFormFile> request)
    {
        try
        {
                var response = await _applicationService.ImportContact(request);
            Log.Information("Contacts imported successfully at {Time}", DateTime.Now);
                return Ok(response);
        }
        catch(Exception ex)
        {
            Log.Error("Error importing contacts: {Exception} at {Time}", ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }
    [HttpPost("DeleteContactById")]
    [EnableCors("CorsPolicy")]
    public async Task<IActionResult> DeleteContactById(ApiRequest<long> request)
    {
        try
        {
            var response = await _applicationService.DeleteContactById(request);
            Log.Information("Contacts Deleted successfully by contactId: {ContactId} at {Time}", request.Data, DateTime.Now);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Log.Error("Error in deleting contact by contactId: {ContactId}, error: {Exception} at {Time}", request.Data, ex.Message, DateTime.Now);
            return BadRequest(ex.Message);
        }
    }

}
