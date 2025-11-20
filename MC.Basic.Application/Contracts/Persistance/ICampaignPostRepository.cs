
using MC.Basic.Domains.Entities;

namespace MC.Basic.Application.Contracts.Persistance;

    public interface ICampaignPostRepository : IAsyncRepository<CampaignPost>
    {
        Task<CampaignPost> CreateUpdateCampaignPost(CampaignPost data);
        Task<List<CampaignPost>> GetMessageTemplatesForOrganisation(long OrganisationId);
    Task<CampaignPost> DeleteCampaignPost(long id);
    }

