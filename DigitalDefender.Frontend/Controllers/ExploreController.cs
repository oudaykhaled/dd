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

                // CRITICAL FIX: Check for user's activity attachment first, then fall back to post attachment
                string attachmentId = null;
                try 
                {
                    // Look for current user's activity for this post
                    var userActivity = await _activityService.GetByPostAndUser(postResponse.Guid, _sessionHelper.User.Guid);
                    if (userActivity != null && !string.IsNullOrEmpty(userActivity.Attachment))
                    {
                        attachmentId = userActivity.Attachment;
                        Console.WriteLine($"[ATTACHMENT DEBUG] Found user activity attachment: {attachmentId} for post: {postResponse.Guid}");
                    }
                    else
                    {
                        // Fall back to post attachment if no user activity attachment
                        attachmentId = postResponse.Attachment;
                        Console.WriteLine($"[ATTACHMENT DEBUG] Using post attachment: {attachmentId} for post: {postResponse.Guid}");
                        if (string.IsNullOrEmpty(attachmentId))
                        {
                            Console.WriteLine($"[ATTACHMENT WARNING] No attachment found for post: {postResponse.Guid}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ATTACHMENT ERROR] Failed to get activity attachment for post {postResponse.Guid}: {ex.Message}");
                    // Fall back to post attachment
                    attachmentId = postResponse.Attachment;
                }
                
                socialEmbedModel.Attachment = attachmentId;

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

        [AllowAnonymous]
        [ActionName("Download")]
        [Route("Explore/Download/{guid}")]
        [HttpGet]
        public async Task<ActionResult> Download([FromRoute] Guid guid)
        {
            try
            {
                GetMediaRequest _request = Request.FillBaseModel<GetMediaRequest>();
                _request.Guid = guid;

                var response = await _mediaService.Get(_request);

                if (response != null && response.IsS3Storage && !string.IsNullOrEmpty(response.S3Key))
                {
                    // Download from S3
                    byte[] data = await _mediaService.DownloadFileAsync(guid);
                    
                    if (data != null && data.Length > 0)
                    {
                        string contentType = GetMimeMapping(response.Extension);
                        string fileName = $"{response.Guid}{response.Extension}";
                        
                        return File(data, contentType, fileName);
                    }
                }
                
                return NotFound("File not found. The requested content may have been removed or is no longer available.");
            }
            catch (FileNotFoundException)
            {
                return NotFound("File not found. The requested content may have been removed or is no longer available.");
            }
            catch (Exception ex)
            {
                _logEngine.OnException(ex, "Download");
                return StatusCode(500, "An error occurred while downloading the file.");
            }
        }

        [HttpPost]
        public async Task<JsonResult> SendActivity(IFormFile file, ActivityRequest obj)
        {
            try
            {
                Console.WriteLine($"[ACTIVITY DEBUG] SendActivity called - Post: {obj.PostGuid}, User: {_sessionHelper.User.Guid}, HasFile: {file != null}");
                
                CreateActivityRequest _request = Request.FillBaseModel<CreateActivityRequest>();

                CreateUpdateActivityResponse _response;
                _request.UserGuid = _sessionHelper.User.Guid;
                _request.PostGuid = obj.PostGuid;
                _request.SocialType = obj.SocialType;
                _request.Type = obj.Type;
                _request.Link = obj.Link;

                if (file != null)
                {
                    Console.WriteLine($"[ATTACHMENT DEBUG] Processing file upload - FileName: {file.FileName}, Size: {file.Length} bytes");
                    
                    MemoryStream target = new MemoryStream();
                    await file.CopyToAsync(target);

                    CreateMediaRequest _mediaRequest = Request.FillBaseModel<CreateMediaRequest>();
                    _mediaRequest.File = file.FileName;
                    _mediaRequest.Data = target.ToArray();
                    _mediaRequest.UserGuid = _sessionHelper.User.Guid;

                    Console.WriteLine($"[ATTACHMENT DEBUG] Calling MediaService.Create - DataSize: {_mediaRequest.Data.Length} bytes");
                    var mediaResponse = await _mediaService.Create(_mediaRequest);
                    
                    if (mediaResponse != null)
                    {
                        _request.Attachment = mediaResponse.Guid.ToString();
                        Console.WriteLine($"[ATTACHMENT SUCCESS] Media created successfully - GUID: {mediaResponse.Guid}");
                    }
                    else
                    {
                        Console.WriteLine($"[ATTACHMENT ERROR] MediaService.Create returned null - Upload failed!");
                        return Json(new { success = false, message = "File upload failed. Please check server logs and try again." });
                    }
                }
                else
                {
                    Console.WriteLine($"[ATTACHMENT DEBUG] No file uploaded for activity");
                }

                Console.WriteLine($"[ACTIVITY DEBUG] Creating activity with attachment: {_request.Attachment ?? "NULL"}");
                _response = await _activityService.Create(_request);

                if (_response != null)
                {
                    Console.WriteLine($"[ACTIVITY SUCCESS] Activity created successfully - GUID: {_response.Guid}");
                    return Json(new { success = true, activityGuid = _response.Guid, attachmentGuid = _request.Attachment });
                }
                else
                {
                    Console.WriteLine($"[ACTIVITY ERROR] ActivityService.Create returned null!");
                    return Json(new { success = false, message = "Failed to create activity. Please check server logs." });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ACTIVITY ERROR] Exception in SendActivity: {ex.Message}");
                Console.WriteLine($"[ACTIVITY ERROR] Stack trace: {ex.StackTrace}");
                _logEngine.OnException(ex, "SendActivity");
                return Json(new { success = false, message = $"Server error: {ex.Message}" });
            }
        }
    }
}
