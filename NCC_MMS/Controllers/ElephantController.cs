using Microsoft.AspNetCore.Mvc.Filters;
using NCC_MMS.Utilities;

namespace NCC_MMS.CustomControllers
{
    public class ElephantController : CognizantController
    {
        internal string[] ActionsWithURL =
        [
            "Details", "Create", "Edit", "Delete", "Archive"
        ];

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (ActionsWithURL.Contains(ActionName()))
            {
                ViewData["returnURL"] = MaintainURL.ReturnURL(HttpContext, ControllerName());
            }
            else if (ActionName() == "Index")
            {
                CookieHelper.CookieSet(HttpContext, ControllerName() + "URL", "", -1);
            }

            base.OnActionExecuting(context);
        }

        public override Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (ActionsWithURL.Contains(ActionName()))
            {
                ViewData["returnURL"] = MaintainURL.ReturnURL(HttpContext, ControllerName());
            }
            else if (ActionName() == "Index")
            {
                CookieHelper.CookieSet(HttpContext, ControllerName() + "URL", "", -1);
            }

            return base.OnActionExecutionAsync(context, next);
        }
    }
}