using MC.Basic.Domains.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Domains.Entities
{
    public class Enquiry: AuditableEntity
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public string Moblie { get; set; }
        public string EnquiryText { get; set; }
        public string OrganisationName { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
     
    }
}
