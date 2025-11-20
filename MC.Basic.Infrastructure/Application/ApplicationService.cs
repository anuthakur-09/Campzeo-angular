using Hangfire;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Application.Exceptions;
using MC.Basic.Application.Models.Calender;
using MC.Basic.Application.Models.Campaign;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Application.Models.Enquiry;
using MC.Basic.Application.Models.Organisation;
using MC.Basic.Application.Models.PlatformConfiguration;
using MC.Basic.Application.Models.Post;
using MC.Basic.Application.Models.Twilio;
using MC.Basic.Domains;
using MC.Basic.Domains.Entities;
using MC.Basic.Infrastructure.Message;
using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Persistance;
using MC.Basic.Persistance.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Asn1.Cms;
using SendGrid.Helpers.Mail;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;

namespace MC.Basic.Infrastructure.Services;
public class ApplicationService : IApplicationService
{
    private readonly IOrganisationRepository _organisationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly IContactRepository _contactRepository;
    private readonly ICampaignRepository _campaignRepository;
    // private readonly ICampaignMessageTemplateRepository _campaignMessageTemplateRepository;
    private readonly ICampaignPostRepository _campaignPostRepository;
    private readonly string passwordKey;
    private readonly IMailgunEmailService _mailgunService;
    private readonly ITwilioService _smsService;
    private readonly IInfobipSmsService _infoBipSmsService;
    private readonly IGeminiService _aIService;
    private readonly IPlatformConfigurationRepository _platformConfigurationRepository;

    private readonly IEnquiryRepository _enquiryRepository;
    private readonly BasicDbContext _context;
    private readonly ILogsRepository _logsRepository;
    private readonly IAuthenticationService _authService; // single consistent name
    private readonly NotificationService _notificationService;

    #region Constructor
    public ApplicationService(
        IOrganisationRepository organisationRepository,
        IUserRepository userRepository,
        IEmailService emailService,
        ICampaignRepository campaignRepository,
        IContactRepository contactRepository,
        ICampaignPostRepository campaignPostRepository,
        IGeminiService AIService,
        ITwilioService smsService,
        IInfobipSmsService infoBipSmsService,
        IMailgunEmailService mailgunService,
        IAuthenticationService authService, // keep only one
        IPlatformConfigurationRepository platformConfigurationRepository,
        IEnquiryRepository enquiryRepository,
        ILogsRepository logsRepository,
        BasicDbContext context,
         NotificationService notificationService
    )
    {
        _organisationRepository = organisationRepository;
        _userRepository = userRepository;
        _emailService = emailService;
        _contactRepository = contactRepository;
        _campaignRepository = campaignRepository;
        _campaignPostRepository = campaignPostRepository;
        passwordKey = "b14ca5898a4e4133bbce2ea2315a1917";
        _mailgunService = mailgunService;
        _smsService = smsService;
        _infoBipSmsService = infoBipSmsService;
        _aIService = AIService;
        _platformConfigurationRepository = platformConfigurationRepository;
        _authService = authService; // single field used everywhere
        _enquiryRepository = enquiryRepository;
        _logsRepository = logsRepository;
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _notificationService = notificationService;
    }
    #endregion

    #region Organisation 
    public async Task<ApiResponse<Organisation>> CreateOrganisation(ApiRequest<OrganisationCreateDto> request)
    {
        // 1. Map DTO to entity
        var organisation = new Organisation
        {
            Name = request.Data.Name,
            Phone = request.Data.Phone,
            Email = request.Data.Email,
            Address = request.Data.Address,
            OwnerName = request.Data.OwnerName,
            PostalCode = request.Data.PostalCode,
            City = request.Data.City,
            State = request.Data.State,
            Country = request.Data.Country,
            EnquiryText = request.Data.EnquiryText,
            TaxNumber = request.Data.TaxNumber,
            IsApproved = request.Data.IsFreeTrial ? true : false
        };

        if (request.Data.OrganisationPlatform != null)
        {
            organisation.OrganisationPlatform = request.Data.OrganisationPlatform.Select(op => new OrganisationPlatform
            {
                Platform = op.Platform
            }).ToList();
        }

        // 2. Save organisation first
        var savedOrganisation = await _organisationRepository.CreateOrUpdate(organisation);

        // === Free Trial Flow ===
        if (request.Data.IsFreeTrial)
        {
            // 1. Create temporary user
            var tempPassword = Guid.NewGuid().ToString("N").Substring(0, 8);
            var user = await _userRepository.CreateOrganisationUser(savedOrganisation, tempPassword);

            // 2. Generate JWT setup token
            var setupToken = _authService.generateSetupToken(user);

            // 3. Save setup token to user
            user.ResetToken = setupToken;
            await _userRepository.CreateUpdateUser(user);

            try
            {
                // 4. Create trial subscription
                var trialSubscription = new Subscription
                {
                    OrganisationId = savedOrganisation.Id,
                    PlanId = null,
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(15),
                    Status = "Trial",
                    IsTrial = true,
                    TrialStartDate = DateTime.UtcNow,
                    TrialEndDate = DateTime.UtcNow.AddDays(15),
                    AutoRenew = false,
                    UsageDate = DateTime.UtcNow.ToString("yyyy-MM-dd")
                };

                _context.Subscriptions.Add(trialSubscription);
                await _context.SaveChangesAsync();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating trial subscription or notification: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                throw;
            }

            // 6. Send setup email to user
            var frontendUrl = "http://localhost:4200"; // Replace with your actual frontend URL
            await _emailService.SendPasswordSetupLink(request.Data.Email, setupToken, request.Data.OwnerName, frontendUrl);

            // 7. Notify admin
            await _emailService.SendEmailAsync(
                "admin@campzeo.com",
                "New Free Trial Organisation Created",
                $"Organisation {request.Data.Name} by {request.Data.OwnerName} ({request.Data.Email}) has registered with Free Trial."
            );
        }

        // 8. Return response
        return new ApiResponse<Organisation>
        {
            IsSuccess = true,
            Data = savedOrganisation,
            Message = "Organisation registration submitted successfully. Please wait for admin approval."
        };
    }

    public async Task<bool> IsTrialActive(long orgId)
    {
        var subscription = await _context.Subscriptions
            .Where(s => s.OrganisationId == orgId && s.IsTrial)
            .OrderByDescending(s => s.TrialStartDate) // get latest trial
            .FirstOrDefaultAsync();

        if (subscription == null)
            return false;

        var now = DateTime.UtcNow;

        if (now >= subscription.TrialStartDate && now <= subscription.TrialEndDate)
        {
            return true; // trial is active
        }
        else if (now > subscription.TrialEndDate)
        {
            subscription.Status = "Expired";
            await _context.SaveChangesAsync(); // optional: update status
            return false;
        }

        return false;
    }

    public async Task<ApiResponse<OrganisationEditDto>> EditOrganisation(ApiRequest<long> request)
    {
        //var organisation = await _organisationRepository.GetByIdAsync(request.Data);
        var organisation = await _organisationRepository.GetAsyncById(request.Data);

        if (request == null || request.Data <= 0)
        {
            return new ApiResponse<OrganisationEditDto>
            {
                IsSuccess = false,
                Message = "Invalid organisation ID"
            };
        }
        // Map entity to DTO
        var organisationDto = new OrganisationEditDto
        {
            Id = organisation.Id,
            Name = organisation.Name,
            Phone = organisation.Phone,
            Email = organisation.Email,
            Address = organisation.Address,
            OwnerName = organisation.OwnerName,
            TaxNumber = organisation.TaxNumber,
        };

        return new ApiResponse<OrganisationEditDto>
        {
            IsSuccess = true,
            Data = organisationDto
        };
    }


    public async Task<ApiResponse<Organisation>> UpdateOrganisation(OrganisationCreateDto request)
    {
        if (request == null || request.Id <= 0)
        {
            return new ApiResponse<Organisation>
            {
                IsSuccess = false,
                Message = "Invalid update request data.",
                Data = null
            };
        }

        var org = await _context.Organizations.FindAsync(request.Id);
        if (org == null)
        {
            return new ApiResponse<Organisation>
            {
                IsSuccess = false,
                Message = "Organisation not found.",
                Data = null
            };
        }

        org.Name = request.Name ?? org.Name;
        org.Email = request.Email ?? org.Email;
        org.Phone = request.Phone ?? org.Phone;
        org.OwnerName = request.OwnerName ?? org.OwnerName;
        org.Address = request.Address ?? org.Address;
        org.TaxNumber = request.TaxNumber ?? org.TaxNumber;


        try
        {
            await _context.SaveChangesAsync();

            return new ApiResponse<Organisation>
            {
                IsSuccess = true,
                Message = "Organisation updated successfully.",
                Data = org
            };
        }
        catch (Exception ex)
        {
            var errorMsg = ex.Message;
            if (ex.InnerException != null)
                errorMsg += " | Inner Exception: " + ex.InnerException.Message;

            // Ideally log errorMsg here

            return new ApiResponse<Organisation>
            {
                IsSuccess = false,
                Message = $"Error updating organisation: {errorMsg}",
                Data = null
            };
        }
    }

