using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.TagHelpers;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Application.Logging;
using Microsoft.AspNetCore.Mvc.Filters;
using DigitalDefender.Frontend.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using DigitalDefender.Domain.Models.Response;
using DigitalDefender.Infrastructure.Models;
using Microsoft.AspNetCore.Http;
using DigitalDefender.Frontend.Extensions;
using Microsoft.AspNetCore.StaticFiles;

namespace DigitalDefender.Frontend.Controllers
{
    public class BaseController : Controller
    {
        protected readonly ILogEngine _logEngine;
        protected readonly IDataHelper _dataHelper;
        protected readonly ISessionHelper _sessionHelper;

        public BaseController(ILogEngine logEngine, IDataHelper dataHelper, ISessionHelper sessionHelper)
        {
            _logEngine = logEngine;
            _dataHelper = dataHelper;
            _sessionHelper = sessionHelper;
        }

        protected bool IsAllowedAnonymousAction
        {
            get
            {
                bool allow = false;
                var controllerActionDescriptor = ControllerContext.ActionDescriptor as ControllerActionDescriptor;
                if (controllerActionDescriptor != null)
                {
                    allow = controllerActionDescriptor.MethodInfo.GetCustomAttributes(inherit: true)
                        .Any(a => a.GetType().Equals(typeof(AllowAnonymousAttribute)));
                }
                return allow;
            }
        }

        public override void OnActionExecuted(ActionExecutedContext context)
        {
            if (context.HttpContext.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
                Path = context.HttpContext.Request.Path;

            base.OnActionExecuted(context);
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (User != null || ControllerContext.ActionDescriptor.ActionName == "Login" || IsAllowedAnonymousAction)
            {
                base.OnActionExecuting(context);
            }
            else
                context.Result = new RedirectResult("~/Home/Index");
        }
        protected string GetMimeMapping(string path)
        {
            string contentType;
            new FileExtensionContentTypeProvider().TryGetContentType(path, out contentType);
            return contentType ?? "application/octet-stream";
        }

        public UserResponse User
        {
            get
            {
                if (HttpContext.Session.GetString("Global_User") != null)
                    return HttpContext.Session.Get<UserResponse>("Global_User");
                return null;
            }
            set { HttpContext.Session.Set<UserResponse>("Global_User", value); }
        }

        public string Path
        {
            get
            {
                if (HttpContext.Session.GetString("Global_Path") != null)
                    return HttpContext.Session.Get<string>("Global_Path");
                return null;
            }
            set { HttpContext.Session.Set<string>("Global_Path", value); }
        }


        public bool IsLoggedIn
        {
            get
            {
                if (HttpContext.Session.GetString("Global_IsLoggedIn") != null)
                    return HttpContext.Session.Get<bool>("Global_IsLoggedIn");
                return false;
            }
            set { HttpContext.Session.Set<bool>("Global_IsLoggedIn", value); }
        }

        public bool IsSuperAdmin
        {
            get
            {
                if (HttpContext.Session.GetString("Global_IsSuperAdmin") != null)
                    return HttpContext.Session.Get<bool>("Global_IsSuperAdmin");
                return false;
            }
            set { HttpContext.Session.Set<bool>("Global_IsSuperAdmin", value); }
        }

        public Role Role
        {
            get
            {
                if (HttpContext.Session.GetString("Global_Role") != null)
                    return HttpContext.Session.Get<Role>("Global_Role");
                return null;
            }
            set { HttpContext.Session.Set<Role>("Global_Role", value); }
        }
    }
}
