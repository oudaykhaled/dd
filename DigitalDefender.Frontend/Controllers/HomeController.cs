using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.TagHelpers;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Frontend.Models;
using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Infrastructure.Models;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Domain.Models.Response;
using System.Net.Mime;
using DigitalDefender.Frontend.Views.Home;
using DigitalDefender.Domain.Entities;
using NEST;
using static Org.BouncyCastle.Math.EC.ECCurve;

namespace DigitalDefender.Frontend.Controllers
{
    [AllowAnonymous]
    public class HomeController : BaseController
    {
        private readonly IUserService _userService;
        private readonly IActivityService _activityService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HomeController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IUserService userService,
            IActivityService activityService,
            IHttpContextAccessor httpContextAccessor)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _userService = userService;
            _activityService = activityService;
            _httpContextAccessor = httpContextAccessor;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            BaseRequest _request = Request.FillBaseModel<BaseRequest>();

            ViewBag.ActivityCount = await _activityService.Count(_request);
            
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? statusCode = null)
        {
            if (statusCode.HasValue && statusCode.Value == 404)
            {
                return RedirectToAction("Index");
            }

            return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        [Route("health")]
        [HttpGet]
        public IActionResult HealthCheck()
        {
            return Content("Healthy", "text/plain");
        }
    }
}