    public async Task<ApiResponse<Organisation>> ApproveOrganisation(ApiRequest<long> request, string origin)
    {
        ApiResponse<Organisation> response = new ApiResponse<Organisation>();
        var organisationId = request.Data;
        var dbOrganisation = await _organisationRepository.ApproveOrganisation(request.Data);

        var tempPassword = GenerateRandomPassword(12);
        var user = await _organisationRepository.CreateOrganisationUser(dbOrganisation, EncryptString(passwordKey, tempPassword));

        // Only send password setup link (existing behavior for organisation list)
        await _authService.SendPasswordSetupLink(user.Email, user.FirstName + " " + user.LastName, origin);

        response.IsSuccess = true;
        response.Message = "Organisation approved successfully. Password setup link sent.";
        return response;
    }

    public async Task<ApiResponse<Organisation>> ApproveOrganisationFromEnquiry(ApiRequest<long> request, string origin)
    {
        ApiResponse<Organisation> response = new ApiResponse<Organisation>();
        var organisationId = request.Data;
        var dbOrganisation = await _organisationRepository.ApproveOrganisation(request.Data);

        var tempPassword = GenerateRandomPassword(12);
        var user = await _organisationRepository.CreateOrganisationUser(dbOrganisation, EncryptString(passwordKey, tempPassword));

        await SendApprovalEmail(dbOrganisation);

        // await Task.Delay(TimeSpan.FromMinutes(1));

        await _authService.SendPasswordSetupLink(user.Email, user.FirstName + " " + user.LastName, origin);

        response.IsSuccess = true;
        response.Message = "Organisation approved successfully. Approval email with password setup link sent.";
        return response;
    }

    public async Task<ApiResponse<Organisation>> SuspendOrRecoverOrganisation(ApiRequest<long> request)
    {
        ApiResponse<Organisation> response = new ApiResponse<Organisation>();
        var organisationId = request.Data;
        var dbOrganisation = await _organisationRepository.SuspendOrRecoverOrganisation(request.Data);
        var message = $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset=""UTF-8"">
                    <title>Account Reinstated</title>
                    <style>
                        body {{
                            font-family: Arial, sans-serif;
                            color: #333;
                            background-color: #f4f4f4;
                            padding: 20px;
                        }}
                        .email-container {{
                            max-width: 600px;
                            margin: auto;
                            background-color: #ffffff;
                            border: 1px solid #ddd;
                            border-radius: 8px;
                            padding: 30px;
                        }}
                        .header {{
                            text-align: center;
                            margin-bottom: 20px;
                        }}
                        .header h2 {{
                            color: #28a745;
                        }}
                        .content p {{
                            line-height: 1.6;
                        }}
                        .footer {{
                            margin-top: 30px;
                            font-size: 14px;
                            color: #777;
                            text-align: center;
                        }}
                        .button {{
                            display: inline-block;
                            margin-top: 20px;
                            padding: 10px 20px;
                            background-color: #28a745;
                            color: white;
                            text-decoration: none;
                            border-radius: 4px;
                        }}
                    </style>
                </head>
                <body>
                    <div class=""email-container"">
                        <div class=""header"">
                            <h2>Account Reinstated</h2>
                        </div>
                        <div class=""content"">
                            <p>Hi <strong>{dbOrganisation.OwnerName}</strong>,</p>
                            <p>We’re pleased to inform you that your Campzeo account (<strong>{dbOrganisation.Email}</strong>) has been successfully reinstated as of <strong>{DateTime.Now:dd-MM-yyyy HH:mm}</strong>.</p>
                            <p>You now have full access to your account and services again.</p>
                            <p>If you have any questions or need further assistance, feel free to contact us at 
                                <a href=""mailto:office@mandavconsultancy.com"">office@mandavconsultancy.com</a>.
                            </p>
                            <a class=""button"" href=""https://campzeo.com/login"">Go to Dashboard</a>
                            <p>Thank you for your continued trust in Campzeo.</p>
                            <p><strong>The Campzeo Team</strong></p>
                        </div>
                        <div class=""footer"">
                            &copy; {DateTime.Now:yyyy} Campzeo. All rights reserved.
                        </div>
                    </div>
                </body>
                </html>
            ";
        if (dbOrganisation.IsDeleted) message = $@"
        <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""UTF-8"">
                <title>Account Suspension Notice</title>
                <style>
                    body {{
                        font-family: Arial, sans-serif;
                        color: #333;
                        background-color: #f9f9f9;
                        padding: 20px;
                    }}
                    .email-container {{
                        max-width: 600px;
                        margin: auto;
                        background-color: #ffffff;
                        border: 1px solid #e0e0e0;
                        border-radius: 8px;
                        padding: 30px;
                    }}
                    .header {{
                        text-align: center;
                        margin-bottom: 20px;
                    }}
                    .header h2 {{
                        color: #d9534f;
                    }}
                    .content p {{
                        line-height: 1.6;
                    }}
                    .footer {{
                        margin-top: 30px;
                        font-size: 14px;
                        color: #777;
                        text-align: center;
                    }}
                    .button {{
                        display: inline-block;
                        margin-top: 20px;
                        padding: 10px 20px;
                        background-color: #0275d8;
                        color: white;
                        text-decoration: none;
                        border-radius: 4px;
                    }}
                </style>
            </head>
            <body>
                <div class=""email-container"">
                    <div class=""header"">
                        <h2>Account Suspension Notice</h2>
                    </div>
                    <div class=""content"">
                        <p>Hi <strong>{dbOrganisation.OwnerName}</strong>,</p>
                        <p>We regret to inform you that your Campzeo account (<strong>{dbOrganisation.Email}</strong>) has been temporarily suspended as of <strong>{DateTime.Now:dd-MM-yyyy HH:mm}</strong>.</p>
                        <p>If you believe this was a mistake or would like to appeal this decision, please reach out to our support team.</p>
                        <p>You can contact us at: <a href=""mailto:office@mandavconsultancy.com"">office@mandavconsultancy.com</a></p>
                        <a class=""button"" href=""mailto:office@mandavconsultancy.com"">Contact Support</a>
                        <p>We value your relationship with Campzeo and are here to help resolve this matter as quickly as possible.</p>
                        <p>Thank you for your understanding,</p>
                        <p><strong>The Campzeo Team</strong></p>
                    </div>
                    <div class=""footer"">
                        &copy; {DateTime.Now:yyyy} Campzeo. All rights reserved.
                    </div>
                </div>
            </body>
            </html>";


        await _emailService.SendEmailMessage(dbOrganisation.Email, message, null);
        return response;
    }
    public async Task<ApiResponse<ListResponse<List<Organisation>>>> GetOrganisation(ApiRequest<FilteredList> request)
    {
        var isAdminCreated = request.GetType().GetProperty("isAdminCreated")?.GetValue(request) as bool?;
        var isRequest = request.GetType().GetProperty("isRequest")?.GetValue(request) as bool?;
        var response = new ApiResponse<ListResponse<List<Organisation>>>();

        Expression<Func<Organisation, bool>> filter = c => true;

        if (request.Data.IsDeleted != null)
            filter = c => c.IsDeleted == request.Data.IsDeleted;

        response.Data = await _organisationRepository.GetPagedRecords(
            filter,
            request.Data.PageSize,
            request.Data.PageNumber,
            request.Data.SearchText,
            request.Data.SortBy,
            request.Data.SortDesc
        );

        response.IsSuccess = true;
        return response;
    }

    #endregion
    #region User
    public async Task<ApiResponse<User>> UpdateUser(ApiRequest<User> request)
    {
        ApiResponse<User> response = new ApiResponse<User>();
        response.Data = await _userRepository.CreateUpdateUser(request.Data);
        response.IsSuccess = true;
        return response;
    }

    #endregion
    #region Contacts
    public async Task<ApiResponse<List<Contact>>> GetContacts(ApiRequest<Contact> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<List<Contact>> response = new ApiResponse<List<Contact>>();
        if (OrganizationId == 0)
        {
            response.Data = new List<Contact>();
            response.IsSuccess = false;
            response.Message = "No Contacts found";
        }
        else
        {
            response.Data = await _contactRepository.GetContactsForOrganisation(OrganizationId);
            response.IsSuccess = true;
            response.Message = "";
        }

        return response;
    }

    public async Task<ApiResponse<Organisation>> GetOrganisationByOrganisationId(ApiRequest<long> request)
    {
        var organisation = await _organisationRepository.GetOrganisationByOrganisationId(request.Data);
        ApiResponse<Organisation> response = new ApiResponse<Organisation>();
        response.Data = organisation;
        response.IsSuccess = true;
        response.Message = "Organisation Fetched Successfully";
        return response;
    }

