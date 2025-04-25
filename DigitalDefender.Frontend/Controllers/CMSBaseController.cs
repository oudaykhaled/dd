using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using DigitalDefender.Application.Logging;
using DigitalDefender.Frontend.Helpers;

namespace DigitalDefender.Frontend.Controllers
{
    public class CMSBaseController : BaseController
    {
        public CMSBaseController(ILogEngine logEngine,
            IDataHelper dataHelper,
            ISessionHelper sessionHelper)
            : base(logEngine, dataHelper, sessionHelper)
        {
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (User != null || ControllerContext.ActionDescriptor.ActionName == "Login" || IsAllowedAnonymousAction)
            {
                base.OnActionExecuting(context);
            }
            else
                context.Result = new RedirectResult("~/CMS/SignIn");
        }
    }
}
