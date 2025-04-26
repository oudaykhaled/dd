using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Frontend.Models;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using System.Collections.Generic;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text.RegularExpressions;

namespace DigitalDefender.Frontend.Controllers
{
    public class ExploreController : BaseController
    {
        private readonly IUserService _userService;
        private readonly IPostService _postService;
        private readonly IMediaService _mediaService;
        private readonly IStorageService _storageService;
        private readonly IActivityService _activityService;
        private readonly ISocialEmbedHelper _socialEmbedHelper;

        public ExploreController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IUserService userService,
            IPostService postService,
            IMediaService mediaService,
            IStorageService storageService,
            IActivityService activityService,
            ISocialEmbedHelper socialEmbedHelper)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _userService = userService;
            _postService = postService;
            _mediaService = mediaService;
            _storageService = storageService;
            _activityService = activityService;
            _socialEmbedHelper = socialEmbedHelper;
        }

        [AllowAnonymous]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string email, string source)
        {
            LoginRequest loginRequest = Request.FillBaseModel<LoginRequest>();
            loginRequest.Email = email;
            loginRequest.Device = source;

            var user = await _userService.Login(loginRequest);
            if (user != null)
            {
                IsLoggedIn = true;
                User = user;
                IsSuperAdmin = user.Role != null && user.Role.Contains(SystemRoles.SUPERADMIN);
            }
            else
                return RedirectToAction("Index", "Home");

            return View();
        }

        [ActionName("GetPostForm")]
        public async Task<ActionResult> GetPostForm(int socialType)
        {
            return View("_submit_content", (SocialType)socialType);
        }

        [ActionName("GetSocialEmbed")]
        public async Task<ActionResult> GetSocialEmbed(int type, int socialType)
        {
            PostRandomRequest _request = Request.FillBaseModel<PostRandomRequest>();
            _request.SocialType = socialType;
            _request.PostType = type;
            _request.UserGuid = _sessionHelper.User.Guid;

            SocialEmbedModel socialEmbedModel = new SocialEmbedModel();
            socialEmbedModel.SocialType = (SocialType)socialType;
            socialEmbedModel.PostType = (PostType)type;

            PostResponse postResponse = await _postService.Random(_request);
            if (postResponse != null)
            {
                var location = new Uri($"{Request.Scheme}://{Request.Host}/{_storageService.StorageName}");

                Random rnd = new Random();
                socialEmbedModel.Guid = postResponse.Guid;
                socialEmbedModel.Link = postResponse.Link;
                if (postResponse.Comments != null && postResponse.Comments.Any())
                    socialEmbedModel.Content = postResponse.Comments[rnd.Next(postResponse.Comments.Count)];

                socialEmbedModel.Attachment = postResponse.Attachment;

                switch (socialEmbedModel.SocialType)
                {
                    case SocialType.Twitter:
                        socialEmbedModel.Embed = await _socialEmbedHelper.GetTwitter(socialEmbedModel.Link);
                        break;
                    case SocialType.TikTok:
                        socialEmbedModel.Embed = await _socialEmbedHelper.GetTiktok(socialEmbedModel.Link);
                        break;
                    case SocialType.Facebook:
                        socialEmbedModel.Embed = await _socialEmbedHelper.GetFacebook(socialEmbedModel.Link);
                        break;
                }

                return View("_social_embed", socialEmbedModel);
            }

            return View("_social_no_content", socialEmbedModel);
        }

        [HttpPost]
        public async Task<JsonResult> SendContent(UpdatePostRequest obj)
        {
            try
            {
                CreateUpdatePostResponse _response;
                obj.UserGuid = _sessionHelper.User.Guid;

                _response = await _postService.Create(obj);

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
                _logEngine.OnException(ex, "SendPost");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }

        [ActionName("Download")]
        [Route("{guid}")]
        [HttpGet]
        public async Task<ActionResult> Download([FromRoute] Guid guid)
        {
            GetMediaRequest _request = Request.FillBaseModel<GetMediaRequest>();
            _request.Guid = guid;

            var response = await _mediaService.Get(_request);

            if (response != null)
            {
                byte[] data = null;

                if (System.IO.File.Exists(response.FullPath))
                {
                    data = System.IO.File.ReadAllBytes(response.FullPath);

                    return File(data, GetMimeMapping(response.FullPath), $"{response.Guid}{response.Extension}");
                }
            }
            return new StatusCodeResult((int)HttpStatusCode.NotFound);
        }

        [HttpPost]
        public async Task<JsonResult> SendActivity(IFormFile file, ActivityRequest obj)
        {
            try
            {
                CreateActivityRequest _request = Request.FillBaseModel<CreateActivityRequest>();

                CreateUpdateActivityResponse _response;
                _request.UserGuid = _sessionHelper.User.Guid;
                _request.PostGuid = obj.PostGuid;
                _request.SocialType = obj.SocialType;
                _request.Type = obj.Type;
                _request.Link = obj.Link;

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
                        _request.Attachment = mediaResponse.Guid.ToString();
                    }
                }

                _response = await _activityService.Create(_request);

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
                _logEngine.OnException(ex, "SendActivity");
                return Json(new { success = false, message = "Something went wrong!" });
            }
        }
    }
}
