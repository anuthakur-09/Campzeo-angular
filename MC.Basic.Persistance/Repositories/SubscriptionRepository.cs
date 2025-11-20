using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Persistance.Repositories
{
    public class SubscriptionRepository:  BaseRepository<Subscription>, ISubscriptionRepository
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        BasicDbContext dbcontext;
        public SubscriptionRepository(BasicDbContext context, IHttpContextAccessor httpContextAccessor) : base(context)
        {
            dbcontext = context;
            _httpContextAccessor = httpContextAccessor;
        }
    }
}
