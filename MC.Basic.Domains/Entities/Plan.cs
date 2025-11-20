using MC.Basic.Domains.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Domains.Entities
{
    public class Plan : AuditableEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string BillingCycle { get; set; } 
        public string Features { get; set; }
        public string UsageLimits { get; set; } 
        public bool IsActive { get; set; }
        public bool AutoRenew { get; set; } = false;

    }
}
