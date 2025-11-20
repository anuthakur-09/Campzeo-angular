using MC.Basic.Application.Models.Post;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Contracts.Infrasructure
{
    public interface ISocialMediaService
    {
        Task<string> PostToFacbook(PostData post);
    }
}
