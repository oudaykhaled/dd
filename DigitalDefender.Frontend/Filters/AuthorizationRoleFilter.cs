using DigitalDefender.Frontend.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DigitalDefender.Frontend.Filters
{
    public class AuthorizationRoleFilter : ActionFilterAttribute
    {
        private ISessionHelper _sessionHelper;
        private string[] _resourcesName;

        public AuthorizationRoleFilter(params string[] resourcesName)
        {
            _resourcesName = resourcesName;
        }


        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string controllerName = filterContext.RouteData.Values["controller"].ToString().ToLower();
            string actionName = filterContext.RouteData.Values["action"].ToString().ToLower();

            _sessionHelper = (ISessionHelper)filterContext.HttpContext.RequestServices.GetService(typeof(ISessionHelper));

            bool hasRight = _sessionHelper.Role != null ? _resourcesName.Contains(_sessionHelper.Role.Tag) : false;

            if (!hasRight)
            {
                if (filterContext.HttpContext.Request.Headers["Referer"].Count() > 0)
                    filterContext.Result = new RedirectResult(filterContext.HttpContext.Request.Headers["Referer"]);
                if(_sessionHelper.Path != null)
                    filterContext.Result = new RedirectResult($"~{_sessionHelper.Path}");
                else
                    filterContext.Result = new RedirectResult("~/CMS/Index");
            }
        }
    }
}
