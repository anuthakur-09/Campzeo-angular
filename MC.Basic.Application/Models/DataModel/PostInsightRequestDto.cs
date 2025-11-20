using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Models.DataModel
{
    public class PostInsightRequestDto
    {
        public string PostId { get; set; }
        public string Platform { get; set; }
        public string AccessToken { get; set; }
    }
}
