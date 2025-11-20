using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Persistance.Repositories
{
    public class LogsRepository : ILogsRepository
    {
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly BasicDbContext _basicDbContext;
        public LogsRepository(IHttpContextAccessor contextAccessor, BasicDbContext basicDbContext)
        {
            _basicDbContext = basicDbContext;
            _contextAccessor = contextAccessor;
        }
        public async Task<IReadOnlyList<LogEvents>> ListAllAsync()
        {
            return await _basicDbContext.LogEvents.ToListAsync();
        }
        public async Task<ListResponse<List<LogEvents>>> GetPagedRecords(
            Expression<Func<LogEvents, bool>> filter,
            int pageSize = 10,
            int pageNumber = 1,
            string searchText = "",
            string sortBy = "",
            bool sortDesc = false)
        {
            try
            {
                IQueryable<LogEvents> query = _basicDbContext.Set<LogEvents>().Where(filter);

                // Filtering by searchText
                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    var parameter = Expression.Parameter(typeof(LogEvents), "x");
                    var searchExpressions = new List<Expression>();

                    foreach (var prop in typeof(LogEvents).GetProperties().Where(p => p.PropertyType == typeof(string)))
                    {
                        var propertyAccess = Expression.Property(parameter, prop);
                        var nullCheck = Expression.NotEqual(propertyAccess, Expression.Constant(null, typeof(string)));

                        var toLowerCall = Expression.Call(propertyAccess, nameof(string.ToLower), null);
                        var containsCall = Expression.Call(toLowerCall,
                            nameof(string.Contains),
                            null,
                            Expression.Constant(searchText.ToLower()));

                        var fullExpression = Expression.AndAlso(nullCheck, containsCall);
                        searchExpressions.Add(fullExpression);
                    }

                    if (searchExpressions.Any())
                    {
                        var finalExpression = searchExpressions.Aggregate((acc, next) => Expression.OrElse(acc, next));
                        var lambda = Expression.Lambda<Func<LogEvents, bool>>(finalExpression, parameter);
                        query = query.Where(lambda);
                    }
                }

                // Sorting
                if (!string.IsNullOrWhiteSpace(sortBy))
                {
                    var property = typeof(LogEvents).GetProperty(sortBy, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                    if (property != null)
                    {
                        var parameter = Expression.Parameter(typeof(LogEvents), "x");
                        var propertyAccess = Expression.MakeMemberAccess(parameter, property);
                        var orderByExp = Expression.Lambda(propertyAccess, parameter);

                        string methodName = sortDesc ? "OrderByDescending" : "OrderBy";

                        var resultExp = Expression.Call(typeof(Queryable), methodName,
                            new Type[] { typeof(LogEvents), property.PropertyType },
                            query.Expression, Expression.Quote(orderByExp));

                        query = query.Provider.CreateQuery<LogEvents>(resultExp);
                    }
                }

                var count = await query.CountAsync();
                var records = await query
                    .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                    .ToListAsync();

                return new ListResponse<List<LogEvents>>(records, count);
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<ListResponse<List<LogEvents>>> GetPagedRecordList(
            Expression<Func<LogEvents, bool>> filter,
            int pageSize,
            int pageNumber,
            string MessageSearchText,
            string LevelSearchText,
            string ExceptionSearchText,
            string sortBy,
            string date,
            bool sortDesc)
        {
            try
            {
                pageSize = pageSize <= 0 ? 10 : pageSize;
                pageNumber = pageNumber <= 0 ? 1 : pageNumber;

                var query = _basicDbContext.Set<LogEvents>().AsQueryable();
                if (filter != null)
                {
                    query = query.Where(filter);
                }
                bool hasAnyFilter =
                    !string.IsNullOrWhiteSpace(MessageSearchText) ||
                    !string.IsNullOrWhiteSpace(LevelSearchText) ||
                    !string.IsNullOrWhiteSpace(ExceptionSearchText) || 
                    !string.IsNullOrWhiteSpace(date);

                if (hasAnyFilter)
                {
                    DateTime.TryParse(date, out var parsedDate);
                    var startOfDay = parsedDate.Date;
                    var endOfDay = parsedDate.Date.AddDays(1);

                    if (!string.IsNullOrWhiteSpace(MessageSearchText))
                    {
                        query = query.Where(x => x.Message != null && x.Message.Contains(MessageSearchText));
                    }

                    if (!string.IsNullOrWhiteSpace(LevelSearchText))
                    {
                        query = query.Where(x => x.Level != null && x.Level.Contains(LevelSearchText));
                    }

                    if (!string.IsNullOrWhiteSpace(ExceptionSearchText))
                    {
                        query = query.Where(x => x.Exception != null && x.Exception.Contains(ExceptionSearchText));
                    }

                    if (!string.IsNullOrWhiteSpace(date))
                    {
                        query = query.Where(x => x.TimeStamp.HasValue &&
                                                 x.TimeStamp.Value >= startOfDay &&
                                                 x.TimeStamp.Value < endOfDay);
                    }
                }

                // Sorting
                query = sortBy switch
                {
                    "Level" => sortDesc ? query.OrderByDescending(x => x.Level) : query.OrderBy(x => x.Level),
                    "TimeStamp" => sortDesc ? query.OrderByDescending(x => x.TimeStamp) : query.OrderBy(x => x.TimeStamp),
                    _ => query.OrderByDescending(x => x.TimeStamp)
                };

                var totalCount = await query.CountAsync();
                var records = await query
                .Select(x => new LogEvents
                {
                    Id = x.Id,
                    Message = x.Message,
                    TimeStamp = x.TimeStamp,
                    Level = x.Level,
                    Exception = x.Exception
                })
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();


                return new ListResponse<List<LogEvents>>(records, totalCount);
            }
            catch (Exception ex)
            {
                throw new Exception("Error while fetching paged logs", ex);
            }
        }



    }
}
