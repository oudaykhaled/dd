using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Models;

namespace DigitalDefender.Frontend.Controllers
{
    public class ActivityController : CMSBaseController
    {
        private readonly IPostService _postService;
        private readonly IActivityService _activityService;
        private readonly ISocialEmbedHelper _socialEmbedHelper;

        public ActivityController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IPostService postService,
            IActivityService activityService,
            ISocialEmbedHelper socialEmbedHelper)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _activityService = activityService;
            _postService = postService;
            _socialEmbedHelper = socialEmbedHelper;
        }

        [Route("Activity")]
        [Route("Activity/Index")]
        public async Task<IActionResult> Index()
        {
            await FillPostViewBag();
            return View();
        }

        public async Task<JsonResult> GetData(ActivityFilterModel postFilterModel, DataTableAjaxPostModel model)
        {
            SearchActivityRequest _request = Request.FillBaseModel<SearchActivityRequest>();
            _request.Type = postFilterModel.type;
            _request.SocialType = postFilterModel.socialType;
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

            var _response = await _activityService.Search(_request);

            if (_response != null)
            {
                return Json(new
                {
                    data = _response.Activities,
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

        [ActionName("GetActivity")]
        public async Task<ActionResult> GetActivity(Guid? id)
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

            ViewBag.ReadOnly = true;

            if (id.HasValue)
            {
                GetActivityRequest _request = Request.FillBaseModel<GetActivityRequest>();

                _request.Guid = id.Value;

                var _response = await _activityService.Get(_request);

                if (_response != null)
                {
                    if (!string.IsNullOrWhiteSpace(_response.PostLink))
                    {
                        SocialEmbedModel socialEmbedModel = new SocialEmbedModel();
                        socialEmbedModel.SocialType = (SocialType)_response.SocialTypeValue;
                        socialEmbedModel.Link = _response.PostLink;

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

                        ViewBag.SocialEmbedLink = socialEmbedModel;
                    }
                    return View("_activityModal", _response);
                }
            }

            return View("_activityModal", new PostResponse());
        }

        [HttpPost]
        public async Task<JsonResult> Delete(Guid id)
        {
            try
            {
                DeleteActivityRequest _request = Request.FillBaseModel<DeleteActivityRequest>();
                _request.Guid = id;

                DeleteActivityResponse _response = await _activityService.Delete(_request);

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
                _logEngine.OnException(ex, "Delete Activity");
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
