using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Domains.Entities
{
    public class Notification
    {
        public int Id { get; set; }
        public string Message { get; set; }
        public bool IsSuccess { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? Type { get; set; }
        [ForeignKey("Campaign")]
        public long? CampaignId { get; set; }
        public Campaign? Campaign { get; set; }
        public string? Platform { get; set; }
        public bool  IsRead { get; set; }
        public bool IsDelete { get; set; }
        public long? OrgId { get; set; }
        public long? ReferenceId { get; set; }
        public string? Category { get; set; }

    }
}