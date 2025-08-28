using DigitalDefender.Application.Logging;
using DigitalDefender.Domain.Models;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Core;
using DigitalDefender.Infrastructure.Models;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public class PostService : BaseService, IPostService
    {
        public PostService(IUnitOfWork unitOfWork, ILogEngine logEngine, IConfiguration configuration)
            : base(unitOfWork, logEngine, configuration)
        {
        }

        public async Task<CreateUpdatePostResponse> CMSCreate(CreatePostRequest request)
        {
            CreateUpdatePostResponse response = new CreateUpdatePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (!string.IsNullOrWhiteSpace(request.Link)
                    && Enum.IsDefined(typeof(SocialType), request.SocialType)
                    && Enum.IsDefined(typeof(PostType), request.Type))
                {
                    Post post = _unitOfWork.GetRepository<Post>().Find(x => x.Link == request.Link
                    && x.SocialType == request.SocialType
                    && x.Type == request.Type
                    && !x.IsDeleted).FirstOrDefault();
                    if (post == null)
                    {
                        post = new Post();
                        post.Link = request.Link;
                        post.Type = request.Type;
                        post.Attachment = request.Attachment;
                        post.Comments = request.Comments;
                        post.SocialType = request.SocialType;
                        post.UserGuid = request.UserGuid;
                        post.PostGuid = Guid.NewGuid();
                        post.CreatedOn = DateTime.UtcNow;
                        post.IsActive = true;
                        post.StatusID = (int)PostStatus.APPROVED;

                        await _unitOfWork.GetRepository<Post>().InsertAsync(post);

                        response.Guid = post.PostGuid;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<CreateUpdatePostResponse> Review(ReviewPostRequest request)
        {
            CreateUpdatePostResponse response = new CreateUpdatePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty
                    && !string.IsNullOrWhiteSpace(request.Link))
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        var updateDefinition = Builders<Post>.Update
                            .Set(x => x.ModifiedOn, DateTime.UtcNow)
                            .Set(x => x.Type, request.Type)
                            .Set(x => x.SocialType, request.SocialType)
                            .Set(x => x.Comments, request.Comments)
                            .Set(x => x.Link, request.Link);

                        int statusID = (int)PostStatus.APPROVED;
                        if (request.Rejected)
                            statusID = (int)PostStatus.REJECTED;

                        updateDefinition = updateDefinition.Set(x => x.StatusID, statusID);

                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, post.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, updateDefinition);
                        response.Guid = post.PostGuid;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<CreateUpdatePostResponse> Create(CreatePostRequest request)
        {
            CreateUpdatePostResponse response = new CreateUpdatePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (!string.IsNullOrWhiteSpace(request.Link)
                    && Enum.IsDefined(typeof(SocialType), request.SocialType)
                    && Enum.IsDefined(typeof(PostType), request.Type))
                {
                    Post post = _unitOfWork.GetRepository<Post>().Find(x => x.Link == request.Link
                    && x.SocialType == request.SocialType
                    && x.Type == request.Type
                    && !x.IsDeleted).FirstOrDefault();
                    if (post == null)
                    {
                        post = new Post();
                        post.Link = request.Link;
                        post.Type = request.Type;
                        post.Attachment = request.Attachment;
                        post.Comments = request.Comments;
                        post.SocialType = request.SocialType;
                        post.UserGuid = request.UserGuid;
                        post.PostGuid = Guid.NewGuid();
                        post.CreatedOn = DateTime.UtcNow;
                        post.IsActive = true;
                        post.StatusID = (int)PostStatus.PENDING;

                        await _unitOfWork.GetRepository<Post>().InsertAsync(post);

                        response.Guid = post.PostGuid;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<CreateUpdatePostResponse> Update(UpdatePostRequest request)
        {
            CreateUpdatePostResponse response = new CreateUpdatePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty
                    && !string.IsNullOrWhiteSpace(request.Link))
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        Console.WriteLine($"[POST UPDATE] Updating post {request.Guid} with attachment: {request.Attachment ?? "NULL"}");
                        
                        var updateDefinition = Builders<Post>.Update
                            .Set(x => x.ModifiedOn, DateTime.UtcNow)
                            .Set(x => x.Type, request.Type)
                            .Set(x => x.SocialType, request.SocialType)
                            .Set(x => x.Comments, request.Comments)
                            .Set(x => x.Link, request.Link)
                            .Set(x => x.Attachment, request.Attachment);
                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, post.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, updateDefinition);
                        Console.WriteLine($"[POST UPDATE] Successfully updated post {request.Guid}");
                        response.Guid = post.PostGuid;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<EditPostLinkResponse> EditLink(EditPostLinkRequest request)
        {
            EditPostLinkResponse response = new EditPostLinkResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty
                    && !string.IsNullOrWhiteSpace(request.Link))
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        var updateDefinition = Builders<Post>.Update
                            .Set(x => x.ModifiedOn, DateTime.UtcNow)
                            .Set(x => x.Link, request.Link);

                        if (string.IsNullOrWhiteSpace(post.OriginalLink))
                        {
                            updateDefinition = updateDefinition.Set(x => x.OriginalLink, post.Link);
                        }

                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, post.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, updateDefinition);
                        response.Guid = post.PostGuid;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<PostResponse> Get(GetPostRequest request)
        {
            PostResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        response = new PostResponse();
                        response.Guid = post.PostGuid;
                        response.Link = post.Link;
                        response.SocialType = Enum.GetName(typeof(SocialType), post.SocialType);
                        response.SocialTypeValue = post.SocialType;
                        response.Type = Enum.GetName(typeof(PostType), post.Type);
                        response.TypeValue = post.Type;
                        response.Attachment = post.Attachment;
                        response.Comments = post.Comments;
                        response.StatusID = post.StatusID;
                        response.CreatedOn = post.CreatedOn;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<PostResponse> Random(PostRandomRequest request)
        {
            PostResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (Enum.IsDefined(typeof(SocialType), request.SocialType))
                {
                    List<Guid> postGuidCollection = new List<Guid>();

                    var activities = _unitOfWork.GetRepository<Activity>().Find(x => x.UserGuid == request.UserGuid
                                                                            && x.SocialType == request.SocialType
                                                                            && x.Type == request.PostType).ToList();
                    if (activities != null)
                    {
                        postGuidCollection = activities.Select(x => x.PostGuid).ToList();
                    }

                    var IsDeletedfilter = Builders<Post>.Filter.Eq(x => x.IsDeleted, false);
                    var IsActivefilter = Builders<Post>.Filter.Eq(x => x.IsActive, true);
                    var StatusIDfilter = Builders<Post>.Filter.Eq(x => x.StatusID, (int)PostStatus.APPROVED);
                    var SocialTypefilter = Builders<Post>.Filter.Eq(x => x.SocialType, request.SocialType);
                    var PostTypefilter = Builders<Post>.Filter.Eq(x => x.Type, request.PostType);

                    var query = IsActivefilter & IsDeletedfilter & StatusIDfilter & PostTypefilter & SocialTypefilter;

                    /*if (request.PostType != (int)PostType.Post)
                    {
                        var SocialTypefilter = Builders<Post>.Filter.Eq(x => x.SocialType, request.SocialType);
                        query = query & SocialTypefilter;
                    }*/

                    if (postGuidCollection.Any())
                    {
                        var PostGuidfilter = Builders<Post>.Filter.Not(Builders<Post>.Filter.In(x => x.PostGuid, postGuidCollection));
                        query = query & PostGuidfilter;
                    }

                    var posts = _unitOfWork.GetRepository<Post>().Random(query);
                    if (posts != null)
                    {
                        response = posts.Select(x => new PostResponse()
                        {
                            Guid = x.PostGuid,
                            Link = x.Link,
                            SocialType = Enum.GetName(typeof(SocialType), x.SocialType),
                            SocialTypeValue = x.SocialType,
                            Type = Enum.GetName(typeof(PostType), x.Type),
                            TypeValue = x.Type,
                            Attachment = x.Attachment,
                            Comments = x.Comments != null ? x.Comments.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() : x.Comments,
                        }).FirstOrDefault();
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<SearchPostResponse> Search(SearchPostRequest request)
        {
            SearchPostResponse response = new SearchPostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.PageSize <= 0)
                    request.PageSize = 10;

                if (request.PageNumber <= 0)
                    request.PageNumber = 1;

                var IsDeletedfilter = Builders<Post>.Filter.Eq(x => x.IsDeleted, false);
                var StatusIDfilter = Builders<Post>.Filter.Eq(x => x.StatusID, request.StatusID);
                var query = IsDeletedfilter & StatusIDfilter;

                if (request.Type.HasValue)
                {
                    var Typefilter = Builders<Post>.Filter.Eq(x => x.Type, request.Type.Value);
                    query = query & Typefilter;
                }

                if (request.SocialType.HasValue)
                {
                    var SocialTypefilter = Builders<Post>.Filter.Eq(x => x.SocialType, request.SocialType.Value);
                    query = query & SocialTypefilter;
                }

                if (request.IsActive.HasValue)
                {
                    var IsActivefilter = Builders<Post>.Filter.Eq(x => x.IsActive, request.IsActive.Value);
                    query = query & IsActivefilter;
                }

                SortDefinition<Post> sortDefinition = Builders<Post>.Sort.Descending(x => x.CreatedOn);

                switch (request.DateDir)
                {
                    case OrderType.asc:
                        sortDefinition = Builders<Post>.Sort.Ascending(x => x.CreatedOn);
                        break;
                }

                var users = _unitOfWork.GetRepository<Post>().Find(query, sortDefinition, pageIndex: request.PageNumber, size: request.PageSize);
                if (users != null)
                {
                    response.TotalCount = await _unitOfWork.GetRepository<Post>().FindAsQueryAble(query).CountDocumentsAsync();

                    response.Posts = users.Select(x => new PostResponse()
                    {
                        Guid = x.PostGuid,
                        Thumbnail = x.Thumbnail,
                        IsActive = x.IsActive,
                        SocialType = Enum.GetName(typeof(SocialType), x.SocialType),
                        SocialTypeValue = x.SocialType,
                        Type = Enum.GetName(typeof(PostType), x.Type),
                        TypeValue = x.Type,
                        Link = x.Link,
                        CreatedOn = x.CreatedOn,
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<DeletePostResponse> Delete(DeletePostRequest request)
        {
            DeletePostResponse response = new DeletePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        var updateDefinition = Builders<Post>.Update.Set(x => x.IsDeleted, true);
                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, post.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, updateDefinition);

                        response.Success = true;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }


        public async Task<ModeratePostResponse> Moderate(ModeratePostRequest request)
        {
            ModeratePostResponse response = new ModeratePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        int statusID = (int)PostStatus.REJECTED;
                        if (request.IsApproved)
                            statusID = (int)PostStatus.APPROVED;

                        var StatusIDDefinition = Builders<Post>.Update.Set(x => x.StatusID, statusID);
                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, post.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, StatusIDDefinition);

                        response.Success = true;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<ActivateDeactivatePostResponse> ActivateDeactivate(ActivateDeactivatePostRequest request)
        {
            ActivateDeactivatePostResponse response = new ActivateDeactivatePostResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.Guid && !x.IsDeleted).FirstOrDefault();
                    if (post != null)
                    {
                        var StatusIDDefinition = Builders<Post>.Update.Set(x => x.IsActive, !post.IsActive).Set(x => x.ModifiedOn, DateTime.UtcNow);
                        var Identityfilter = Builders<Post>.Filter.Eq(x => x.Identity, post.Identity);

                        await _unitOfWork.GetRepository<Post>().UpdateAsync(Identityfilter, StatusIDDefinition);

                        response.Success = true;
                    }
                }
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<List<SocialTypeResponse>> GetAllSocialType(BaseRequest request)
        {
            List<SocialTypeResponse> response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                response = Enum.GetNames(typeof(SocialType))
                    .Select(x => new SocialTypeResponse()
                    {
                        Name = x,
                        Id = (int)(SocialType)Enum.Parse(typeof(SocialType), x)
                    }).ToList();
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<List<PostTypeResponse>> GetAllPostType(BaseRequest request)
        {
            List<PostTypeResponse> response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                response = Enum.GetNames(typeof(PostType))
                    .Select(x => new PostTypeResponse()
                    {
                        Name = x,
                        Id = (int)(PostType)Enum.Parse(typeof(PostType), x)
                    }).ToList();
            }
            catch (Exception ex)
            {
                logModel.ExceptionLog(ex);
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }
    }
}
