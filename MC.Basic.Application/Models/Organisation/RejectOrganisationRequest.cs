namespace MC.Basic.Application.Models.Organisation
{
    public class RejectOrganisationRequest
    {
        public long OrganisationId { get; set; }
        public string Reason { get; set; }
    }
}