using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.PlatformConfiguration;
using MC.Basic.Domains;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace MC.Basic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminPlatformConfigurationController : ControllerBase
    {
        private readonly IApplicationService _applicationService;
        public AdminPlatformConfigurationController(IApplicationService applicationService)
        {
            _applicationService = applicationService;
        }
        [HttpPost("GetPlatformConfiguration")]
        [AdminOnly]
        public async Task<IActionResult> GetPlatformConfiguration(ApiRequest<PlatformType> request)
        {
            try
            {
                var response = await _applicationService.GetPlatformConfiguration(request);
                Log.Information("Platform configuration fetched successfully for {PlatformType} at {Time}", request.Data, DateTime.Now);
                return Ok(response);
            }
            catch(Exception ex)
            {
                Log.Error("Error fetching Platform configurations for {PlatformType}", request.Data, DateTime.Now);
                return BadRequest(ex.Message);
            }
        } 
        
        [HttpPost("UpdatePlatformConfiguration")]
        [AdminOnly]
        public async Task<IActionResult> UpdatePlatformConfiguration(ApiRequest<PlatformConfigurationDto> request)
        {
            try
            {
                var response = await _applicationService.UpdatePlatformConfiguration(request);
                Log.Information("Updated platform configuration for {PlatformType} at {Time}", request?.Data?.Id, DateTime.Now);
                return Ok(response);
            }
            catch(Exception ex)
            {
                Log.Error("Error in updating platform configuration for {PlatformType}: {Error} at {Time}", request?.Data?.Id, ex.Message, DateTime.Now);
                return BadRequest(ex.Message);
            }
        }
    }
}
