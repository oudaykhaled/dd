using Amazon.Auth.AccessControlPolicy;
using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Domain.Models.Request;
using DigitalDefender.Frontend.Extensions;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Frontend.Controllers;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalDefender.Frontend.Controllers
{
    public class CMSController : CMSBaseController
    {
        private readonly IUserService _userService;

        public CMSController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper,
            IUserService userService)
           : base(logEngine, dataHelper, sessionHelper)
        {
            _userService = userService;
        }

        [Route("CMS")]
        [Route("CMS/Index")]
        public IActionResult Index()
        {
            return View();
        }

        [AllowAnonymous]
        public IActionResult SignIn()
        {
            return View();
        }

        public async Task<ActionResult> Login(string username, string password)
        {
            LoginRequest loginRequest = Request.FillBaseModel<LoginRequest>();
            loginRequest.Email = username;
            loginRequest.Password = password;

            var user = await _userService.CMSLogin(loginRequest);
            if (user != null
                && user.Role != null
                && (user.Role.Contains(SystemRoles.SUPERADMIN) || user.Role.Contains(SystemRoles.ADMIN)))
            {
                IsLoggedIn = true;
                User = user;
                Role = new Role()
                {
                    Tag = user.Role,
                    Name = user.Role
                };
                IsSuperAdmin = user.Role != null && user.Role.Contains(SystemRoles.SUPERADMIN);

                return RedirectToAction("Index");
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to login";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        public ActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("SignIn", "CMS");
        }
    }
}
