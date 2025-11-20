
using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;


namespace MC.Basic.Persistance.Repositories;

public class CampaignRepository : BaseRepository<Campaign>, ICampaignRepository
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    BasicDbContext dbcontext;
    public CampaignRepository(BasicDbContext context, IHttpContextAccessor httpContextAccessor) : base(context)
    {
        dbcontext = context;
        _httpContextAccessor = httpContextAccessor;
    }
    public async Task<Campaign> CreateUpdateCampaign(Campaign campaign, long organisationId)
    {
        var dbOrg = await dbcontext.Organizations
            .Include(o => o.Campaigns)
                .ThenInclude(c => c.Contacts)
            .SingleOrDefaultAsync(o => o.Id == organisationId);

        if(dbOrg == null)
            throw new Exception("You are not member of any Organisation");
        var dbCampaign = dbOrg.Campaigns
            .SingleOrDefault(c => c.Id == campaign.Id);

        if(dbCampaign == null)
        {
            campaign.OrganisationId = organisationId;
            var attachedContacts = new List<Contact>();
            foreach(var c in campaign.Contacts)
            {
                var existing = await dbcontext.Contact.FindAsync(c.Id);
                if(existing != null)
                    attachedContacts.Add(existing);
            }
            campaign.Contacts = attachedContacts;

            dbOrg.Campaigns.Add(campaign);
            dbCampaign = campaign;
        }
        else
        {
            dbCampaign.Name = campaign.Name;
            dbCampaign.Description = campaign.Description;
            dbCampaign.StartDate = campaign.StartDate;
            dbCampaign.EndDate = campaign.EndDate;
            dbCampaign.LastModifiedBy = campaign.LastModifiedBy;
            dbCampaign.LastModifiedDate = campaign.LastModifiedDate;
            dbCampaign.Contacts.Clear();
            foreach(var incoming in campaign.Contacts)
            {
                var existing = await dbcontext.Contact.FindAsync(incoming.Id);
                if(existing != null)
                    dbCampaign.Contacts.Add(existing);
            }
            dbCampaign = await UpdateAsync(dbCampaign);
        }

        await dbcontext.SaveChangesAsync();
        return dbCampaign;
    }
    

    public async Task<List<Campaign>> GetCampaignsForOrganisation(long OrganisationId)
    {
        var organisation = await dbcontext.Organizations.Include(x => x.Campaigns).SingleOrDefaultAsync(x => x.Id == OrganisationId);
        if (organisation != null)
        {
            return (List<Campaign>)organisation.Campaigns;
        }
        else
        {
            throw new Exception("You are not member of any Organisation");
        }
    }

    //public async task<campaign> getcampaignsformessagetemplate(long id)
    //{
    //    var campaignmessage = await dbcontext.campaigns.include(x => x.campaignmessagetemplates).singleordefaultasync(x => x.id == id);
    //    if (campaignmessage != null)
    //    {
    //        return campaignmessage;
    //    }
    //    else
    //    {
    //        throw new exception("something went wrong");
    //    }
    //}

    //public async Task<CampaignMessageTemplates> GetCampaignsMessageTemplateWithIncludes(long Id)
    //{
    //    var campaignmessage = await Context.CampaignMessageTemplates
    //        .Include(x => x.WhatsappTemplate)
    //        .Include(x => x.SmsTemplate)
    //        .Include(x => x.RcsTemplate)
    //        .Include(x => x.EmailTemplate)
    //        .Include(x => x.FacebookTemplate)
    //        .Include(x => x.InstagramTemplate)
    //        .SingleOrDefaultAsync(x => x.Id == Id);
    //    if (campaignmessage != null)
    //    {
    //        return campaignmessage;
    //    }
    //    else
    //    {
    //        throw new Exception("Something went wrong");
    //    }
    //}
    public async Task<List<Campaign>> GetCampaignsByIds(List<long?> campaignIds)
    {
        return await dbcontext.Campaigns
            .Where(c => campaignIds.Contains(c.Id))
            .ToListAsync();
    }

    public async Task<Campaign> DeleteCampaignById(long Id)
    {
        var campaign = _dbContext.Campaigns.FirstOrDefault(x => x.Id == Id);
        if (campaign != null)
        {
            campaign.IsDeleted = !campaign.IsDeleted;
            await UpdateAsync(campaign);
            return campaign;
        }
        else
        {
            throw new Exception("Invalid Campaign");
        }
    }

}
