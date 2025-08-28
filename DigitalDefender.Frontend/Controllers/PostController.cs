using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Domain.Models;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Filters;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Frontend.Models;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;

namespace DigitalDefender.Frontend.Controllers
{
    public class PostController : CMSBaseController
    {
        private readonly IPostService _postService;
        private readonly IMediaService _mediaService;
        private readonly ISocialEmbedHelper _socialEmbedHelper;

        public PostController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IPostService postService,
            IMediaService mediaService,
            ISocialEmbedHelper socialEmbedHelper)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _postService = postService;
            _mediaService = mediaService;
            _socialEmbedHelper = socialEmbedHelper;
        }

        [Route("Post")]
        [Route("Post/Approved")]
        public async Task<IActionResult> Index()
        {
            await FillPostViewBag();
            return View();
        }

        [Route("Post/Rejected")]
        public async Task<IActionResult> Rejected()
        {
            await FillPostViewBag();
            return View();
        }

        [Route("Post/Pending")]
        public async Task<IActionResult> Pending()
        {
            await FillPostViewBag();
            return View();
        }

        //[HttpPost, DisableRequestSizeLimit, RequestFormLimits(MultipartBodyLengthLimit = Int32.MaxValue, ValueLengthLimit = Int32.MaxValue)]
        [HttpPost]
        [RequestSizeLimit(100 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 100 * 1024 * 1024)]
        [RequireAntiforgeryToken]
        public async Task<JsonResult> ManagePost(IFormFile file, UpdatePostRequest obj)
        {
            try
            {
                Console.WriteLine($"[POST DEBUG] ManagePost called - PostGuid: {obj.Guid}, User: {_sessionHelper.User?.Guid}, HasFile: {file != null}");
                
                if (file != null)
                {
                    Console.WriteLine($"[POST DEBUG] Processing file upload - FileName: {file.FileName}, Size: {file.Length} bytes");
                    
                    MemoryStream target = new MemoryStream();
                    await file.CopyToAsync(target);

                    CreateMediaRequest _mediaRequest = Request.FillBaseModel<CreateMediaRequest>();
                    _mediaRequest.File = file.FileName;
                    _mediaRequest.Data = target.ToArray();
                    _mediaRequest.UserGuid = _sessionHelper.User.Guid;

                    Console.WriteLine($"[POST DEBUG] Calling MediaService.Create - DataSize: {_mediaRequest.Data.Length} bytes");
                    var mediaResponse = await _mediaService.Create(_mediaRequest);
                    
                    if (mediaResponse != null)
                    {
                        obj.Attachment = mediaResponse.Guid.ToString();
                        Console.WriteLine($"[POST SUCCESS] Media created successfully - GUID: {mediaResponse.Guid}");
                    }
                    else
                    {
                        Console.WriteLine($"[POST ERROR] MediaService.Create returned null - Upload failed!");
                        return Json(new { success = false, message = "File upload failed. Please check the file format and size, then try again." });
                    }
                }
                else
                {
                    Console.WriteLine($"[POST DEBUG] No file uploaded for post");
                }

                CreateUpdatePostResponse _response;

                if (obj.Guid == Guid.Empty)
                {
                    Console.WriteLine($"[POST DEBUG] Creating new post");
                    obj.UserGuid = _sessionHelper.User.Guid;
                    _response = await _postService.CMSCreate(obj);
                }
                else
                {
                    Console.WriteLine($"[POST DEBUG] Updating existing post - GUID: {obj.Guid}");
                    _response = await _postService.Update(obj);
                }

                if (_response != null)
                {
                    Console.WriteLine($"[POST SUCCESS] Post operation completed successfully - GUID: {_response.Guid}");
                    
                    // Fetch the updated post from database to show in popup
                    var updatedPost = await _postService.Get(new GetPostRequest { Guid = _response.Guid });
                    Console.WriteLine($"[POST DEBUG] Fetched updated post from database - HasAttachment: {!string.IsNullOrEmpty(updatedPost?.Attachment)}");
                    
                    return Json(new { 
                        success = true, 
                        postGuid = _response.Guid, 
                        attachmentGuid = obj.Attachment,
                        updatedPost = new {
                            guid = updatedPost?.Guid ?? Guid.Empty,
                            link = updatedPost?.Link ?? "",
                            attachment = updatedPost?.Attachment ?? "",
                            hasAttachment = !string.IsNullOrEmpty(updatedPost?.Attachment),
                            socialType = updatedPost?.SocialTypeValue ?? 0,
                            postType = updatedPost?.TypeValue ?? 0,
                            createdOn = updatedPost?.CreatedOn.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                            modifiedOn = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
                        }
                    });
                }
                else
                {
                    Console.WriteLine($"[POST ERROR] Post service returned null - Operation failed!");
                    var errorMsg = obj.Guid == Guid.Empty ? 
                        "Failed to create post. Please verify all required fields are filled and try again." :
                        "Failed to update post. Please verify your changes and try again.";
                    return Json(new { success = false, message = errorMsg });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[POST ERROR] Exception in ManagePost: {ex.Message}");
                Console.WriteLine($"[POST ERROR] Stack trace: {ex.StackTrace}");
                _logEngine.OnException(ex, "ManagePost");
                
                var errorDetails = ex.InnerException?.Message ?? ex.Message;
                return Json(new { success = false, message = $"Server error occurred: {errorDetails}. Please try again or contact support." });
            }
        }

        [HttpPost]
        [RequireAntiforgeryToken]
        public async Task<JsonResult> EditLinkPost(EditPostLinkRequest obj)
        {
            try
            {
                EditPostLinkResponse _response;
                _response = await _postService.EditLink(obj);
                if (_response != null)
                {
                    return Json(new { success = true });
                }
                else
                {
                    return Json(new { success = false, message = "Something went wrong!" });
                }
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "EditLinkPost");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [HttpPost]
        [RequestSizeLimit(100 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 100 * 1024 * 1024)]
        [RequireAntiforgeryToken]
        public async Task<JsonResult> ReviewPost(IFormFile file, ReviewPostRequest obj)
        {
            try
            {
                Console.WriteLine($"[POST DEBUG] ReviewPost called - PostGuid: {obj.Guid}, User: {_sessionHelper.User?.Guid}, HasFile: {file != null}");
                
                if (file != null)
                {
                    Console.WriteLine($"[POST DEBUG] Processing file upload for review - FileName: {file.FileName}, Size: {file.Length} bytes");
                    
                    MemoryStream target = new MemoryStream();
                    await file.CopyToAsync(target);

                    CreateMediaRequest _mediaRequest = Request.FillBaseModel<CreateMediaRequest>();
                    _mediaRequest.File = file.FileName;
                    _mediaRequest.Data = target.ToArray();
                    _mediaRequest.UserGuid = _sessionHelper.User.Guid;

                    Console.WriteLine($"[POST DEBUG] Calling MediaService.Create for review - DataSize: {_mediaRequest.Data.Length} bytes");
                    var mediaResponse = await _mediaService.Create(_mediaRequest);
                    
                    if (mediaResponse != null)
                    {
                        obj.Attachment = mediaResponse.Guid.ToString();
                        Console.WriteLine($"[POST SUCCESS] Review media created successfully - GUID: {mediaResponse.Guid}");
                    }
                    else
                    {
                        Console.WriteLine($"[POST ERROR] MediaService.Create returned null during review - Upload failed!");
                        return Json(new { success = false, message = "File upload failed during review. Please check the file format and size, then try again." });
                    }
                }
                else
                {
                    Console.WriteLine($"[POST DEBUG] No file uploaded for post review");
                }

                Console.WriteLine($"[POST DEBUG] Calling PostService.Review - PostGuid: {obj.Guid}");
                CreateUpdatePostResponse _response = await _postService.Review(obj);

                if (_response != null)
                {
                    Console.WriteLine($"[POST SUCCESS] Post review completed successfully - GUID: {_response.Guid}");
                    
                    // Fetch the updated post from database to show in popup
                    var updatedPost = await _postService.Get(new GetPostRequest { Guid = _response.Guid });
                    Console.WriteLine($"[POST DEBUG] Fetched reviewed post from database - HasAttachment: {!string.IsNullOrEmpty(updatedPost?.Attachment)}");
                    
                    return Json(new { 
                        success = true, 
                        postGuid = _response.Guid, 
                        attachmentGuid = obj.Attachment,
                        updatedPost = new {
                            guid = updatedPost?.Guid ?? Guid.Empty,
                            link = updatedPost?.Link ?? "",
                            attachment = updatedPost?.Attachment ?? "",
                            hasAttachment = !string.IsNullOrEmpty(updatedPost?.Attachment),
                            socialType = updatedPost?.SocialTypeValue ?? 0,
                            postType = updatedPost?.TypeValue ?? 0,
                            createdOn = updatedPost?.CreatedOn.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                            modifiedOn = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
                        }
                    });
                }
                else
                {
                    Console.WriteLine($"[POST ERROR] PostService.Review returned null - Review failed!");
                    return Json(new { success = false, message = "Failed to review post. Please verify your changes and try again." });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[POST ERROR] Exception in ReviewPost: {ex.Message}");
                Console.WriteLine($"[POST ERROR] Stack trace: {ex.StackTrace}");
                _logEngine.OnException(ex, "ReviewPost");
                
                var errorDetails = ex.InnerException?.Message ?? ex.Message;
                return Json(new { success = false, message = $"Review error occurred: {errorDetails}. Please try again or contact support." });
            }
        }

        [ActionName("GetPost")]
        public async Task<ActionResult> GetPost(Guid? id, bool readOnly)
        {
            BaseRequest baseRequest = Request.FillBaseModel<BaseRequest>();

            var postTypeResponse = await _postService.GetAllPostType(baseRequest);

            if (postTypeResponse != null)
            {
                ViewBag.Types = postTypeResponse;
            }

            var socialTypeResponse = await _postService.GetAllSocialType(baseRequest);

            if (socialTypeResponse != null)
            {
                ViewBag.SocialTypes = socialTypeResponse;
            }

            ViewBag.ReadOnly = readOnly;

            if (id.HasValue)
            {
                GetPostRequest _request = Request.FillBaseModel<GetPostRequest>();

                _request.Guid = id.Value;

                var _response = await _postService.Get(_request);

                if (_response != null)
                {
                    if (!string.IsNullOrWhiteSpace(_response.Link))
                    {
                        SocialEmbedModel socialEmbedModel = new SocialEmbedModel();
                        socialEmbedModel.SocialType = (SocialType)_response.SocialTypeValue;
                        socialEmbedModel.Link = _response.Link;

                        switch ((SocialType)_response.SocialTypeValue)
                        {
                            case SocialType.Twitter:
                                socialEmbedModel.Embed = await _socialEmbedHelper.GetTwitter(socialEmbedModel.Link);
                                break;
                            case SocialType.TikTok:
                                socialEmbedModel.Embed = await _socialEmbedHelper.GetTiktok(socialEmbedModel.Link);
                                break;
                        }

                        ViewBag.SocialEmbed = socialEmbedModel;
                    }

                    return View("_postModal", _response);
                }
            }

            return View("_postModal", new PostResponse());
        }

        [ActionName("GetPostLink")]
        public async Task<ActionResult> GetPostLink(Guid? id, bool readOnly)
        {
            BaseRequest baseRequest = Request.FillBaseModel<BaseRequest>();

            ViewBag.ReadOnly = readOnly;

            if (id.HasValue)
            {
                GetPostRequest _request = Request.FillBaseModel<GetPostRequest>();

                _request.Guid = id.Value;

                var _response = await _postService.Get(_request);

                if (_response != null)
                {
                    if (!string.IsNullOrWhiteSpace(_response.Link))
                    {
                        SocialEmbedModel socialEmbedModel = new SocialEmbedModel();
                        socialEmbedModel.SocialType = (SocialType)_response.SocialTypeValue;
                        socialEmbedModel.Link = _response.Link;

                        ViewBag.SocialEmbed = socialEmbedModel;
                    }

                    return View("_postLinkModal", _response);
                }
            }

            return View("_postLinkModal", new PostResponse());
        }

        [ActionName("GetReviewPost")]
        public async Task<ActionResult> GetReviewPost(Guid? id, bool readOnly)
        {
            BaseRequest baseRequest = Request.FillBaseModel<BaseRequest>();

            var postTypeResponse = await _postService.GetAllPostType(baseRequest);

            if (postTypeResponse != null)
            {
                ViewBag.Types = postTypeResponse;
            }

            var socialTypeResponse = await _postService.GetAllSocialType(baseRequest);

            if (socialTypeResponse != null)
            {
                ViewBag.SocialTypes = socialTypeResponse;
            }

            ViewBag.ReadOnly = readOnly;

            if (id.HasValue)
            {
                GetPostRequest _request = Request.FillBaseModel<GetPostRequest>();

                _request.Guid = id.Value;

                var _response = await _postService.Get(_request);

                if (_response != null)
                {
                    if (!string.IsNullOrWhiteSpace(_response.Link))
                    {
                        SocialEmbedModel socialEmbedModel = new SocialEmbedModel();
                        socialEmbedModel.SocialType = (SocialType)_response.SocialTypeValue;
                        socialEmbedModel.Link = _response.Link;

                        switch ((SocialType)_response.SocialTypeValue)
                        {
                            case SocialType.Twitter:
                                socialEmbedModel.Embed = await _socialEmbedHelper.GetTwitter(socialEmbedModel.Link);
                                break;
                            case SocialType.TikTok:
                                socialEmbedModel.Embed = await _socialEmbedHelper.GetTiktok(socialEmbedModel.Link);
                                break;
                            case SocialType.Facebook:
                                socialEmbedModel.Embed = await _socialEmbedHelper.GetFacebook(socialEmbedModel.Link);
                                ViewBag.AddSocialMessage = !string.IsNullOrWhiteSpace(socialEmbedModel.Link) && socialEmbedModel.Link.ToLower().Contains("/share/");
                                break;
                        }

                        ViewBag.SocialEmbed = socialEmbedModel;
                    }

                    return View("_postReviewModal", _response);
                }
            }

            return View("_postReviewModal", new PostResponse());
        }

        public async Task<JsonResult> GetData(PostFilterModel postFilterModel, DataTableAjaxPostModel model)
        {
            SearchPostRequest _request = Request.FillBaseModel<SearchPostRequest>();
            _request.Type = postFilterModel.type;
            _request.SocialType = postFilterModel.socialType;
            _request.StatusID = postFilterModel.statusID;
            _request.IsActive = postFilterModel.isActive;
            if (model.start > 0)
                _request.PageNumber = (model.start / model.length) + 1;
            _request.PageSize = model.length;
            _request.Search = model.search != null ? model.search.value : null;

            if (model.order != null)
            {
                var order = model.order.FirstOrDefault();
                if (order.column == 3 && Enum.IsDefined(typeof(OrderType), order.dir))
                {
                    _request.DateDir = (OrderType)Enum.Parse(typeof(OrderType), order.dir);
                }
            }

            var _response = await _postService.Search(_request);

            if (_response != null)
            {
                return Json(new
                {
                    data = _response.Posts,
                    draw = model.draw,
                    recordsTotal = _response.TotalCount,
                    recordsFiltered = _response.TotalCount,
                    success = true
                });
            }
            else
            {
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [HttpPost]
        public async Task<JsonResult> Delete(Guid id)
        {
            try
            {
                Console.WriteLine($"[POST DEBUG] Delete called - PostGuid: {id}, User: {_sessionHelper.User?.Guid}");
                
                DeletePostRequest _request = Request.FillBaseModel<DeletePostRequest>();
                _request.Guid = id;

                Console.WriteLine($"[POST DEBUG] Calling PostService.Delete - PostGuid: {id}");
                DeletePostResponse _response = await _postService.Delete(_request);

                if (_response != null && _response.Success)
                {
                    Console.WriteLine($"[POST SUCCESS] Post deleted successfully - GUID: {id}");
                    return Json(new { success = true, postGuid = id });
                }
                else
                {
                    Console.WriteLine($"[POST ERROR] PostService.Delete failed - Response: {_response?.Success}, PostGuid: {id}");
                    return Json(new { success = false, message = "Failed to delete post. The post may not exist or you may not have permission to delete it." });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[POST ERROR] Exception in Delete: {ex.Message}");
                Console.WriteLine($"[POST ERROR] Stack trace: {ex.StackTrace}");
                _logEngine.OnException(ex, "DeletePost");
                
                var errorDetails = ex.InnerException?.Message ?? ex.Message;
                return Json(new { success = false, message = $"Delete error occurred: {errorDetails}. Please try again or contact support." });
            }
        }

        [HttpPost]
        public async Task<JsonResult> Moderate(Guid id, bool approved)
        {
            try
            {
                Console.WriteLine($"[POST DEBUG] Moderate called - PostGuid: {id}, Approved: {approved}, User: {_sessionHelper.User?.Guid}");
                
                ModeratePostRequest _request = Request.FillBaseModel<ModeratePostRequest>();
                _request.Guid = id;
                _request.IsApproved = approved;

                Console.WriteLine($"[POST DEBUG] Calling PostService.Moderate - PostGuid: {id}, IsApproved: {approved}");
                ModeratePostResponse _response = await _postService.Moderate(_request);

                if (_response != null && _response.Success)
                {
                    Console.WriteLine($"[POST SUCCESS] Post moderated successfully - GUID: {id}, Approved: {approved}");
                    return Json(new { success = true, postGuid = id, approved = approved });
                }
                else
                {
                    Console.WriteLine($"[POST ERROR] PostService.Moderate failed - Response: {_response?.Success}, PostGuid: {id}");
                    var action = approved ? "approve" : "reject";
                    return Json(new { success = false, message = $"Failed to {action} post. The post may not exist or you may not have permission to moderate it." });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[POST ERROR] Exception in Moderate: {ex.Message}");
                Console.WriteLine($"[POST ERROR] Stack trace: {ex.StackTrace}");
                _logEngine.OnException(ex, "Moderate");
                
                var errorDetails = ex.InnerException?.Message ?? ex.Message;
                return Json(new { success = false, message = $"Moderation error occurred: {errorDetails}. Please try again or contact support." });
            }
        }

        [HttpPost]
        public async Task<JsonResult> ActivateDeactivate(Guid id)
        {
            try
            {
                ActivateDeactivatePostRequest _request = Request.FillBaseModel<ActivateDeactivatePostRequest>();
                _request.Guid = id;

                ActivateDeactivatePostResponse _response = await _postService.ActivateDeactivate(_request);

                if (_response != null && _response.Success)
                {
                    return Json(new { success = true });
                }
                else
                {
                    return Json(new { success = false, message = "Something went wrong!" });
                }
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "ActivateDeactivate");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        private async Task FillPostViewBag()
        {
            BaseRequest baseRequest = Request.FillBaseModel<BaseRequest>();

            var postTypeResponse = await _postService.GetAllPostType(baseRequest);

            if (postTypeResponse != null)
            {
                ViewBag.Types = postTypeResponse;
            }

            var socialTypeResponse = await _postService.GetAllSocialType(baseRequest);

            if (socialTypeResponse != null)
            {
                ViewBag.SocialTypes = socialTypeResponse;
            }
        }
    }
}
