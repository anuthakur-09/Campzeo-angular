using MC.Basic.Domains.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Domains.Entities
{
    public class JobSetting : AuditableEntity
    {
        public string? JobId { get; set; }
        public string? CronExpression { get; set; }
        public bool IsEnabled { get; set; }
    }

}
