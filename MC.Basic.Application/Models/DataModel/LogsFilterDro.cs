using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Models.DataModel
{
    public class LogsFilterDro
    {
        public int PageSize { get; set; } = 10;
        public int PageNumber { get; set; } = 1;
        public string MessageSearchText { get; set; } = "";
        public string ExceptionSearchText { get; set; } = "";
        public string LevelSearchText { get; set; } = "";
        public string SortBy { get; set; } = "";
        public bool SortDesc { get; set; } = false;
        public string Date { get; set; } = "";
    }
}