    public async Task<ApiResponse<List<Contact>>> ImportContact(ApiRequest<IFormFile> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<List<Contact>> response = new ApiResponse<List<Contact>>();
        var csvContacts = GetContactsFromCsv(request.Data);
        response.Data = await _contactRepository.ImportContact(csvContacts, OrganizationId);
        return response;
    }
    public async Task<ApiResponse<Contact>> CreateContact(ApiRequest<Contact> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<Contact> response = new ApiResponse<Contact>();
        var dbContact = await _contactRepository.CreateUpdateContact(request.Data, OrganizationId);
        return response;
    }
    public async Task<ApiResponse<Contact>> GetContactById(ApiRequest<long> request)
    {
        return new ApiResponse<Contact> { Data = await _contactRepository.GetById(request.Data) };
    }
    public async Task<ApiResponse<Contact>> DeleteContactById(ApiRequest<long> request)
    {
        var contact = await _contactRepository.GetAsyncById(request.Data);
        if (contact == null)
        {
            return new ApiResponse<Contact>
            {
                IsSuccess = false,
                Message = "Contact not found.",
                Data = null
            };
        }
        await _contactRepository.DeleteAsync(request.Data);
        return new ApiResponse<Contact>
        {
            IsSuccess = true,
            Message = "Contact deleted successfully",
            Data = contact
        };
    }

    #endregion
    #region Campaign
    public async Task<ApiResponse<Campaign>> CreateCampaign(ApiRequest<Campaign> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<Campaign> response = new ApiResponse<Campaign>
        {
            Data = await _campaignRepository.CreateUpdateCampaign(request.Data, OrganizationId)
        };
        return response;
    }

    //public async Task<ApiResponse<bool>> CreateCampaignMessageTemplate(ApiRequest<CampaignMessageTemplateDto> request)
    //{
    //    ApiResponse<bool> response = new ApiResponse<bool> { Data = false };
    //    var OrganisationId = GetOrganisationIdFromToken(request.Token);
    //    var dbCampaign = await _campaignRepository.GetCampaignsForMessageTemplate(request.Data.CampaignId);
    //    if (dbCampaign.CampaignMessageTemplates == null)
    //    {
    //        dbCampaign.CampaignMessageTemplates = new CampaignMessageTemplates();
    //    }
    //    long templateId = request.Data.TemplateId ?? 0;
    //    switch (request.Data.Type)
    //    {

    //        case (TemplateType.WhatsApp):
    //            {
    //                dbCampaign.CampaignMessageTemplates.WhatsappTemplate = await _messageTemplateRepository.GetById(templateId);
    //                response.Data = true;
    //                break;
    //            }
    //        case (TemplateType.Email):
    //            {
    //                dbCampaign.CampaignMessageTemplates.EmailTemplate = await _messageTemplateRepository.GetById(templateId);
    //                response.Data = true;
    //                break;
    //            }
    //        case (TemplateType.SMS):
    //            {
    //                dbCampaign.CampaignMessageTemplates.SmsTemplate = await _messageTemplateRepository.GetById(templateId);
    //                response.Data = true;
    //                break;
    //            }
    //        case (TemplateType.RCS):
    //            {
    //                dbCampaign.CampaignMessageTemplates.RcsTemplate = await _messageTemplateRepository.GetById(templateId);
    //                response.Data = true;
    //                break;
    //            }
    //        case (TemplateType.Facebook):
    //            {
    //                dbCampaign.CampaignMessageTemplates.FacebookTemplate = await _messageTemplateRepository.GetById(templateId);
    //                response.Data = true;
    //                break;
    //            }
    //        case (TemplateType.Instagram):
    //            {
    //                dbCampaign.CampaignMessageTemplates.InstagramTemplate = await _messageTemplateRepository.GetById(templateId);
    //                response.Data = true;
    //                break;
    //            }
    //    }
    //    await _campaignRepository.CreateUpdateCampaign(dbCampaign, OrganisationId);
    //    return response;
    //}

    public async Task<ApiResponse<ListResponse<List<CampaignListModel>>>> GetCampaigns(ApiRequest<FilteredList> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<ListResponse<List<CampaignListModel>>> response = new ApiResponse<ListResponse<List<CampaignListModel>>>();
        var dbCapmaigns = await _campaignRepository.GetPagedRecords(x =>
        x.OrganisationId == OrganizationId,
        request.Data.PageSize,
        request.Data.PageNumber,
        request.Data.SearchText,
        "id",
        true);
        if (dbCapmaigns != null)
        {
            var activeCampains = dbCapmaigns.List.Where(c => !c.IsDeleted).ToList();
            var result = activeCampains.Select(campaign => new CampaignListModel
            {
                Id = campaign.Id,
                Name = campaign.Name,
                StartDate = campaign.StartDate,
                Description = campaign.Description,
                EndDate = campaign.EndDate,
                PostData = _campaignPostRepository.GetQuariable()
                .Where(x => x.CampaignId == campaign.Id)
                .GroupBy(x => x.Type)
                .Select(g => new CampaignPostCount
                {
                    Type = g.Key,
                    Count = g.Count()
                }).ToList()
            }).ToList();

            response.Data = new ListResponse<List<CampaignListModel>>(result, dbCapmaigns.TotalCount);

            response.IsSuccess = true;
            response.Message = "";
        }
        else
        {
            response.Data = new ListResponse<List<CampaignListModel>>(new List<CampaignListModel>(), 0);
            response.IsSuccess = false;
            response.Message = "No campaigns found";
        }
        return response;
    }


    //public async Task<ApiResponse<CampaignMessageTemplates>> GetCampaignsTemplates(ApiRequest<long> request)
    //{
    //    var dbCampaign = await _campaignRepository.GetQuariable().Include(x => x.CampaignMessageTemplates).SingleOrDefaultAsync(x => x.Id == request.Data);
    //    ApiResponse<CampaignMessageTemplates> response = new ApiResponse<CampaignMessageTemplates>
    //    {

    //        Data = dbCampaign != null ? dbCampaign.CampaignMessageTemplates : new CampaignMessageTemplates(),
    //    };
    //    return response;
    //}

    public async Task<ApiResponse<EventContactMessageDto>> GetEventForCampaignPost(ApiRequest<long> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        var response = new ApiResponse<EventContactMessageDto>();

        var postId = request.Data;
        var dbpost = await _campaignPostRepository.GetAsyncById(postId);
        if (dbpost != null)
        {
            // Get the campaign with its contacts
            var campaign = await _campaignRepository.GetRecordWithIncludes(x => x.Contacts, x => x.Id == dbpost.CampaignId);

            response.Data = new EventContactMessageDto
            {
                Post = dbpost,
                Contacts = campaign?.Contacts?.ToList() ?? new List<Contact>()
            };
            response.IsSuccess = true;
        }
        else
        {
            response.Message = "Campaign post not found.";
            response.IsSuccess = false;
        }

        return response;
    }

    public async Task<ApiResponse<Campaign>> GetCampaignById(ApiRequest<long> request)
    {
        return new ApiResponse<Campaign> { Data = await _campaignRepository.GetRecordWithIncludes(x => x.Contacts, x => x.Id == request.Data) };
    }
    public async Task<ApiResponse<Campaign>> DeleteCampaignById(ApiRequest<long> request)
    {
        ApiResponse<Campaign> response = new ApiResponse<Campaign>();
        var campaign = await _campaignRepository.DeleteCampaignById(request.Data);
        response.IsSuccess = true;
        response.Message = "Campaign Updated Successfully";
        response.Data = campaign;
        return response;
    }

    #endregion
    #region MessageTemplate
    public async Task<ApiResponse<CampaignPost>> CreateCampaignPost(ApiRequest<CampaignPost> request)
    {
        ApiResponse<CampaignPost> response = new ApiResponse<CampaignPost>
        {
            Data = await _campaignPostRepository.CreateUpdateCampaignPost(request.Data)
        };

        return response;
    }

    public async Task<ApiResponse<CampaignPost>> CreateCampaignPostFromCampain(long campainId, ApiRequest<CampaignPost> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);

