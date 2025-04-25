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

namespace DigitalDefender.Frontend.Controllers
{
    [AllowAnonymous]
    public class HomeController : BaseController
    {
        private readonly IUserService _userService;
        private readonly IActivityService _activityService;

        public HomeController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IUserService userService,
            IActivityService activityService)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _userService = userService;
            _activityService = activityService;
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
    }
}
