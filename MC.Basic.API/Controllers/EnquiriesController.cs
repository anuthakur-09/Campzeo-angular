using Google;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Enquiry;
using MC.Basic.Application.Models.Hubs;
using MC.Basic.Application.Models.Organisation;
using MC.Basic.Domains.Entities;
using MC.Basic.Persistance;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Serilog;
using MC.Basic.Infrastructure.Notifications;

namespace MC.Basic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EnquiriesController : ControllerBase
    {
        private readonly BasicDbContext _context;
        private readonly IApplicationService _applicationService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public EnquiriesController(
            BasicDbContext context,
            IApplicationService applicationService,
            IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _applicationService = applicationService;
            _hubContext = hubContext;
        }

        // ✅ Get All Enquiries
        [HttpGet("GetAllEnquiries")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetAllEnquiries()
        {
            try
            {
                var enquiries = await _context.Enquiries
                    .OrderByDescending(e => e.Id)
                    .Select(e => new
                    {
                        e.Id,
                        e.Name,
                        e.Email,
                        Phone = e.Moblie,
                        e.OrganisationName,
                        e.Address,
                        e.City,
                        e.State,
                        e.PostalCode,
                        e.EnquiryText,
                        e.CreatedDate
                    })
                    .ToListAsync();

                return Ok(new
                {
                    isSuccess = true,
                    message = enquiries.Any() ? "Enquiries fetched successfully" : "No enquiries found",
                    data = enquiries
                });
            }
            catch (Exception ex)
            {
                Log.Error("Failed to fetch enquiries. Error: {Exception} at {Time}", ex, DateTime.Now);
                return BadRequest(new
                {
                    isSuccess = false,
                    message = "Failed to fetch enquiries",
                    error = ex.Message
                });
            }
        }

        // ✅ Create Organisation (Admin) or Save Enquiry (User)
        [HttpPost("CreateOrganisationOrEnquiry")]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> CreateOrganisationOrEnquiry(ApiRequest<OrganisationCreateDto> request)
        {
            try
            {
                var currentUser = HttpContext.User;
                bool isAdmin = currentUser.IsInRole("Admin");

                if (isAdmin)
                {
                    // 🔹 Admin flow → create organisation directly
                    var response = await _applicationService.CreateOrganisation(request);

                    await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
                    {
                        message = "New organisation registered"
                    });

                    Log.Information("Organisation created successfully: {OrganisationName} at {Time}",
                        request.Data.Name, DateTime.Now);

                    return Ok(new
                    {
                        isSuccess = true,
                        message = "Organisation created successfully",
                        data = response
                    });
                }
                else
                {
                    // 🔹 User flow → save as enquiry
                    var enquiry = new Enquiry
                    {
                        Name = request.Data.Name,
                        Email = request.Data.Email,
                        Moblie = request.Data.Phone,
                        OrganisationName = request.Data.Name,
                        Address = request.Data.Address,
                        City = request.Data.City,
                        State = request.Data.State,
                        PostalCode = request.Data.PostalCode,
                        EnquiryText = "Organisation request by user",
                        CreatedDate = DateTime.UtcNow
                    };

                    _context.Enquiries.Add(enquiry);
                    await _context.SaveChangesAsync();

                    Log.Information("Enquiry saved for organisation: {OrganisationName} at {Time}",
                        request.Data.Name, DateTime.Now);

                    return Ok(new
                    {
                        isSuccess = true,
                        message = "Enquiry submitted successfully",
                        data = new
                        {
                            enquiryId = enquiry.Id   // 👈 explicit property name
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Log.Error("Organisation/Enquiry creation failed. Error: {Exception} at {Time}", ex, DateTime.Now);
                return BadRequest(new
                {
                    isSuccess = false,
                    message = "Failed to create organisation or enquiry",
                    error = ex.Message
                });
            }
        }

        // ✅ Approve enquiry manually (admin)
        [HttpPost("ApproveEnquiry")]
        public async Task<IActionResult> ApproveEnquiry([FromBody] int enquiryId)
        {
            try
            {
                var enquiry = await _context.Enquiries.FirstOrDefaultAsync(e => e.Id == enquiryId);
                if (enquiry == null)
                    return NotFound(new { isSuccess = false, message = "Enquiry not found" });

                await PromoteEnquiryAsync(enquiry, "approved");

                return Ok(new { isSuccess = true, message = "Organisation approved successfully" });
            }
            catch (Exception ex)
            {
                Log.Error("Failed to approve enquiry {EnquiryId}. Error: {Exception} at {Time}", enquiryId, ex, DateTime.Now);
                return BadRequest(new { isSuccess = false, message = "Failed to approve enquiry" });
            }
        }

        // ✅ Promote enquiry automatically after payment
        [HttpPost("PromoteEnquiryAfterPayment")]
        public async Task<IActionResult> PromoteEnquiryAfterPayment([FromQuery] long enquiryId)
        {
            try
            {
                var enquiry = await _context.Enquiries.FindAsync(enquiryId);
                if (enquiry == null)
                    return NotFound(new { isSuccess = false, message = "Enquiry not found" });

                await PromoteEnquiryAsync(enquiry, "auto-approved after payment");

                return Ok(new { isSuccess = true, message = "Enquiry promoted to organisation after payment" });
            }
            catch (Exception ex)
            {
                Log.Error("Failed to promote enquiry after payment {EnquiryId}. Error: {Exception} at {Time}", enquiryId, ex, DateTime.Now);
                return BadRequest(new { isSuccess = false, message = "Failed to promote enquiry after payment" });
            }
        }

        // ✅ Private helper method used for both admin approval & auto promotion
        private async Task PromoteEnquiryAsync(Enquiry enquiry, string actionMessage)
        {
            var organisation = new Organisation
            {
                Name = enquiry.OrganisationName,
                Phone = enquiry.Moblie,
                Email = enquiry.Email,
                Address = enquiry.Address,
                OwnerName = enquiry.Name,
                City = enquiry.City,
                State = enquiry.State,
                PostalCode = enquiry.PostalCode,
                Country = "India",
                EnquiryText = enquiry.EnquiryText,
                IsApproved = true,
                TaxNumber = "TEMP123"
            };

            _context.Organizations.Add(organisation);
            _context.Enquiries.Remove(enquiry);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
            {
                message = $"Organisation '{organisation.Name}' {actionMessage}"
            });

            Log.Information("Enquiry {Id} promoted to organisation {OrganisationName} ({ActionMessage}) at {Time}",
                enquiry.Id, organisation.Name, actionMessage, DateTime.UtcNow);
        }
    }
}
