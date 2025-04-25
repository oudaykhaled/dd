using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Frontend.Models;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace DigitalDefender.API.Controllers
{
    [ApiController]
    [Route("api/v1")]
    public class ApiController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IPostService _postService;
        private readonly IMediaService _mediaService;
        private readonly IStorageService _storageService;
        private readonly IActivityService _activityService;
        private readonly ISocialEmbedHelper _socialEmbedHelper;

        public ApiController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IUserService userService,
            IPostService postService,
            IMediaService mediaService,
            IStorageService storageService,
            IActivityService activityService,
            ISocialEmbedHelper socialEmbedHelper)
        {
            _userService = userService;
            _postService = postService;
            _mediaService = mediaService;
            _storageService = storageService;
            _activityService = activityService;
            _socialEmbedHelper = socialEmbedHelper;
        }

        protected string GetMimeMapping(string path)
        {
            string contentType;
            new FileExtensionContentTypeProvider().TryGetContentType(path, out contentType);
            return contentType ?? "application/octet-stream";
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
        {
            if (loginRequest == null || string.IsNullOrEmpty(loginRequest.Email))
            {
                return BadRequest(new { Message = "Email is required." });
            }

            var user = await _userService.Login(loginRequest);

            if (user == null)
            {
                return Unauthorized(new { Message = "Invalid email or login credentials." });
            }

            return Ok(user);
        }

        [HttpGet("social-embed")]
        public async Task<IActionResult> GetSocialEmbed(int type, int socialType)
        {
            if (!Request.Headers.TryGetValue("UserGuid", out var userGuidValue) || string.IsNullOrWhiteSpace(userGuidValue))
            {
                return BadRequest(new { Message = "The 'UserGuid' header is required." });
            }

            if (!Guid.TryParse(userGuidValue, out var userGuid))
            {
                return BadRequest(new { Message = "The 'UserGuid' header is not a valid GUID." });
            }

            PostRandomRequest _request = Request.FillBaseModel<PostRandomRequest>();
            _request.SocialType = socialType;
            _request.PostType = type;
            _request.UserGuid = userGuid;

            SocialEmbedModel socialEmbedModel = new SocialEmbedModel
            {
                SocialType = (SocialType)socialType,
                PostType = (PostType)type
            };

            PostResponse postResponse = await _postService.Random(_request);
            if (postResponse != null)
            {
                var location = new Uri($"{Request.Scheme}://{Request.Host}/{_storageService.StorageName}");

                Random rnd = new Random();
                socialEmbedModel.Guid = postResponse.Guid;
                socialEmbedModel.Link = postResponse.Link;

                if (postResponse.Comments != null && postResponse.Comments.Any())
                {
                    socialEmbedModel.Content = postResponse.Comments[rnd.Next(postResponse.Comments.Count)];
                }

                socialEmbedModel.Attachment = postResponse.Attachment;

                switch (socialEmbedModel.SocialType)
                {
                    case SocialType.Twitter:
                        socialEmbedModel.Embed = await _socialEmbedHelper.GetTwitter(socialEmbedModel.Link);
                        break;
                    case SocialType.TikTok:
                        socialEmbedModel.Embed = await _socialEmbedHelper.GetTiktok(socialEmbedModel.Link);
                        break;
                }

                return Ok(socialEmbedModel);
            }

            return Ok(socialEmbedModel);
        }

        [HttpPost("send-content")]
        public async Task<IActionResult> SendContent([FromBody] UpdatePostRequest obj)
        {
            try
            {
                if (!Request.Headers.TryGetValue("UserGuid", out var userGuidValue) || string.IsNullOrWhiteSpace(userGuidValue))
                {
                    return BadRequest(new { success = false, message = "User GUID is required." });
                }

                if (!Guid.TryParse(userGuidValue, out var userGuid))
                {
                    return BadRequest(new { success = false, message = "Invalid User GUID." });
                }

                obj.UserGuid = userGuid;

                CreateUpdatePostResponse response = await _postService.Create(obj);

                if (response != null)
                {
                    return Ok(new { success = true });
                }

                return BadRequest(new { success = false, message = "Something went wrong!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Internal server error." });
            }
        }

        [HttpPost("send-activity")]
        public async Task<IActionResult> SendActivity(IFormFile? file, [FromForm] ActivityRequest obj)
        {
            try
            {
                if (!Request.Headers.TryGetValue("UserGuid", out var userGuidHeader) || string.IsNullOrWhiteSpace(userGuidHeader))
                {
                    return BadRequest(new { success = false, message = "User GUID is required." });
                }

                if (!Guid.TryParse(userGuidHeader, out var userGuid))
                {
                    return BadRequest(new { success = false, message = "Invalid User GUID." });
                }

                CreateActivityRequest request = Request.FillBaseModel<CreateActivityRequest>();
                request.UserGuid = userGuid;
                request.PostGuid = obj.PostGuid;
                request.SocialType = obj.SocialType;
                request.Type = obj.Type;
                request.Link = obj.Link;

                // file upload
                if (file != null)
                {
                    var memoryStream = new MemoryStream();
                    await file.CopyToAsync(memoryStream);

                    CreateMediaRequest mediaRequest = Request.FillBaseModel<CreateMediaRequest>();
                    mediaRequest.File = file.FileName;
                    mediaRequest.Data = memoryStream.ToArray();
                    mediaRequest.UserGuid = userGuid;

                    var mediaResponse = await _mediaService.Create(mediaRequest);
                    if (mediaResponse != null)
                    {
                        request.Attachment = mediaResponse.Guid.ToString();
                    }
                } else {
                    request.Attachment = "";
                }

                var response = await _activityService.Create(request);

                if (response != null)
                {
                    return Ok(new { success = true });
                }

                return BadRequest(new { success = false, message = "Something went wrong!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Internal server error." });
            }
        }

        [HttpGet("download/{guid}")]
        public async Task<IActionResult> Download([FromRoute] Guid guid)
        {
            GetMediaRequest request = Request.FillBaseModel<GetMediaRequest>();
            request.Guid = guid;

            // Retrieve media information
            var response = await _mediaService.Get(request);

            if (response == null || string.IsNullOrEmpty(response.FullPath) || !System.IO.File.Exists(response.FullPath))
            {
                return NotFound(new { Message = "File not found." });
            }

            var memoryStream = new MemoryStream();
            using (var fileStream = new FileStream(response.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                await fileStream.CopyToAsync(memoryStream);
            }

            memoryStream.Position = 0;
            var mimeType = GetMimeMapping(response.FullPath) ?? "application/octet-stream";
            var fileName = $"{response.Guid}{response.Extension}";

            return File(memoryStream, mimeType, fileName);
        }

    }
}