        ApiResponse<CampaignPost> response = new ApiResponse<CampaignPost>();
        if (campainId == request.Data.CampaignId)
        {

            response.Data = await _campaignPostRepository.CreateUpdateCampaignPost(request.Data);

        }
        else
        {
            var removePrevious = _campaignPostRepository.GetQuariable().Where(x => x.CampaignId == campainId && x.Type == request.Data.Type).FirstOrDefault();
            if (removePrevious != null)
            {
                removePrevious.CampaignId = null;
                removePrevious.IsAttachedToCampaign = false;
                await _campaignPostRepository.UpdateAsync(removePrevious);
            }

            if (request.Data.CampaignId == null)
            {
                request.Data.CampaignId = campainId;
                request.Data.IsAttachedToCampaign = true;
                response.Data = await _campaignPostRepository.CreateUpdateCampaignPost(request.Data);

                //ApiRequest<CampaignMessageTemplateDto> requestToAdd = new ApiRequest<CampaignMessageTemplateDto>();
                //; CampaignMessageTemplateDto campaignMessageTemplateDto = new CampaignMessageTemplateDto();
                //campaignMessageTemplateDto.CampaignId = campainId;
                //campaignMessageTemplateDto.TemplateId = response.Data.Id;
                //campaignMessageTemplateDto.Type = response.Data.Type;
                //requestToAdd.Data = campaignMessageTemplateDto;
                //requestToAdd.Token = request.Token;
                //await CreateCampaignMessageTemplate(requestToAdd);

            }
            else
            {

                request.Data.Id = 0;
                request.Data.CampaignId = campainId;
                response.Data = await _campaignPostRepository.CreateUpdateCampaignPost(request.Data);

                //ApiRequest<CampaignMessageTemplateDto> requestToAdd = new ApiRequest<CampaignMessageTemplateDto>();
                //; CampaignMessageTemplateDto campaignMessageTemplateDto = new CampaignMessageTemplateDto();
                //campaignMessageTemplateDto.CampaignId = campainId;
                //campaignMessageTemplateDto.TemplateId = response.Data.Id;
                //campaignMessageTemplateDto.Type = response.Data.Type;
                //requestToAdd.Data = campaignMessageTemplateDto;
                //requestToAdd.Token = request.Token;
                //await CreateCampaignMessageTemplate(requestToAdd);
            }

            // 

            //return response;

        }

        ////var getAllCampaign = await _campaignRepository.GetCampaignsForOrganisation(OrganizationId);

        //var getCampaign = await _campaignRepository.GetCampaignsForMessageTemplate(campainId);
        //var getCampaignMsgTemp = await _campaignMessageTemplateRepository.GetCampaignsMessageTemplates(getCampaign.CampaignMessageTemplates.Id);

        //long NewId = 0;
        //if(request.Data.Type == TemplateType.Email)
        //{
        //    NewId = getCampaignMsgTemp.EmailTemplate.Id;
        //}
        //if (request.Data.Type == TemplateType.SMS)
        //{
        //    NewId = getCampaignMsgTemp.SmsTemplate.Id;
        //}
        //if (request.Data.Type == TemplateType.WhatsApp)
        //{
        //    NewId = getCampaignMsgTemp.WhatsappTemplate.Id;
        //}
        //if (request.Data.Type == TemplateType.RCS)
        //{
        //    NewId = getCampaignMsgTemp.RcsTemplate.Id;
        //}
        //ApiResponse<MessageTemplate> response = new ApiResponse<MessageTemplate>();

        //if (NewId == 0)
        //{
        //    // need to check the template exit in other campain

        // //   var findCampain = 

        //    // need to bind the template to campaign


        //    response.Data = await _messageTemplateRepository.CreateUpdateMessageTemplate(request.Data, OrganizationId);
        //}
        //else
        //{
        //    if (NewId == request.Data.Id)
        //    {
        //        response.Data = await _messageTemplateRepository.CreateUpdateMessageTemplate(request.Data, OrganizationId);
        //    }
        //    else
        //    {
        //        request.Data.Id = 0;
        //        response.Data = await _messageTemplateRepository.CreateUpdateMessageTemplate(request.Data, OrganizationId);
        //    }
        //}

