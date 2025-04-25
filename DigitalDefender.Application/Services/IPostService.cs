using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public interface IPostService
    {
        Task<CreateUpdatePostResponse> CMSCreate(CreatePostRequest request);
        Task<CreateUpdatePostResponse> Review(ReviewPostRequest request);
        Task<CreateUpdatePostResponse> Create(CreatePostRequest request);
        Task<CreateUpdatePostResponse> Update(UpdatePostRequest request);
        Task<EditPostLinkResponse> EditLink(EditPostLinkRequest request);
        Task<PostResponse> Get(GetPostRequest request);
        Task<PostResponse> Random(PostRandomRequest request);
        Task<SearchPostResponse> Search(SearchPostRequest request);
        Task<DeletePostResponse> Delete(DeletePostRequest request);
        Task<List<SocialTypeResponse>> GetAllSocialType(BaseRequest request);
        Task<List<PostTypeResponse>> GetAllPostType(BaseRequest request);
        Task<ModeratePostResponse> Moderate(ModeratePostRequest request);
        Task<ActivateDeactivatePostResponse> ActivateDeactivate(ActivateDeactivatePostRequest request);
    }
}
