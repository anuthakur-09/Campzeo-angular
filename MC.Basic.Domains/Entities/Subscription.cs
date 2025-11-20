using MC.Basic.Domains.Common;
using System;
using System.Collections.Generic;

namespace MC.Basic.Domains.Entities
{
    public class Subscription : AuditableEntity
    {
        public long Id { get; set; }

        public Organisation? Organisation { get; set; }
        public long OrganisationId { get; set; }

        public long? PlanId { get; set; }
        public Plan? Plan { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public string Status { get; set; }  

        public DateTime? RenewalDate { get; set; }

        public bool IsTrial { get; set; } = false;

        public DateTime? TrialStartDate { get; set; }

        public DateTime? TrialEndDate { get; set; }

        public string UsageDate { get; set; }

        public bool AutoRenew { get; set; } = false;

        public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    }
}
