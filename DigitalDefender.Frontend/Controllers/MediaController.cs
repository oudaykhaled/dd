using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.IO;
using System.Net;

namespace DigitalDefender.Frontend.Controllers
{
    public class MediaController : BaseController
    {
        private readonly IMediaService _mediaService;

        public MediaController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IMediaService mediaService)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _mediaService = mediaService;
        }

        [AllowAnonymous]
        [Route("Media/{guid}")]
        [HttpGet]
        public async Task<ActionResult> Get([FromRoute] Guid guid)
        {
            GetMediaRequest _request = Request.FillBaseModel<GetMediaRequest>();
            _request.Guid = guid;

            var response = await _mediaService.Get(_request);

            if (response == null || response.FullPath == null || !System.IO.File.Exists(response.FullPath))
            {
                return NotFound();
            }

            Response.Headers.Append("Accept-Ranges", "bytes");
            var fileBytes = System.IO.File.ReadAllBytes(response.FullPath);
            string mimeType = GetMimeMapping(response.FullPath);

            if ((Infrastructure.Models.MediaType)response.Type == Infrastructure.Models.MediaType.Video)
            {
                var result = new FileContentResult(fileBytes, mimeType);
                result.EnableRangeProcessing = true;
                return result;
            }
            else
            {
                return new FileContentResult(fileBytes, mimeType);
            }
        }
    }
}
