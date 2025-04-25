using DigitalDefender.Frontend.Helpers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;

namespace DigitalDefender.Frontend.Filters
{
    public class AuthorizationFilter : ActionFilterAttribute
    {
        /// <summary>
        /// The resource name
        /// </summary>
        private string resourceName;
        /// <summary>
        /// The resources name
        /// </summary>
        private string[] resourcesName;

        protected DataHelper _dataHelper;

        protected SessionHelper _sessionHelper;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthorizationFilter"/> class.
        /// </summary>
        public AuthorizationFilter(DataHelper dataHelper, SessionHelper sessionHelper)
        {
            _dataHelper = dataHelper;
            _sessionHelper = sessionHelper;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthorizationFilter"/> class.
        /// </summary>
        /// <param name="resourceName">Name of the resource.</param>
        public AuthorizationFilter(string resourceName)
        {
            this.resourceName = resourceName;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthorizationFilter"/> class.
        /// </summary>
        /// <param name="resourcesName">Name of the resources.</param>
        public AuthorizationFilter(params string[] resourcesName)
        {
            this.resourcesName = resourcesName;
        }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {

            string controllerName = filterContext.RouteData.Values["controller"].ToString().ToLower();
            string actionName = filterContext.RouteData.Values["action"].ToString().ToLower();

            string url = "/" + controllerName + "/" + actionName;

            if (actionName != "login" && actionName != "signin") // ActionName
            {
                _dataHelper = (DataHelper)filterContext.HttpContext.RequestServices.GetService(typeof(IDataHelper));
                _sessionHelper = (SessionHelper)filterContext.HttpContext.RequestServices.GetService(typeof(ISessionHelper));

                bool hasRight = false;

                string relativeUrl = filterContext.HttpContext.Request.Path;
                string mainAction = "/Index";

                //main action added since MVC does not recognize the main action since its default
                if (!string.IsNullOrWhiteSpace(filterContext.HttpContext.Request.QueryString.ToUriComponent()))
                    relativeUrl += filterContext.HttpContext.Request.QueryString.ToUriComponent();

                if (!string.IsNullOrWhiteSpace(resourceName))
                    relativeUrl = resourceName;

                if (!relativeUrl.Equals("/") && !relativeUrl.Equals("/User/Logout"))
                {
                    if (!hasRight)
                    {
                        if (filterContext.HttpContext.Request.Headers["Referer"].Count() > 0) //..UrlReferrer
                            filterContext.Result = new RedirectResult(filterContext.HttpContext.Request.Headers["Referer"]);//.AbsolutePath);
                        else
                            filterContext.Result = new RedirectResult("/");
                    }
                }
            }
        }
        private static Uri GetUri(HttpRequest request)
        {
            var builder = new UriBuilder();
            builder.Scheme = request.Scheme;
            builder.Host = request.Host.Value;
            builder.Path = request.Path;
            builder.Query = request.QueryString.ToUriComponent();
            return builder.Uri;
        }
    }
}
