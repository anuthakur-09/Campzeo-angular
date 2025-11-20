using System;

namespace MC.Basic.Domains.Entities
{
    public class PaymentRecord
    {
        public int Id { get; set; }

        // Nullable for recharge payments
        public long? EnquiryId { get; set; }

        // Nullable for recharge payments
        public long? OrganisationId { get; set; }

        public string OrderId { get; set; }
        public string? PaymentId { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } // created, success, failed
        public DateTime CreatedDate { get; set; }
        public DateTime? PaidDate { get; set; }
    }
}