        return response;
    }


    public async Task<ApiResponse<List<CampaignPost>>> GetCampaignPosts(ApiRequest<CampaignPost> request)
    {

        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<List<CampaignPost>> response = new ApiResponse<List<CampaignPost>>();
        if (OrganizationId == 0)
        {
            response.Data = new List<CampaignPost>();
            response.IsSuccess = false;
            response.Message = "No Message Template found";
        }
        else
        {
            response.Data = await _campaignPostRepository.GetMessageTemplatesForOrganisation(OrganizationId);
            response.IsSuccess = true;
            response.Message = "";
        }
        return response;
    }

    public async Task<ApiResponse<ListResponse<List<CampaignPost>>>> GetCampaignPostsByCampaignId(ApiRequest<FilteredList> request)
    {

        var campaignId = request.Data.ParentId;
        ApiResponse<ListResponse<List<CampaignPost>>> response = new ApiResponse<ListResponse<List<CampaignPost>>>();
        if (campaignId == 0)
        {
            response.Data = new ListResponse<List<CampaignPost>>(new List<CampaignPost>(), 0);
            response.IsSuccess = false;
            response.Message = "No Message Template found";
        }
        else
        {
            var records = await _campaignPostRepository.GetPagedRecords(x => x.CampaignId == campaignId, request.Data.PageSize, request.Data.PageNumber, request.Data.SearchText, "id", false);
            response.Data = new ListResponse<List<CampaignPost>>(records.List, records.TotalCount);
            response.IsSuccess = true;
            response.Message = "";
        }
        return response;
    }



    public async Task<ApiResponse<CampaignPost>> GetCampaignPostById(ApiRequest<long> request)
    {
        return new ApiResponse<CampaignPost> { Data = await _campaignPostRepository.GetById(request.Data) };
    }
    public async Task<ApiResponse<CampaignPost>> DeleteCampaignPostById(ApiRequest<long> request)
    {
        ApiResponse<CampaignPost> response = new ApiResponse<CampaignPost>();
        var campaignPost = await _campaignPostRepository.DeleteCampaignPost(request.Data);
        response.IsSuccess = true;
        response.Message = "Post deleted successfully";
        response.Data = campaignPost;
        return response;
    }

    public async Task<ApiResponse<CampaignPost>> UpdateCampaignPost(ApiRequest<CampaignPost> request)
    {
        ApiResponse<CampaignPost> response = new ApiResponse<CampaignPost>
        {
            Data = await _campaignPostRepository.CreateUpdateCampaignPost(request.Data),
            IsSuccess = true,
            Message = "Campaign post updated successfully."
        };
        return response;
    }

    //public async Task<ApiResponse<CampaignTemplateResponseDto>> GetCampaignsMessageTemplate(ApiRequest<CampaignTemplateRequestDto> request)
    //{
    //    var OrganizationId = GetOrganisationIdFromToken(request.Token);
    //    var dbMessageTemplates = await _messageTemplateRepository.GetMessageTemplatesForOrganisation(OrganizationId);
    //    var messageTemplates = dbMessageTemplates.Where(x => x.Type == request.Data.TemplateType).ToList();
    //    var allTemplatesForCampaign = await _campaignRepository.GetQuariable().Include(x => x.CampaignMessageTemplates).SingleOrDefaultAsync(x => x.Id == request.Data.CampaignId);
    //    long selectedId = 0;
    //    if (allTemplatesForCampaign != null)
    //    {
    //        switch (request.Data.TemplateType)
    //        {

    //            case (TemplateType.WhatsApp):
    //                {
    //                    selectedId = (allTemplatesForCampaign.CampaignMessageTemplates != null && allTemplatesForCampaign.CampaignMessageTemplates.WhatsappTemplate != null) ? allTemplatesForCampaign.CampaignMessageTemplates.WhatsappTemplate.Id : 0;
    //                    break;
    //                }
    //            case (TemplateType.Email):
    //                {
    //                    selectedId = (allTemplatesForCampaign.CampaignMessageTemplates != null && allTemplatesForCampaign.CampaignMessageTemplates.EmailTemplate != null) ? allTemplatesForCampaign.CampaignMessageTemplates.EmailTemplate.Id : 0;
    //                    break;
    //                }
    //            case (TemplateType.SMS):
    //                {
    //                    selectedId = (allTemplatesForCampaign.CampaignMessageTemplates != null && allTemplatesForCampaign.CampaignMessageTemplates.SmsTemplate != null) ? allTemplatesForCampaign.CampaignMessageTemplates.SmsTemplate.Id : 0;
    //                    break;
    //                }
    //            case (TemplateType.RCS):
    //                {
    //                    selectedId = (allTemplatesForCampaign.CampaignMessageTemplates != null && allTemplatesForCampaign.CampaignMessageTemplates.RcsTemplate != null) ? allTemplatesForCampaign.CampaignMessageTemplates.RcsTemplate.Id : 0;
    //                    break;
    //                }
    //            case (TemplateType.Facebook):
    //                {
    //                    selectedId = (allTemplatesForCampaign.CampaignMessageTemplates != null && allTemplatesForCampaign.CampaignMessageTemplates.FacebookTemplate != null) ? allTemplatesForCampaign.CampaignMessageTemplates.FacebookTemplate.Id : 0;
    //                    break;
    //                }
    //            case (TemplateType.Instagram):
    //                {
    //                    selectedId = (allTemplatesForCampaign.CampaignMessageTemplates != null && allTemplatesForCampaign.CampaignMessageTemplates.InstagramTemplate != null) ? allTemplatesForCampaign.CampaignMessageTemplates.InstagramTemplate.Id : 0;
    //                    break;
    //                }
    //        }
    //    }

    //    ApiResponse<CampaignTemplateResponseDto> res = new ApiResponse<CampaignTemplateResponseDto>
    //    {
    //        Data = new CampaignTemplateResponseDto
    //        {
    //            MessageTemplates = messageTemplates,
    //            SelectedTemplateId = selectedId
    //        }
    //    };
    //    return res;
    //}

    #endregion
    #region Logs 
    public async Task<ApiResponse<object>> GetMailgunReports(string email, List<string> events)
    {
        return await _mailgunService.GetMailgunReports(email, events);
    }
    public async Task<ApiResponse<object>> GetMessageinLogs()
    {
        var response = new ApiResponse<object>
        {
            Data = await _smsService.GetLogs()
        };
        return response;
    }

    public async Task<ApiResponse<object>> GetInstagraminLogs()
    {
        var response = new ApiResponse<object>
        {
            Data = await _smsService.GetLogs()
        };
        return response;
    }
    public async Task<ApiResponse<object>> GetSmsLogs()
    {
        var response = new ApiResponse<object>
        {
            Data = await _smsService.GetLogs()
        };
        return response;
    }

    public async Task<ApiResponse<object>> GetWhatsappLogs()
    {
        var response = new ApiResponse<object>
        {
            Data = await _smsService.GetLogs()
        };
        return response;
    }

    public async Task<ApiResponse<object>> GetRcsLogs()
    {
        var response = new ApiResponse<object>
        {
            Data = await _smsService.GetLogs()
        };
        return response;
    }
    #endregion
    #region Messaging
    //public async Task<ApiResponse<string>> SendBulkMessagetoContacts(ApiRequest<BulkMessageRequest> request)
    //{
    //    var campaign = await _campaignRepository.GetQuariable().Include(x => x.CampaignMessageTemplates).SingleOrDefaultAsync(x => x.Id == request.Data.CampaignId);

    //    var campaignMessagetemplate = await _campaignRepository.GetCampaignsMessageTemplateWithIncludes(campaign.CampaignMessageTemplates.Id);
    //    if (campaign == null)
    //    {
    //        return new ApiResponse<string> { Data = "Message template not found." };
    //    }
    //    StringBuilder sb = new StringBuilder();
    //    if (campaign.CampaignMessageTemplates != null && campaign.CampaignMessageTemplates.EmailTemplate != null)
    //    {
    //        sb.AppendLine(await SendMail(request.Data.Contacts, campaign.CampaignMessageTemplates.EmailTemplate));
    //    }
    //    if (campaign.CampaignMessageTemplates != null && campaign.CampaignMessageTemplates.WhatsappTemplate != null)
    //    {
    //        sb.AppendLine(await SendWhatsapp(request.Data.Contacts, campaign.CampaignMessageTemplates.WhatsappTemplate));
    //    }
    //    if (campaign.CampaignMessageTemplates != null && campaign.CampaignMessageTemplates.SmsTemplate != null)
    //    {
    //        sb.AppendLine(await SendSms(request.Data.Contacts, campaign.CampaignMessageTemplates.SmsTemplate));
    //    }
    //    if (campaign.CampaignMessageTemplates != null && campaign.CampaignMessageTemplates.RcsTemplate != null)
    //    {
    //        sb.AppendLine(await SendRcs(request.Data.Contacts, campaign.CampaignMessageTemplates.RcsTemplate));
    //    }

    //    else
    //    {
    //        return new ApiResponse<string> { Data = "Unsupported message type." };
    //    }

    //    return new ApiResponse<string> { Data = "Messages Send Successfully", IsSuccess = true };
    //}
    public async Task<ApiResponse<Organisation>> GetOrgenisationById(ApiRequest<long> request)
    {
        var OrganizationId = GetOrganisationIdFromToken(request.Token);
        ApiResponse<Organisation> response = new ApiResponse<Organisation>();
        response.Data = await _organisationRepository.GetById(OrganizationId);
        response.IsSuccess = true;
        return response;
    }


    #endregion
    #region AI Intigration
    public async Task<ApiResponse<string>> GetAnswerForQuestion(ApiRequest<string> request)
    {
        var prompt = request.Data;
        var stringData = await _aIService.TestPrompt(prompt);
        return new ApiResponse<string>()
        {
            Data = stringData
        };
    }

    #endregion
    #region Private Functions
    private static string GenerateRandomPassword(int length)
    {
        const string upperChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lowerChars = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string specialChars = "!@#$%^&*()_-+=<>?";
        string allChars = upperChars + lowerChars + digits + specialChars;
        Random random = new Random();
        StringBuilder password = new StringBuilder();
        password.Append(upperChars[random.Next(upperChars.Length)]);
        password.Append(lowerChars[random.Next(lowerChars.Length)]);
        password.Append(digits[random.Next(digits.Length)]);
        password.Append(specialChars[random.Next(specialChars.Length)]);
        for (int i = 4; i < length; i++)
        {
            password.Append(allChars[random.Next(allChars.Length)]);
        }
        char[] passwordArray = password.ToString().ToCharArray();
        ShuffleArray(passwordArray);
        return new string(passwordArray);
    }
    private static void ShuffleArray(char[] array)
    {
        Random random = new Random();
        for (int i = array.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            // Swap
            char temp = array[i];
            array[i] = array[j];
            array[j] = temp;
        }
    }
    private string EncryptString(string key, string plainText)
    {
        byte[] iv = new byte[16];
        byte[] array;

        using (Aes aes = Aes.Create())
        {
            aes.Key = Encoding.UTF8.GetBytes(key);
            aes.IV = iv;

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

            using (MemoryStream memoryStream = new MemoryStream())
            {
                using (CryptoStream cryptoStream = new CryptoStream((Stream)memoryStream, encryptor, CryptoStreamMode.Write))
                {
                    using (StreamWriter streamWriter = new StreamWriter((Stream)cryptoStream))
                    {
                        streamWriter.Write(plainText);
                    }

                    array = memoryStream.ToArray();
                }
            }
        }

        return Convert.ToBase64String(array);
    }
    private List<Contact> GetContactsFromCsv(IFormFile file)
    {
        using (var stream = new StreamReader(file.OpenReadStream()))
        {
            // You can use CsvHelper or similar to process the CSV file.
            var contacts = new List<Contact>();
            using (var csv = new CsvHelper.CsvReader(stream, CultureInfo.InvariantCulture))
            {

                //skip headers
                csv.Context.RegisterClassMap<ContactCsvMap>();

                // Read the records and map them to the Contact class
                contacts = csv.GetRecords<Contact>().Select(contact =>
                new Contact
                {
                    CreatedBy = contact.CreatedBy,
                    LastModifiedBy = contact.LastModifiedBy,
                    CreatedDate = DateTime.Now,
                    LastModifiedDate = DateTime.Now,
                    ContactName = contact.ContactName,
                    ContactEmail = contact.ContactEmail,
                    ContactMobile = contact.ContactMobile,
                    ContactWhatsApp = contact.ContactWhatsApp,
                }).ToList();
            }

            return contacts.Skip(1).ToList();
        }
    }
    private long GetOrganisationIdFromToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return 0; // Return 0 if the token is invalid or empty
        }

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadToken(token) as JwtSecurityToken;

            if (jwtToken == null)
            {
                return 0; // Return 0 if token can't be read as JwtSecurityToken
            }

            // Extract the organisationId claim from the token
            var organisationIdClaim = jwtToken.Claims.FirstOrDefault(claim => claim.Type == "organisationId");

            if (organisationIdClaim != null && long.TryParse(organisationIdClaim.Value, out var organisationId))
            {
                return organisationId;
            }

            return 0; // Return 0 if organisationId claim is not found or invalid
        }
        catch
        {
            // Return 0 in case of any errors (token invalid, claim not present, etc.)
            return 0;
        }
    }
    private string GetHtmlFromFullMessage(string message)
    {
        var set = message.Split("[{(break)}]");
        return set[0];
    }

    private async Task<string> SendMail(List<Contact> contacts, CampaignPost messageTemplate)
    {
        var recipients = contacts.Select(x => x.ContactEmail).ToList();
        var recipientVariables = contacts.ToDictionary(
            x => x.ContactEmail,
            x => new Dictionary<string, object> { { "name", x.ContactName }, { "phone", x.ContactMobile } });

        var emailParams = new MailgunEmailParams
        {
            Recipients = recipients,
            Subject = "Hey %recipient.name%",
            TextBody = GetHtmlFromFullMessage(messageTemplate.Message),
            RecipientVariables = recipientVariables,
            Tracking = true,
            TrackingClicks = true,
            TrackingOpens = true
        };

        var response = await _mailgunService.SendBatchEmail(emailParams);
        return response.IsSuccessful
            ? "Emails sent successfully!"
            : response.Content;

    }

    private async Task<string> SendWhatsapp(List<Contact> contacts, CampaignPost messageTemplate)
    {
        var recipients = contacts.Select(x => x.ContactWhatsApp).ToList();
        if (messageTemplate != null && recipients.Any())
        {
            var result = await _smsService.SendBatchWhatsappSms(new Application.Models.DataModel.TwilioMessageParams(recipients, messageTemplate.Message));
            return result;
        }
        return "No recipients for WhatsApp or invalid message template.";

    }


    private async Task<string> SendSms(List<Contact> contacts, CampaignPost messageTemplate)
    {

        var recipients = contacts
            .Where(x => !string.IsNullOrEmpty(x.ContactMobile))
            .Select(x => x.ContactMobile)
            .ToList();

        if (messageTemplate == null)
        {
            return "SMS Error: Message template is null.";
        }

        if (string.IsNullOrEmpty(messageTemplate.Message))
        {
            return "SMS Error: Message content is empty.";
        }

        if (!recipients.Any())
        {
            return $"SMS Error: No valid mobile numbers found. Total contacts: {contacts.Count}, Valid mobile numbers: 0";
        }

        try
        {
            var result = await _smsService.SendBatchSms(new TwilioSmsParams(recipients, messageTemplate.Message));
            return $"SMS Processing completed. Recipients: {recipients.Count}. Result: {result}";
        }
        catch (Exception ex)
        {
            return $"SMS Error: {ex.Message}";
        }
    }


    private async Task<string> SendRcs(List<Contact> contacts, CampaignPost messageTemplate)
    {
        var message = messageTemplate.Message;

        var recipients = contacts
            .Where(x => !string.IsNullOrEmpty(x.ContactMobile))
            .Select(x => x.ContactMobile)
            .ToList();

        if (!recipients.Any())
        {
            return "No valid recipients found.";
        }

        try
        {
            var result = await _infoBipSmsService.SendMediaMessageAsync(new Application.Models.DataModel.InfobipMessageParams(recipients, messageTemplate.Message));
            return $"RCS messages sent successfully. ";
        }
        catch (Exception ex)
        {
            return $"Failed to send RCS messages: {ex.Message}";
        }
    }

    #endregion

    public async Task<ApiResponse<Campaign>> SaveCampaignWithTemplate(ApiRequest<SaveCampaignWithTemplateDto> request)
    {
        var organisationId = GetOrganisationIdFromToken(request.Token);

        var campaign = new Campaign
        {
            Id = request.Data.Id,
            Name = request.Data.Name,
            Description = request.Data.Description,
            StartDate = request.Data.StartDate,
            EndDate = request.Data.EndDate,
        };

        var savedCampaign = await _campaignRepository.CreateUpdateCampaign(campaign, organisationId);

        foreach (var templateDto in request.Data.CampaignMessageTemplates)
        {
            if (templateDto.ScheduledPostTime < savedCampaign.StartDate || templateDto.ScheduledPostTime > savedCampaign.EndDate)
            {
                return new ApiResponse<Campaign>
                {
                    IsSuccess = false,
                    Message = "The scheduled post time must be between the campaign start and end date."
                };
            }
        }
        var campaignMessageTemplates = new CampaignPost();
        foreach (var templateDto in request.Data.CampaignMessageTemplates)
        {
            if (templateDto.ScheduledPostTime < savedCampaign.StartDate ||
                templateDto.ScheduledPostTime > savedCampaign.EndDate)
                continue;

            var messageTemplate = new CampaignPost
            {
                Subject = templateDto.Subject,
                Message = templateDto.Message,
                SenderEmail = templateDto.SenderEmail,
                // OrganisationName = templateDto.OrganisationName,
                Type = (PlatformType)templateDto.Type,
                VideoUrl = templateDto.VideoUrl,
                IsAttachedToCampaign = true,
                CampaignId = savedCampaign.Id,
                // OrganisationId = organisationId,
                ScheduledPostTime = templateDto.ScheduledPostTime,
                // Add other fields like LastModifiedById if applicable
            };

            await _campaignPostRepository.CreateUpdateCampaignPost(messageTemplate);
        }


        savedCampaign.CampaignPost = (ICollection<CampaignPost>)campaignMessageTemplates;

        var finalCampaign = await _campaignRepository.CreateUpdateCampaign(savedCampaign, organisationId);

        return new ApiResponse<Campaign> { Data = finalCampaign };
    }


    public async Task<ApiResponse<List<ScheduledPostDto>>> GetScheduledPosts(ApiRequest<CalenderPostRequest> request)
    {
        var organisationId = GetOrganisationIdFromToken(request.Token);
        string mode = request.Data.Mode;
        DateTime date = Convert.ToDateTime(request.Data.Date);

        DateTime startDate, endDate;

        switch (mode.ToLower())
        {
            case "day":
                startDate = date.Date;
                endDate = date.Date.AddDays(1).AddTicks(-1);
                break;

            case "week":
                int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
                startDate = date.AddDays(-diff).Date;
                endDate = startDate.AddDays(7).AddTicks(-1);
                break;

            case "month":
                startDate = new DateTime(date.Year, date.Month, 1);
                endDate = startDate.AddMonths(1).AddTicks(-1);
                break;

            default:
                throw new ArgumentException("Invalid mode. Must be 'day', 'week', or 'month'.");
        }

        var campaigns = await _campaignRepository.ToListWhereAsync(c => c.OrganisationId == organisationId);
        var campaignIds = campaigns.Select(c => c.Id).ToList();

        var posts = await _campaignPostRepository.ToListWhereAsync(
            x => x.ScheduledPostTime >= startDate &&
                 x.ScheduledPostTime <= endDate &&
                 x.CampaignId != null &&
                 campaignIds.Contains(x.CampaignId.Value)
        );

        var result = posts.Select(t =>
        {
            var campaign = campaigns.SingleOrDefault(c => c.Id == t.CampaignId);
            return new ScheduledPostDto
            {
                TemplateId = t.Id,
                CampaignId = t.CampaignId ?? 0,
                CampaignName = campaign?.Name,
                TemplateType = t.Type,
                ScheduledPostTime = t.ScheduledPostTime.Value,
                Message = t.Message
            };
        }).ToList();

        return new ApiResponse<List<ScheduledPostDto>>
        {
            Data = result,
            IsSuccess = true
        };
    }

    public async Task<ApiResponse<CampaignPostDto>> GetPostById(ApiRequest<long> request)
    {
        var organisationId = GetOrganisationIdFromToken(request.Token);
        var postId = request.Data;

        var post = await _campaignPostRepository.GetById(postId);

        if (post == null)
        {
            return new ApiResponse<CampaignPostDto>
            {
                IsSuccess = false,
                Message = "Template not found or not accessible."
            };
        }
        var result = new CampaignPostDto
        {
            Type = (int)post.Type,
            Message = post.Message,
            VideoUrl = post.VideoUrl,
            ScheduledPostTime = post.ScheduledPostTime,
            Subject = post.Subject,
            SenderEmail = post.SenderEmail,
        };

        return new ApiResponse<CampaignPostDto>
        {
            Data = result,
            IsSuccess = true
        };
    }
    public async Task<ApiResponse<string>> SendCampPost(ApiRequest<CampaignPostRequest> request)
    {
        var campaign = await _campaignRepository.GetRecordWithIncludes(c => c.Contacts, x => x.Id == request.Data.CampaignId);

        if (campaign == null)
        {
            return new ApiResponse<string>
            {
                IsSuccess = false,
                Data = "Campaign not found."
            };
        }
        //removed logic for selecting contactas while sending ..

        if (campaign.Contacts == null || !campaign.Contacts.Any())
        {
            return new ApiResponse<string>
            {
                IsSuccess = false,
                Data = "No contacts selected."
            };
        }

        var contacts = campaign.Contacts.Select(x => new Contact
        {
            ContactName = x.ContactName,
            ContactEmail = x.ContactEmail,
            ContactMobile = x.ContactMobile,
            ContactWhatsApp = x.ContactWhatsApp
        }).ToList();

        var messageTemplate = new CampaignPost
        {
            Message = request.Data.Message,
            Type = request.Data.Type,
            CampaignId = request.Data.CampaignId,
            IsAttachedToCampaign = true
        };

        StringBuilder sb = new StringBuilder();

        switch (request.Data.Type)
        {
            case PlatformType.Email:
                sb.AppendLine(await SendMail(contacts, messageTemplate));
                break;

            case PlatformType.SMS:
                sb.AppendLine(await SendSms(contacts, messageTemplate));
                break;

            case PlatformType.WhatsApp:
                sb.AppendLine(await SendWhatsapp(contacts, messageTemplate));
                break;

            case PlatformType.RCS:
                sb.AppendLine(await SendRcs(contacts, messageTemplate));
                break;

            default:
                return new ApiResponse<string>
                {
                    IsSuccess = false,
                    Data = "Unsupported platform type."
                };
        }

        return new ApiResponse<string>
        {
            IsSuccess = true,
            Data = "Message(s) sent successfully.\n" + sb.ToString()
        };
    }
    public async Task<ApiResponse<PlatformConfigurationViewModel>> GetPlatformConfiguration(ApiRequest<PlatformType> request)
    {

        var platformConfigurations = await _platformConfigurationRepository.ToListWhereAsync(x => x.Platform == request.Data);
        var viewModels = platformConfigurations.Select(config =>
        {
            return new PlatformConfigurationDto
            {
                Id = config.Id,
                Key = config.Key,
                Value = config.Value,
            };
        }).ToList();
        var response = new PlatformConfigurationViewModel
        {
            Type = request.Data,
            Configurations = viewModels
        };

        return new ApiResponse<PlatformConfigurationViewModel>
        {
            Data = response,
            IsSuccess = true
        };
    }

    public async Task<ApiResponse<string>> UpdatePlatformConfiguration(ApiRequest<PlatformConfigurationDto> request)
    {

        var platformConfiguration = await _platformConfigurationRepository.GetAsync(x => x.Id == request.Data.Id);
        if (platformConfiguration != null)
        {
            platformConfiguration.Value = request.Data.Value;
            await _platformConfigurationRepository.UpdateAsync(platformConfiguration);
            return new ApiResponse<string>
            {
                IsSuccess = true,
                Data = "Platform configuration updated successfully."
            };
        }
        else
        {
            return new ApiResponse<string>
            {
                IsSuccess = false,
                Data = "Platform configuration not found."
            };
        }
    }
    public async Task<ApiResponse<List<PlatformDto>>> GetPlatforms(ApiRequest<long> request)
    {
        // get all platform form Enum
        var platforms = Enum.GetValues(typeof(PlatformType)).Cast<PlatformType>().ToList();
        return new ApiResponse<List<PlatformDto>>
        {
            IsSuccess = true,
            Data = platforms.Select(p => new PlatformDto(p)).ToList()
        };
    }
    public async Task<ApiResponse<List<PlatformDto>>> GetPlatformsForOrganisation(ApiRequest<long> request)
    {
        var response = new ApiResponse<List<PlatformDto>>
        {
            Data = new List<PlatformDto>()
        };
        var user = await _userRepository.GetAsync(x => x.Token == request.Token);
        if (user != null)
        {
            var organisation = await _organisationRepository.GetRecordWithIncludes(x => x.OrganisationPlatform, x => x.Id == user.OrganisationId);
            if (organisation != null)
            {
                response.Data = organisation.OrganisationPlatform
                              .Select(op => new PlatformDto(op.Platform))
                              .ToList();
                response.IsSuccess = true;
            }
            return response;
        }
        return response;
    }
    public async Task<ApiResponse<string>> AssginPlatformForOrganisation(ApiRequest<OrganisationPlatformRequest> request)
    {
        var response = new ApiResponse<string>
        {
            Data = string.Empty
        };
        var user = await _userRepository.GetAsync(x => x.Token == request.Token);
        if (user != null)
        {
            var dbOrganisation = await _organisationRepository.GetRecordWithIncludes(x => x.OrganisationPlatform, x => x.Id == user.OrganisationId);
            dbOrganisation.OrganisationPlatform.Add(new OrganisationPlatform
            {
                OrganisationId = dbOrganisation.Id,
                Platform = request.Data.Platform
            });
            await _organisationRepository.UpdateAsync(dbOrganisation);
            response.IsSuccess = true;
            return response;
        }
        return response;
    }

    public async Task<ApiResponse<EnquiryPostRequest>> SaveEnquiry(EnquiryPostRequest request)
    {
        var enquiryToSave = new Enquiry();
        enquiryToSave.Name = request.Name;
        enquiryToSave.Email = request.Email;
        enquiryToSave.Moblie = request.Moblie;
        enquiryToSave.EnquiryText = request.EnquiryText;
        enquiryToSave.OrganisationName = request.OrganisationName;
        enquiryToSave.City = request.City;
        enquiryToSave.State = request.State;
        enquiryToSave.Address = request.Address;
        enquiryToSave.PostalCode = request.PostalCode;
        enquiryToSave.CreatedDate = DateTime.UtcNow;
        enquiryToSave.LastModifiedDate = DateTime.UtcNow;
        var response = await _enquiryRepository.AddAsync(enquiryToSave);
        return new ApiResponse<EnquiryPostRequest>
        {
            IsSuccess = true,
            Data = request,
            Message = "User Registered Successfully"
        };
    }

    public async Task<ApiResponse<List<Organisation>>> GetAllEnquiries()
    {
        var response = new ApiResponse<List<Organisation>>();
        // Get unapproved organisations (these appear in enquiry page)
        var unapprovedOrgs = await _organisationRepository.GetQuariable()
            .Where(o => !o.IsApproved && !o.IsDeleted)
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();

        response.Data = unapprovedOrgs;
        response.IsSuccess = true;
        response.Message = "";
        return response;
    }

    public async Task<ApiResponse<string>> RejectOrganisation(long organisationId, string reason)
    {
        var response = new ApiResponse<string>
        {
            Data = string.Empty
        };

        var org = await _organisationRepository.GetAsyncById(organisationId);
        if (org != null)
        {
            var orgEmail = org.Email;

            // Define HTML body with dynamic reason
            string htmlBody = $@"
<!DOCTYPE html>
<html lang='en'>
<head>
  <meta charset='UTF-8'>
  <title>Organisation Rejection Notice</title>
  <style>
    body {{
      font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
      background-color: #f4f4f7;
      margin: 0;
      padding: 0;
      color: #333333;
    }}
    .email-container {{
      max-width: 600px;
      margin: 40px auto;
      background-color: #ffffff;
      padding: 30px;
      border-radius: 8px;
      box-shadow: 0 4px 12px rgba(0,0,0,0.1);
    }}
    h2 {{
      color: #d9534f;
    }}
    .reason-box {{
      background-color: #fff3cd;
      border-left: 5px solid #ffc107;
      padding: 15px;
      margin: 20px 0;
      border-radius: 5px;
      font-style: italic;
      color: #856404;
    }}
    .footer {{
      margin-top: 30px;
      font-size: 13px;
      color: #777;
    }}
  </style>
</head>
<body>
  <div class='email-container'>
    <h2>Organisation Registration Rejected</h2>
    <p>Dear User,</p>
    <p>Thank you for registering your organisation with us.</p>
    <p>After careful review, we regret to inform you that your registration has been <strong>rejected</strong> for the following reason:</p>
    
    <div class='reason-box'>
      {System.Net.WebUtility.HtmlEncode(reason)}
    </div>

    <p>If you believe this decision was made in error or need further clarification, please feel free to contact our support team.</p>
    <p>We appreciate your interest and understanding.</p>

    <div class='footer'>
      Sincerely,<br/>
      The Support Team
    </div>
  </div>
</body>
</html>";


            await _emailService.SendEmailMessage(orgEmail, "Organisation Rejection Notice", htmlBody);

            response.IsSuccess = true;
            response.Message = "success";
        }
        else
        {
            response.IsSuccess = false;
            response.Message = "failed";
        }

        return response;
    }

    private async Task SendApprovalEmail(Organisation organisation)
    {
        string htmlBody = $@"
<!DOCTYPE html>
<html lang='en'>
<head>
  <meta charset='UTF-8'>
  <title>Welcome to Campzeo - Your Organisation Has Been Approved!</title>
  <style>
    body {{
      font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
      background-color: #f4f4f7;
      margin: 0;
      padding: 0;
      color: #333333;
      line-height: 1.6;
    }}
    .email-container {{
      max-width: 650px;
      margin: 40px auto;
      background-color: #ffffff;
      border-radius: 12px;
      box-shadow: 0 8px 25px rgba(0,0,0,0.1);
      overflow: hidden;
    }}
    .header {{
      background: linear-gradient(135deg, #28a745 0%, #20c997 100%);
      color: white;
      text-align: center;
      padding: 40px 30px;
    }}
    .header h1 {{
      margin: 0;
      font-size: 32px;
      font-weight: 700;
    }}
    .header p {{
      margin: 10px 0 0 0;
      font-size: 18px;
      opacity: 0.9;
    }}
    .content {{
      padding: 40px 30px;
      font-size: 16px;
    }}
    .welcome-message {{
      background-color: #e8f5e8;
      padding: 25px;
      border-left: 5px solid #28a745;
      margin: 25px 0;
      border-radius: 5px;
    }}
    .organisation-details {{
      background-color: #f8f9fa;
      padding: 20px;
      border-radius: 8px;
      margin: 25px 0;
    }}
    .organisation-details h3 {{
      color: #28a745;
      margin-top: 0;
      margin-bottom: 15px;
    }}
    .detail-row {{
      display: flex;
      justify-content: space-between;
      margin-bottom: 8px;
      padding-bottom: 8px;
      border-bottom: 1px solid #e9ecef;
    }}
    .detail-row:last-child {{
      border-bottom: none;
      margin-bottom: 0;
      padding-bottom: 0;
    }}
    .detail-label {{
      font-weight: 600;
      color: #495057;
    }}
    .detail-value {{
      color: #6c757d;
    }}
    .next-steps {{
      background-color: #fff3cd;
      border: 1px solid #ffeaa7;
      padding: 20px;
      border-radius: 8px;
      margin: 25px 0;
    }}
    .next-steps h3 {{
      color: #856404;
      margin-top: 0;
    }}
    .step-list {{
      margin: 15px 0;
      padding-left: 0;
    }}
    .step-item {{
      display: flex;
      align-items: flex-start;
      margin-bottom: 15px;
      padding: 15px;
      background-color: #ffffff;
      border-radius: 6px;
      border-left: 4px solid #28a745;
    }}
    .step-number {{
      background-color: #28a745;
      color: white;
      width: 30px;
      height: 30px;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: bold;
      margin-right: 15px;
      flex-shrink: 0;
    }}
    .step-content {{
      flex: 1;
    }}
    .step-title {{
      font-weight: 600;
      color: #28a745;
      margin-bottom: 5px;
    }}
    .features-section {{
      margin: 30px 0;
    }}
    .features-grid {{
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
      gap: 20px;
      margin: 20px 0;
    }}
    .feature-card {{
      background-color: #f8f9fa;
      padding: 20px;
      border-radius: 8px;
      text-align: center;
      border: 2px solid #e9ecef;
      transition: border-color 0.3s ease;
    }}
    .feature-icon {{
      font-size: 32px;
      margin-bottom: 10px;
    }}
    .feature-title {{
      font-weight: 600;
      color: #495057;
      margin-bottom: 8px;
    }}
    .feature-description {{
      color: #6c757d;
      font-size: 14px;
    }}
    .support-section {{
      background-color: #e3f2fd;
      padding: 25px;
      border-radius: 8px;
      margin: 25px 0;
      text-align: center;
    }}
    .support-section h3 {{
      color: #1976d2;
      margin-top: 0;
    }}
    .contact-info {{
      margin: 15px 0;
    }}
    .footer {{
      background-color: #343a40;
      color: #ffffff;
      text-align: center;
      padding: 30px;
    }}
    .footer-logo {{
      font-size: 24px;
      font-weight: bold;
      margin-bottom: 10px;
    }}
    .footer-text {{
      opacity: 0.8;
      font-size: 14px;
    }}
    @media (max-width: 600px) {{
      .email-container {{
        margin: 20px;
        border-radius: 8px;
      }}
      .header, .content, .footer {{
        padding: 20px;
      }}
      .features-grid {{
        grid-template-columns: 1fr;
      }}
    }}
  </style>
</head>
<body>
  <div class='email-container'>
    <div class='header'>
      <h1>🎉 Welcome to Campzeo!</h1>
      <p>Your organisation has been successfully approved</p>
    </div>

    <div class='content'>
      <p>Dear {organisation.OwnerName},</p>

      <div class='welcome-message'>
        <strong>Congratulations!</strong> We're thrilled to inform you that your organisation registration has been approved. Welcome to the Campzeo family!
      </div>

      <div class='organisation-details'>
        <h3>📋 Organisation Details</h3>
        <div class='detail-row'>
          <span class='detail-label'>Organisation Name:</span>
          <span class='detail-value'>{organisation.Name}</span>
        </div>
        <div class='detail-row'>
          <span class='detail-label'>Owner:</span>
          <span class='detail-value'>{organisation.OwnerName}</span>
        </div>
        <div class='detail-row'>
          <span class='detail-label'>Email:</span>
          <span class='detail-value'>{organisation.Email}</span>
        </div>
        <div class='detail-row'>
          <span class='detail-label'>Phone:</span>
          <span class='detail-value'>{organisation.Phone}</span>
        </div>
        <div class='detail-row'>
          <span class='detail-label'>Location:</span>
          <span class='detail-value'>{organisation.City}, {organisation.State}</span>
        </div>
        <div class='detail-row'>
          <span class='detail-label'>Registration Date:</span>
          <span class='detail-value'>{organisation.CreatedDate:MMMM dd, yyyy}</span>
        </div>
      </div>

      <div class='next-steps'>
        <h3>🚀 Next Steps to Get Started</h3>
        <div class='step-list'>
          <div class='step-item'>
            <div class='step-number'>1</div>
            <div class='step-content'>
              <div class='step-title'>Check Your Email</div>
              <div>You will receive a separate email with your account setup instructions and password creation link within the next few minutes.</div>
            </div>
          </div>
          <div class='step-item'>
            <div class='step-number'>2</div>
            <div class='step-content'>
              <div class='step-title'>Set Up Your Password</div>
              <div>Click the secure link in the setup email to create your account password and activate your account.</div>
            </div>
          </div>
          <div class='step-item'>
            <div class='step-number'>3</div>
            <div class='step-content'>
              <div class='step-title'>Start Using Campzeo</div>
              <div>Once your password is set, log in to your dashboard and begin exploring all the powerful features available to you.</div>
            </div>
          </div>
        </div>
      </div>

      <div class='features-section'>
        <h3>🌟 What You Can Do with Campzeo</h3>
        <div class='features-grid'>
          <div class='feature-card'>
            <div class='feature-icon'>📱</div>
            <div class='feature-title'>Social Media Management</div>
            <div class='feature-description'>Manage all your social media accounts from one powerful dashboard</div>
          </div>
          <div class='feature-card'>
            <div class='feature-icon'>📊</div>
            <div class='feature-title'>Analytics & Insights</div>
            <div class='feature-description'>Track performance and get detailed insights about your campaigns</div>
          </div>
          <div class='feature-card'>
            <div class='feature-icon'>🎯</div>
            <div class='feature-title'>Campaign Management</div>
            <div class='feature-description'>Create, schedule, and manage marketing campaigns across platforms</div>
          </div>
          <div class='feature-card'>
            <div class='feature-icon'>👥</div>
            <div class='feature-title'>Team Collaboration</div>
            <div class='feature-description'>Work together with your team members seamlessly</div>
          </div>
        </div>
      </div>

      <div class='support-section'>
        <h3>💬 Need Help Getting Started?</h3>
        <p>Our support team is here to help you every step of the way!</p>
        <div class='contact-info'>
          <p><strong>📧 Email:</strong> support@campzeo.com</p>
          <p><strong>📞 Phone:</strong> +1 (555) 123-4567</p>
          <p><strong>🕒 Support Hours:</strong> Monday - Friday, 9 AM - 6 PM EST</p>
        </div>
      </div>

      <p>We're excited to see what you'll accomplish with Campzeo. Thank you for choosing us as your digital marketing partner!</p>

      <p>Best regards,<br/>
      <strong>The Campzeo Team</strong></p>
    </div>

    <div class='footer'>
      <div class='footer-logo'>Campzeo</div>
      <div class='footer-text'>
        Empowering your digital marketing success<br/>
        &copy; {DateTime.Now:yyyy} Campzeo. All rights reserved.
      </div>
    </div>
  </div>
</body>
</html>";

        await _emailService.SendEmailMessage(organisation.Email, "🎉 Welcome to Campzeo - Your Organisation Has Been Approved!", htmlBody);
    }
    public async Task<ApiResponse<List<LogEvents>>> GetAllLogs(ApiRequest<LogsFilterDro> request)
    {
        try
        {
            var response = new List<LogEvents>();
            Expression<Func<LogEvents, bool>> filter = c => true;
            //var result = await _logsRepository.GetPagedRecordList(null, 10, 1, null, null, false);

            var result = await _logsRepository.GetPagedRecordList(
                filter,
            request.Data.PageSize,
            request.Data.PageNumber,
            request.Data.MessageSearchText,
            request.Data.LevelSearchText,
            request.Data.ExceptionSearchText,
            request.Data.SortBy,
            request.Data.Date,
            request.Data.SortDesc);
            foreach (var log in result.List)
            {
                LogEvents logEvent = new LogEvents();
                logEvent.Id = log.Id;
                logEvent.MessageTemplate = log.MessageTemplate;
                logEvent.Message = log.Message;
                logEvent.Level = log.Level;
                logEvent.Properties = log.Properties;
                logEvent.TimeStamp = log.TimeStamp;
                logEvent.Exception = log.Exception;
                response.Add(logEvent);
            }
            return new ApiResponse<List<LogEvents>>
            {
                Data = response,
                IsSuccess = true,
                Message = "Logs fetched successfully."
            };
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    public async Task<ApiResponse<ListResponse<List<Organisation>>>> GetOrganisationAutoComplete(string searchText)
    {
        var response = new ApiResponse<ListResponse<List<Organisation>>>();

        if (string.IsNullOrWhiteSpace(searchText) || searchText.Length < 3)
        {
            response.IsSuccess = true;
            response.Data = new ListResponse<List<Organisation>>(new List<Organisation>(), 0);
            return response;
        }

        var organisations = await _organisationRepository
         .GetQuariable()
         .Where(o => !o.IsDeleted && EF.Functions.Like(o.Name, $"%{searchText}%"))
         .OrderBy(o => o.Name)
         .Take(50)
         .ToListAsync();


        response.Data = new ListResponse<List<Organisation>>(organisations, organisations.Count);
        response.IsSuccess = true;
        return response;
    }



}


