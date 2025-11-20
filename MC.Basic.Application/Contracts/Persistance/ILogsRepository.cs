using MC.Basic.Application.Models.DataModel;
using MC.Basic.Domains.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Contracts.Persistance
{
    public interface ILogsRepository
    {
        Task<IReadOnlyList<LogEvents>> ListAllAsync();

        Task<ListResponse<List<LogEvents>>> GetPagedRecords(
            Expression<Func<LogEvents, bool>> filter,
            int pageSize = 10,
            int pageNumber = 1,
            string searchText = "",
            string sortBy = "",
            bool sortDesc = false);

        Task<ListResponse<List<LogEvents>>> GetPagedRecordList(
            Expression<Func<LogEvents, bool>> filter,
            int pageSize,
            int pageNumber,
            string MessageSearchText,
            string LevelSearchText,
            string ExceptionSearchText,
            string sortBy,
            string date,
            bool sortDesc);
    }
}
