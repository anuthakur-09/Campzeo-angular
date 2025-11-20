using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.Authentication;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Mail;
using MC.Basic.Application.Models.Organisation;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace MC.Basic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly IApplicationService _service;
        private readonly ILogger<AccountController> _logger;
        public AccountController(IAuthenticationService authenticationService,IApplicationService service, ILogger<AccountController> logger)
        {
            _service = service;
            _authenticationService = authenticationService;
            _logger = logger;
        }
        [HttpPost("Login")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> LoginUser(LoginRequest request)
        {
            try
            {
                var loginUserResponse = await _authenticationService.AuthenticateUser(request.Email, request.Password);
                Log.Information("User {UserEmail} logged in at {Time}", request.Email, DateTime.Now);
                return Ok(loginUserResponse);
            }
            catch(Exception ex)
            {
                Log.Error("Error during log in {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex);
            }

        }
        [HttpGet("LogInAsOrgenisation")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> LogInAsOrgenisation(int Id)
        {
            try
            {
                var loginUserResponse = await _authenticationService.LogInAsOrgenisation(Id);
                Log.Information("Log in as organisation successful for {Id} at {time}", Id, DateTime.Now);
                return Ok(loginUserResponse);
            }
            catch (Exception ex)
            {
                Log.Error("Log in as organisation failed: {Exception} at {time}", ex.Message, DateTime.Now);
                return BadRequest(ex);
            }

        }

        [HttpPost("SendMailToResetPassword/{email}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> SendMailToResetPassword(string email)
        {
            try
            {
                var response = await _authenticationService.SendResetTokenToUser(email);
                Log.Information("Password reset request sent for {Email} at {Time}", email, DateTime.Now);
                return Ok(response);
            }
            catch(Exception ex)
            {
                Log.Error("Password reset request failed: {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex);
            }
        }

        [HttpPost("ResetPassword")]
        [EnableCors]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto request)
        {
            try
            {
                var response = await _authenticationService.ResetUserPassword(request);
                Log.Information("Password reset successful at {Time}",  DateTime.Now);
                return Ok(response);
            }
            catch(Exception ex)
            {
                Log.Error("Password reset failed {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("ValidateToken")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> ValidateToken([FromForm] string token)
        {
            try
            {
                var loginUserResponse = await _authenticationService.ValidateToken(token);
                Log.Information("Token validated successfully at {Time}", DateTime.Now);
                return Ok(loginUserResponse);
            }
            catch(Exception ex)
            {
                Log.Error("Token validation failed: {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex);
            }
        }

        [HttpPost("UpdateUser")]
        [Authorize]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> CreateAdminUser(ApiRequest<User> request)
        {
            try
            {
                var loginUserResponse = await _service.UpdateUser(request);
                Log.Information("User updated successfully for {Email} at {Time}", request.Data?.Email, DateTime.Now);
                return Ok(loginUserResponse);
            }
            catch(Exception ex)
            {
                Log.Error("User update failed: {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex);
            }
        }   
        
        [HttpPost("UpdatePassword")]
        [Authorize]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> UpdatePassword(ApiRequest<UpdatePasswordRequest> request)
        {
            try
            {
                var loginUserResponse = await _authenticationService.UpdateUserPassword(request);
                Log.Information("Password update successful for {UserId} at {Time}", request?.Data?.UserId, DateTime.Now);
                return Ok(loginUserResponse);
            }
            catch(Exception ex)
            {
                Log.Error("Password update failed for {UserId}: {Exception} at {Time}", request.Data?.UserId, ex.Message, DateTime.Now);
                return BadRequest(ex);
            }
        }   

        [HttpPost("CreateAdminUser")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> CreateAdminUser(string firstName, string lastName, string email, string password)
        {
            try
            {
                var user = await _authenticationService.CreateAdminUser(firstName, lastName, email, password);

                if (user == null || user.Id == 0)
                {
                    Log.Warning("Attempted to create an admin user but user already exists for {Email} at {Time}", email, DateTime.Now);
                    return Conflict("Admin user already exists.");
                }

                var result = new AdminUserResponseDto
                {
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Role = user.Role.ToString(),
                    IsApproved = user.IsApproved
                };
                Log.Information("Admin user created successfully for {Email} at {Time}", email, DateTime.Now);
                return Ok(result);
            }
            catch (Exception ex)
            {
                Log.Error("Admin user creation failed for {Email}: {Exception} at {Time}", email, ex.Message, DateTime.Now);
                return StatusCode(500, new { message = "Internal Server Error", error = ex.Message });
            }
        }

        [HttpPost("SetInitialPassword")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> SetInitialPassword(SetInitialPasswordDto request)
        {
            try
            {
                var response = await _authenticationService.SetInitialPassword(request);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("SendPasswordSetupLink")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> SendPasswordSetupLink(string email, string userName, string origin)
        {
            try
            {
                var response = await _authenticationService.SendPasswordSetupLink(email, userName, origin);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("GetUserById/{id}")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetUserById(int id)
        {
            try
            {
                var response = await _authenticationService.GetUserById(id);
                return Ok(response);
            }
            catch(Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
