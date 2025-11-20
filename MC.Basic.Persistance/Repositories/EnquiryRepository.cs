using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Domains.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Persistance.Repositories
{
    public class EnquiryRepository : BaseRepository<Enquiry>, IEnquiryRepository
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        BasicDbContext dbcontext;
        public EnquiryRepository(BasicDbContext context, IHttpContextAccessor httpContextAccessor) : base(context)
        {
            dbcontext = context;
            _httpContextAccessor = httpContextAccessor;
        }

    }
}
