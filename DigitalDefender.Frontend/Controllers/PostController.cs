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
                if (file != null)
                {
                    MemoryStream target = new MemoryStream();
                    await file.CopyToAsync(target);

                    CreateMediaRequest _mediaRequest = Request.FillBaseModel<CreateMediaRequest>();
                    _mediaRequest.File = file.FileName;
                    _mediaRequest.Data = target.ToArray();
                    _mediaRequest.UserGuid = _sessionHelper.User.Guid;

                    var mediaResponse = await _mediaService.Create(_mediaRequest);
                    if (mediaResponse != null)
                    {
                        obj.Attachment = mediaResponse.Guid.ToString();
                    }
                }

                CreateUpdatePostResponse _response;

                if (obj.Guid == Guid.Empty)
                {
                    obj.UserGuid = _sessionHelper.User.Guid;
                    _response = await _postService.CMSCreate(obj);
                }
                else
                {
                    _response = await _postService.Update(obj);
                }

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
                _logEngine.OnException(ex, "ManagePost");
                return Json(new { success = false, message = "Something went wrong!" });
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
                if (file != null)
                {
                    MemoryStream target = new MemoryStream();
                    await file.CopyToAsync(target);

                    CreateMediaRequest _mediaRequest = Request.FillBaseModel<CreateMediaRequest>();
                    _mediaRequest.File = file.FileName;
                    _mediaRequest.Data = target.ToArray();
                    _mediaRequest.UserGuid = _sessionHelper.User.Guid;

                    var mediaResponse = await _mediaService.Create(_mediaRequest);
                    if (mediaResponse != null)
                    {
                        obj.Attachment = mediaResponse.Guid.ToString();
                    }
                }

                CreateUpdatePostResponse _response;

                _response = await _postService.Review(obj);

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
                _logEngine.OnException(ex, "ReviewPost");
                return Json(new { success = false, message = "Something went wrong!" });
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
                DeletePostRequest _request = Request.FillBaseModel<DeletePostRequest>();
                _request.Guid = id;

                DeletePostResponse _response = await _postService.Delete(_request);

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
                _logEngine.OnException(ex, "DeletePost");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [HttpPost]
        public async Task<JsonResult> Moderate(Guid id, bool approved)
        {
            try
            {
                ModeratePostRequest _request = Request.FillBaseModel<ModeratePostRequest>();
                _request.Guid = id;
                _request.IsApproved = approved;

                ModeratePostResponse _response = await _postService.Moderate(_request);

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
                _logEngine.OnException(ex, "Moderate");
                return Json(new { success = false, message = "Something went wrong!" });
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
