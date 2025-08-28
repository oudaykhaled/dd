using DigitalDefender.Application.Logging;
using DigitalDefender.Domain.Models;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Core;
using DigitalDefender.Infrastructure.Models;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;

namespace DigitalDefender.Application.Services
{
    public class ActivityService : BaseService, IActivityService
    {
        private readonly ICache _cache;
        private const string CacheKey = "ACTIVITIES";

        public ActivityService(IUnitOfWork unitOfWork, ILogEngine logEngine, ICache cache,  IConfiguration configuration)
            : base(unitOfWork, logEngine, configuration)
        {
            _cache = cache;
        }

        public async Task<long> Count(BaseRequest request)
        {
            long response = 0;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (!_cache.TryGetValue<long>(CacheKey, out response))
                {
                    var IsDeletedfilter = Builders<Activity>.Filter.Eq(x => x.IsDeleted, false);
                    var query = IsDeletedfilter;
                    response = await _unitOfWork.GetRepository<Activity>().FindAsQueryAble(query).CountDocumentsAsync();
                    _cache.Set<long>(CacheKey, response, TimeSpan.FromMinutes(10).TotalSeconds);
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


        public async Task<ActivityResponse> Get(GetActivityRequest request)
        {
            ActivityResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var activity = _unitOfWork.GetRepository<Activity>().Find(x => x.ActivityGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (activity != null)
                    {
                        response = new ActivityResponse();
                        response.Guid = activity.ActivityGuid;
                        response.Link = activity.Link;
                        response.PostLink = activity.PostLink;
                        response.Attachment = activity.Attachment;
                        response.TypeValue = activity.Type;
                        response.SocialTypeValue = activity.SocialType;
                        response.Type = Enum.GetName(typeof(PostType), activity.Type);
                        response.SocialType = Enum.GetName(typeof(SocialType), activity.SocialType);

                        var user = _unitOfWork.GetRepository<User>().Find(x => x.UserGuid == activity.UserGuid).FirstOrDefault();
                        if (user != null)
                        {
                            response.User = new UserResponse();
                            response.User.Guid = user.UserGuid;
                            response.User.Role = user.Role;
                            response.User.Email = user.Email;
                            response.User.Device = user.Device;
                        }

                        var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == activity.PostGuid).FirstOrDefault();
                        if (post != null)
                        {
                            response.Post = new PostResponse();
                            response.Post.Guid = post.PostGuid;
                            response.Post.Link = post.Link;
                            response.Post.SocialType = Enum.GetName(typeof(SocialType), post.SocialType);
                            response.Post.SocialTypeValue = post.SocialType;
                            response.Post.Type = Enum.GetName(typeof(PostType), post.Type);
                            response.Post.TypeValue = post.Type;
                            response.Post.CreatedOn = post.CreatedOn;
                        }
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

        public async Task<GetAllActivityResponse> GetAll(GetAllActivityRequest request)
        {
            GetAllActivityResponse response = new GetAllActivityResponse();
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

                var IsDeletedfilter = Builders<Activity>.Filter.Eq(x => x.IsDeleted, false);
                var query = IsDeletedfilter;

                var activities = _unitOfWork.GetRepository<Activity>().Find(query, pageIndex: request.PageNumber, size: request.PageSize);
                if (activities != null)
                {
                    response.TotalCount = await _unitOfWork.GetRepository<Activity>().FindAsQueryAble(query).CountDocumentsAsync();

                    response.Activities = activities.Select(x => new ActivityResponse()
                    {
                        Guid = x.ActivityGuid,
                        CreatedOn = x.CreatedOn,
                        PostLink = x.PostLink,
                        TypeValue = x.Type,
                        SocialType = Enum.GetName(typeof(SocialType), x.SocialType),
                        Type = Enum.GetName(typeof(PostType), x.Type),
                        SocialTypeValue = x.SocialType,
                        Attachment = x.Attachment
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

        public async Task<CreateUpdateActivityResponse> Create(CreateActivityRequest request)
        {
            CreateUpdateActivityResponse response = new CreateUpdateActivityResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                Console.WriteLine($"[ACTIVITY DEBUG] Create called - Post: {request.PostGuid}, User: {request.UserGuid}, Type: {request.Type}, SocialType: {request.SocialType}, Attachment: {request.Attachment ?? "NULL"}");
                
                if (Enum.IsDefined(typeof(PostType), request.Type)
                    && Enum.IsDefined(typeof(SocialType), request.SocialType)
                    && request.PostGuid != Guid.Empty
                    && request.UserGuid != Guid.Empty)
                {
                    Console.WriteLine($"[ACTIVITY DEBUG] Validation passed, looking for post: {request.PostGuid}");
                    
                    var post = _unitOfWork.GetRepository<Post>().Find(x => x.PostGuid == request.PostGuid).FirstOrDefault();
                    if (post != null)
                    {
                        Console.WriteLine($"[ACTIVITY DEBUG] Post found: {post.PostGuid}, checking for existing activity");
                        
                        Activity activity = _unitOfWork.GetRepository<Activity>().Find(x => x.UserGuid == request.UserGuid && x.PostGuid == request.PostGuid).FirstOrDefault();
                        if (activity == null)
                        {
                            Console.WriteLine($"[ACTIVITY DEBUG] No existing activity found, creating new activity");
                            
                            activity = new Activity();
                            activity.ActivityGuid = Guid.NewGuid();
                            activity.Link = request.Link;
                            activity.PostLink = post.Link;
                            activity.Type = request.Type;
                            activity.SocialType = request.SocialType;
                            activity.CreatedOn = DateTime.UtcNow;
                            activity.Attachment = request.Attachment;
                            activity.UserGuid = request.UserGuid;
                            activity.PostGuid = request.PostGuid;

                            Console.WriteLine($"[ACTIVITY DEBUG] Inserting activity - GUID: {activity.ActivityGuid}, Attachment: {activity.Attachment ?? "NULL"}");
                            await _unitOfWork.GetRepository<Activity>().InsertAsync(activity);
                            Console.WriteLine($"[ACTIVITY SUCCESS] Activity inserted successfully");
                        }
                        else
                        {
                            Console.WriteLine($"[ACTIVITY DEBUG] Existing activity found: {activity.ActivityGuid}, Attachment: {activity.Attachment ?? "NULL"}");
                        }

                        response.Guid = activity.ActivityGuid;
                        
                        Console.WriteLine($"[ACTIVITY SUCCESS] Activity created/found - GUID: {response.Guid}");
                    }
                    else
                    {
                        Console.WriteLine($"[ACTIVITY ERROR] Post not found: {request.PostGuid}");
                        throw new InvalidOperationException($"Post not found: {request.PostGuid}");
                    }
                }
                else
                {
                    var errorMsg = $"ACTIVITY CREATE FAILED: Invalid parameters - PostType: {request.Type}, SocialType: {request.SocialType}, PostGuid: {request.PostGuid}, UserGuid: {request.UserGuid}";
                    Console.WriteLine($"[ACTIVITY ERROR] {errorMsg}");
                    throw new InvalidOperationException(errorMsg);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ACTIVITY ERROR] Exception in Create: {ex.Message}");
                Console.WriteLine($"[ACTIVITY ERROR] Stack trace: {ex.StackTrace}");
                logModel.ExceptionLog(ex);
                throw; // Re-throw to ensure caller sees the error
            }
            finally
            {
                logModel.EndLog();
            }
            return response;
        }

        public async Task<DeleteActivityResponse> Delete(DeleteActivityRequest request)
        {
            DeleteActivityResponse response = new DeleteActivityResponse();
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = request;
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                if (request.Guid != Guid.Empty)
                {
                    var activity = _unitOfWork.GetRepository<Activity>().Find(x => x.ActivityGuid == request.Guid
                    && !x.IsDeleted).FirstOrDefault();
                    if (activity != null)
                    {
                        var updateDefinition = Builders<Activity>.Update.Set(x => x.IsDeleted, true);
                        var Identityfilter = Builders<Activity>.Filter.Eq(x => x.Identity, activity.Identity);

                        await _unitOfWork.GetRepository<Activity>().UpdateAsync(Identityfilter, updateDefinition);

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

        public async Task<SearchActivityResponse> Search(SearchActivityRequest request)
        {
            SearchActivityResponse response = new SearchActivityResponse();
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

                var IsDeletedfilter = Builders<Activity>.Filter.Eq(x => x.IsDeleted, false);
                var query = IsDeletedfilter;

                if (request.Type.HasValue)
                {
                    var Typefilter = Builders<Activity>.Filter.Eq(x => x.Type, request.Type.Value);
                    query = query & Typefilter;
                }

                if (request.SocialType.HasValue)
                {
                    var SocialTypefilter = Builders<Activity>.Filter.Eq(x => x.SocialType, request.SocialType.Value);
                    query = query & SocialTypefilter;
                }

                SortDefinition<Activity> sortDefinition = Builders<Activity>.Sort.Descending(x => x.CreatedOn);

                switch (request.DateDir)
                {
                    case OrderType.asc:
                        sortDefinition = Builders<Activity>.Sort.Ascending(x => x.CreatedOn);
                        break;
                }

                var users = _unitOfWork.GetRepository<Activity>().Find(query, sortDefinition, pageIndex: request.PageNumber, size: request.PageSize);
                if (users != null)
                {
                    response.TotalCount = await _unitOfWork.GetRepository<Activity>().FindAsQueryAble(query).CountDocumentsAsync();

                    response.Activities = users.Select(x => new ActivityResponse()
                    {
                        Guid = x.ActivityGuid,
                        PostLink = x.PostLink,
                        Post = new PostResponse()
                        {
                            Guid = x.PostGuid,
                        },
                        User = new UserResponse()
                        {
                            Guid = x.UserGuid
                        },
                        SocialType = Enum.GetName(typeof(SocialType), x.SocialType),
                        SocialTypeValue = x.SocialType,
                        Type = Enum.GetName(typeof(PostType), x.Type),
                        TypeValue = x.Type,
                        Link = x.Link,
                        Attachment = x.Attachment,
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

        public async Task<ActivityResponse> GetByPostAndUser(Guid postGuid, Guid userGuid)
        {
            ActivityResponse response = null;
            var logModel = new LogModel<dynamic, dynamic>(_logEngine);
            logModel.Input = new { PostGuid = postGuid, UserGuid = userGuid };
            logModel.Output = response;
            logModel.BeginLog();

            try
            {
                Console.WriteLine($"[ACTIVITY DEBUG] Searching for activity - Post: {postGuid}, User: {userGuid}");
                
                var activity = _unitOfWork.GetRepository<Activity>().Find(x => 
                    x.PostGuid == postGuid && 
                    x.UserGuid == userGuid && 
                    !x.IsDeleted).FirstOrDefault();
                    
                if (activity != null)
                {
                    Console.WriteLine($"[ACTIVITY DEBUG] Found activity: {activity.ActivityGuid}, Attachment: {activity.Attachment ?? "NULL"}");
                    
                    response = new ActivityResponse();
                    response.Guid = activity.ActivityGuid;
                    response.Link = activity.Link;
                    response.PostLink = activity.PostLink;
                    response.Attachment = activity.Attachment;
                    response.TypeValue = activity.Type;
                    response.SocialTypeValue = activity.SocialType;
                    response.Type = Enum.GetName(typeof(PostType), activity.Type);
                    response.SocialType = Enum.GetName(typeof(SocialType), activity.SocialType);
                    response.CreatedOn = activity.CreatedOn;
                }
                else
                {
                    Console.WriteLine($"[ACTIVITY DEBUG] No activity found for Post: {postGuid}, User: {userGuid}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ACTIVITY ERROR] Exception in GetByPostAndUser: {ex.Message}");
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
