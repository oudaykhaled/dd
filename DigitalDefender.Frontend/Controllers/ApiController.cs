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

        [HttpGet("debug-post/{postGuid}")]
        public async Task<IActionResult> DebugPost(Guid postGuid)
        {
            try
            {
                Console.WriteLine($"[DEBUG] Investigating post: {postGuid}");
                
                // Get the post
                var postResponse = await _postService.Get(new GetPostRequest { Guid = postGuid });
                if (postResponse == null)
                {
                    return NotFound(new { message = "Post not found" });
                }

                // Get activities for this post
                var activities = await _activityService.Search(new SearchActivityRequest 
                { 
                    PostGuid = postGuid,
                    PageSize = 10
                });

                var result = new 
                {
                    post = new 
                    {
                        guid = postResponse.Guid,
                        attachment = postResponse.Attachment,
                        hasAttachment = !string.IsNullOrEmpty(postResponse.Attachment)
                    },
                    activities = activities?.Activities?.Select(a => new 
                    {
                        guid = a.Guid,
                        userGuid = a.User?.Guid,
                        attachment = a.Attachment,
                        hasAttachment = !string.IsNullOrEmpty(a.Attachment)
                    }).ToArray() ?? Array.Empty<object>(),
                    summary = new 
                    {
                        postHasAttachment = !string.IsNullOrEmpty(postResponse.Attachment),
                        activityCount = activities?.Activities?.Count ?? 0,
                        activitiesWithAttachments = activities?.Activities?.Count(a => !string.IsNullOrEmpty(a.Attachment)) ?? 0
                    }
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("debug-activity/{userGuid}/{postGuid}")]
        public async Task<IActionResult> DebugActivity(Guid userGuid, Guid postGuid)
        {
            try
            {
                Console.WriteLine($"[DEBUG] Investigating activity - User: {userGuid}, Post: {postGuid}");
                
                // Get the specific activity
                var activity = await _activityService.GetByPostAndUser(postGuid, userGuid);
                
                if (activity == null)
                {
                    return NotFound(new { message = "Activity not found", userGuid, postGuid });
                }

                var result = new 
                {
                    activity = new 
                    {
                        guid = activity.Guid,
                        userGuid = userGuid,
                        postGuid = postGuid,
                        attachment = activity.Attachment,
                        hasAttachment = !string.IsNullOrEmpty(activity.Attachment),
                        link = activity.Link,
                        createdOn = activity.CreatedOn
                    },
                    debug = new 
                    {
                        attachmentLength = activity.Attachment?.Length ?? 0,
                        attachmentIsGuid = Guid.TryParse(activity.Attachment, out _),
                        timestamp = DateTime.UtcNow
                    }
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG ERROR] Exception in DebugActivity: {ex.Message}");
                return StatusCode(500, new { error = ex.Message, userGuid, postGuid });
            }
        }

        [HttpGet("test-aws")]
        public async Task<IActionResult> TestAws()
        {
            try
            {
                Console.WriteLine("[AWS TEST] Starting AWS credential validation...");
                
                var isValid = await _storageService.ValidateCredentialsAsync();
                
                if (isValid)
                {
                    return Ok(new { 
                        success = true, 
                        message = "AWS credentials are valid and bucket is accessible",
                        bucket = _storageService.StorageDirectory,
                        storage = _storageService.StorageName
                    });
                }
                else
                {
                    return BadRequest(new { 
                        success = false, 
                        message = "AWS credentials validation failed - check console for details" 
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AWS TEST] Exception during validation: {ex.Message}");
                return StatusCode(500, new { 
                    success = false, 
                    message = $"AWS test failed: {ex.Message}" 
                });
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
                    else
                    {
                        return BadRequest(new { success = false, message = "File upload failed. Please try again." });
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
            try
            {
                GetMediaRequest request = Request.FillBaseModel<GetMediaRequest>();
                request.Guid = guid;

                // Retrieve media information
                var response = await _mediaService.Get(request);

                if (response == null || !response.IsS3Storage || string.IsNullOrEmpty(response.S3Key))
                {
                    return NotFound(new { Message = "File not found." });
                }

                // Download from S3
                byte[] fileBytes = await _mediaService.DownloadFileAsync(guid);
                
                if (fileBytes == null || fileBytes.Length == 0)
                {
                    return NotFound(new { Message = "File not found." });
                }

                var mimeType = GetMimeMapping(response.Extension) ?? "application/octet-stream";
                var fileName = $"{response.Guid}{response.Extension}";

                return File(fileBytes, mimeType, fileName);
            }
            catch (FileNotFoundException)
            {
                return NotFound(new { Message = "File not found." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while downloading the file." });
            }
        }

    }
}
