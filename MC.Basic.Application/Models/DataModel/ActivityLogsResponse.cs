using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Models.DataModel
{
    public class ActivityLogsResponse
    {
        public string id { get; set; }
        public string eventType { get; set; }
        public string recipient { get; set; }
        public DateTime timeStamp { get; set; }
        public string postTitle { get; set; }
        public string postDescription { get; set; }
    }
    public class ActivityLogsRequest
    {
        public string platform { get; set; }
        public string accessToken { get; set; }
    }
}
