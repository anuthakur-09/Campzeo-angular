using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MC.Basic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LogsController : ControllerBase
    {
        private readonly IApplicationService _applicationService;
        public LogsController(IApplicationService applicationService)
        {
            _applicationService = applicationService;
        }

        [HttpPost("GetLogs")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetLogs(ApiRequest<LogsFilterDro> request)
        {
            try
            {
                var result = await _applicationService.GetAllLogs(request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
