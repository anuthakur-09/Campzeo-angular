using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Domains;
using MC.Basic.Domains.Entities;
using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Infrastructure.Razorpay;
using MC.Basic.Persistance;
using MC.Basic.Persistance.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MC.Basic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly BasicDbContext _context;
        private readonly PaymentService _paymentService;
        private readonly IHubContext<NotificationHub> _hubContext; // ✅ Inject HubContext
        private readonly IOrganisationRepository _organisationRepository;
        private readonly IAuthenticationService _authenticationService;
        private readonly IBillingService _billingService;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailService;


        public PaymentController(BasicDbContext context, PaymentService paymentService, IHubContext<NotificationHub> hubContext, IOrganisationRepository organisationRepository, IAuthenticationService authenticationService, IBillingService billingService, IConfiguration config, IEmailService emailService)
        {
            _context = context;
            _paymentService = paymentService;
            _hubContext = hubContext;
            _organisationRepository = organisationRepository;
            _authenticationService = authenticationService;
            _billingService = billingService;
            _config = config;
            _emailService = emailService;
        }

        [HttpGet("GetAllPlans")]
        public async Task<ActionResult<IEnumerable<Plan>>> GetPlans()
        {
            var plans = await _context.Plans
                                      .AsNoTracking()
                                      .Where(p => p.IsActive)
                                      .OrderBy(p => p.Price)
                                      .ToListAsync();

            if (!plans.Any())
                return NoContent();

            return Ok(plans);
        }

        [HttpGet("{id:int}", Name = "GetPlanById")]
        public async Task<ActionResult<Plan>> GetPlan(int id)
        {
            var plan = await _context.Plans
                                     .AsNoTracking()
                                     .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (plan == null)
                return NotFound(new { message = $"Plan with ID {id} not found." });

            return Ok(plan);
        }

        //[HttpPost("create-order")]
        //public async Task<IActionResult> CreateOrder([FromBody] OrderRequestModel request)
        //{
        //    var enquiry = await _context.Enquiries.FirstOrDefaultAsync(e => e.Id == request.EnquiryId);
        //    if (enquiry == null)
        //        return NotFound(new { message = "Enquiry not found" });

        //    var result = _paymentService.CreateOrder(request.Amount);

        //    var paymentRecord = new PaymentRecord
        //    {
        //        EnquiryId = enquiry.Id,
        //        OrderId = result.OrderId,
        //        Amount = request.Amount,
        //        Status = "created",
        //        CreatedDate = DateTime.UtcNow
        //    };

        //    _context.PaymentRecords.Add(paymentRecord);
        //    await _context.SaveChangesAsync();

        //    return Ok(result); // will return OrderId, Key, Amount, Currency
        //}

        [HttpPost("create-order")]
        public async Task<IActionResult> CreateOrder([FromBody] OrderRequestModel request)
        {
            // Only validate that the enquiry or organisation exists, do NOT move anything yet
            if (request.EnquiryId > 0)
            {
                var enquiry = await _context.Enquiries.FirstOrDefaultAsync(e => e.Id == request.EnquiryId);
                if (enquiry == null)
                    return NotFound(new { message = "Enquiry not found" });
            }
            else if (request.OrgId > 0)
            {
                var organisation = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == request.OrgId);
                if (organisation == null)
                    return NotFound(new { message = "Organisation not found" });
            }
            else
            {
                return BadRequest(new { message = "EnquiryId or OrgId must be provided" });
            }

            var result = _paymentService.CreateOrder(request.Amount);

            if (result == null)
                return BadRequest(new { message = "Invalid order amount." });


            var paymentRecord = new PaymentRecord
            {
                EnquiryId = request.EnquiryId,
                OrganisationId = request.OrgId,
                OrderId = result.OrderId,
                Amount = request.Amount,
                Status = "created",
                CreatedDate = DateTime.UtcNow
            };

            _context.PaymentRecords.Add(paymentRecord);
            await _context.SaveChangesAsync();

            return Ok(result);
        }

        [HttpPost("verify-payment")]
        public async Task<IActionResult> VerifyPayment([FromBody] PaymentVerificationModel model)
        {
            if (model == null)
                return BadRequest(new { message = "Invalid request data" });

            // 🔹 Step 1: Find Payment Record (if exists)
            var payment = await _context.PaymentRecords
                .FirstOrDefaultAsync(p => p.OrderId == model.OrderId);

            // 🔹 Step 2: Verify Payment Signature
            bool isValid = _paymentService.VerifyPayment(model.OrderId, model.PaymentId, model.Signature);
            if (!isValid)
                return BadRequest(new { status = "failure", message = "Invalid payment signature" });

            // 🔹 Step 3: Handle New User (linked to Enquiry)
            if (model.EnquiryId > 0)
            {
                // Create Payment Record if missing
                if (payment == null)
                {
                    payment = new PaymentRecord
                    {
                        OrderId = model.OrderId,
                        PaymentId = model.PaymentId,
                        Amount = model.Amount,
                        EnquiryId = model.EnquiryId,
                        Status = "paid",
                        PaidDate = DateTime.UtcNow
                    };
                    _context.PaymentRecords.Add(payment);
                    await _context.SaveChangesAsync();
                }

                // Fetch Enquiry
                var enquiry = await _context.Enquiries.FirstOrDefaultAsync(e => e.Id == model.EnquiryId);
                if (enquiry == null)
                    return BadRequest(new { message = "Enquiry not found for this payment" });

                // Create Organisation from Enquiry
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

                // Update Payment with OrgId
                payment.OrganisationId = organisation.Id;
                await _context.SaveChangesAsync();

                // Create Organisation User
                var tempPassword = SecurityHelper.GenerateRandomPassword(12);
                var encryptedPassword = SecurityHelper.EncryptString(tempPassword);
                var user = await _organisationRepository.CreateOrganisationUser(organisation, encryptedPassword);

                // Fetch Plan
                var plan = await _context.Plans
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Name.ToLower() == model.PlanName.ToLower() && p.IsActive);

                if (plan == null)
                    return BadRequest(new { message = $"Invalid or inactive plan '{model.PlanName}'" });

                // Create Subscription
                var subscription = new Subscription
                {
                    OrganisationId = organisation.Id,
                    PlanId = plan.Id,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddMonths(1),
                    Status = "Active",
                    CreatedDate = DateTime.UtcNow,
                    UsageDate = ""
                };

                _context.Subscriptions.Add(subscription);
                await _context.SaveChangesAsync();

                // Send Setup Link + Invoice
                string frontendUrl = _config["Frontend:Url"];
                await _authenticationService.SendPasswordSetupLink(
                    user.Email,
                    $"{user.FirstName} {user.LastName}",
                    frontendUrl
                );

                await _billingService.SendInvoiceWithSetupLink(
                    subscription.Id,
                    user.Email,
                    $"{user.FirstName} {user.LastName}",
                    tempPassword,
                    frontendUrl,
                    payment.Amount
                );

                // Notify Admin of new organisation
                var adminUser = await _context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Role == UserRole.AdminUser && u.IsApproved);

                if (adminUser != null && !string.IsNullOrEmpty(adminUser.Email))
                {
                    string subject = $"New Organisation Registered: {organisation.Name}";
                    string body = $@"
Hello Admin,<br/><br/>
A new organisation has been registered and payment verified.<br/><br/>
<b>Organisation Name:</b> {organisation.Name}<br/>
<b>Owner Name:</b> {organisation.OwnerName}<br/>
<b>Email:</b> {organisation.Email}<br/>
<b>Phone:</b> {organisation.Phone}<br/>
<b>Invoice Amount:</b> {payment.Amount:C}<br/>
<b>Subscription Plan:</b> {plan.Name}<br/>
<b>Subscription Start Date:</b> {subscription.StartDate:dd-MM-yyyy}<br/>
<b>Subscription End Date:</b> {subscription.EndDate:dd-MM-yyyy}<br/><br/>
Regards,<br/>Your System";

                    var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.SubscriptionId == subscription.Id);
                    byte[]? pdfBytes = invoice?.PdfBytes;

                    await _emailService.SendEmailAsync(adminUser.Email, subject, body, pdfBytes, $"Invoice_{invoice?.Id ?? 0}.pdf");
                    await Task.Delay(2000);
                }

                return Ok(new
                {
                    status = "success",
                    message = "New user payment verified, organisation created, subscription added",
                    organisationId = organisation.Id,
                    subscriptionId = subscription.Id
                });
            }

            // 🔹 Step 4: Handle Existing Organisation (Renewal)
            if (payment != null && payment.OrganisationId.HasValue)
            {
                var orgId = payment.OrganisationId.Value;

                // Fetch Plan
                var plan = await _context.Plans
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Name.ToLower() == model.PlanName.ToLower() && p.IsActive);

                if (plan == null)
                    return BadRequest(new { message = $"Invalid or inactive plan '{model.PlanName}'" });

                // Determine Start Date (extend if active)
                var latestSub = await _context.Subscriptions
                    .Where(s => s.OrganisationId == orgId)
                    .OrderByDescending(s => s.EndDate)
                    .FirstOrDefaultAsync();

                var startDate = (latestSub != null && latestSub.EndDate.HasValue && latestSub.EndDate.Value > DateTime.UtcNow)
                    ? latestSub.EndDate.Value
                    : DateTime.UtcNow;

                // Create New Subscription
                var newSubscription = new Subscription
                {
                    OrganisationId = orgId,
                    PlanId = plan.Id,
                    StartDate = startDate,
                    EndDate = startDate.AddMonths(1),
                    Status = "Active",
                    AutoRenew = false,
                    UsageDate = ""
                };

                _context.Subscriptions.Add(newSubscription);
                await _context.SaveChangesAsync();

                // Fetch Organisation
                var organisation = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == orgId);
                if (organisation != null)
                {
                    string frontendUrl = _config["Frontend:Url"];

                    try
                    {
                        // Send Invoice to Org
                        await _billingService.SendInvoiceWithSetupLink(
                            newSubscription.Id,
                            organisation.Email,
                            organisation.OwnerName,
                            "", // No temp password for renewals
                            frontendUrl,
                            payment.Amount
                        );

                        // Notify Admin
                        var adminUser = await _context.Users
                            .AsNoTracking()
                            .FirstOrDefaultAsync(u => u.Role == UserRole.AdminUser && u.IsApproved);

                        if (adminUser != null && !string.IsNullOrEmpty(adminUser.Email))
                        {
                            string subject = $"Subscription Renewal: {organisation.Name}";
                            string body = $@"
Hello Admin,<br/><br/>
A subscription renewal/payment has been verified.<br/><br/>
<b>Organisation Name:</b> {organisation.Name}<br/>
<b>Owner Name:</b> {organisation.OwnerName}<br/>
<b>Email:</b> {organisation.Email}<br/>
<b>Invoice Amount:</b> {payment.Amount:C}<br/>
<b>Subscription Plan:</b> {plan.Name}<br/>
<b>Subscription Start Date:</b> {newSubscription.StartDate:dd-MM-yyyy}<br/>
<b>Subscription End Date:</b> {newSubscription.EndDate:dd-MM-yyyy}<br/><br/>
Regards,<br/>Your System";

                            var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.SubscriptionId == newSubscription.Id);
                            byte[]? pdfBytes = invoice?.PdfBytes;

                            await _emailService.SendEmailAsync(adminUser.Email, subject, body, pdfBytes, $"Invoice_{invoice?.Id ?? 0}.pdf");
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Failed to send invoice/admin notification for organisationId {OrgId}: {Error}", orgId, ex.Message);
                    }
                }

                return Ok(new
                {
                    status = "success",
                    message = "Existing user payment verified and subscription renewed successfully",
                    organisationId = orgId,
                    subscriptionId = newSubscription.Id
                });
            }

            // 🔹 Step 5: Invalid Context
            return BadRequest(new { message = "Invalid payment context (no enquiry or organisation found)" });
        }


        public class OrderRequestModel
        {
            public decimal Amount { get; set; }
            public long EnquiryId { get; set; } = 0; // optional
            public long OrgId { get; set; } = 0;
        }

        public class PaymentVerificationModel
        {
            public string OrderId { get; set; }
            public string PaymentId { get; set; }
            public string Signature { get; set; }
            public decimal Amount { get; set; }
            public string PlanName { get; set; }
            public long EnquiryId { get; set; } = 0;
            public long OrgId { get; set; } = 0;
        }

    }

}