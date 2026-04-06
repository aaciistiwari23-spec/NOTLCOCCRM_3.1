using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.RegularExpressions;

namespace NCC_MMS.CustomControllers
{
    public class CognizantController : Controller
    {
        internal string ControllerName()
        {
            return ControllerContext.RouteData.Values["controller"]?.ToString() ?? string.Empty;
        }

        internal string ActionName()
        {
            return ControllerContext.RouteData.Values["action"]?.ToString() ?? string.Empty;
        }

        internal static string SplitCamelCase(string input)
        {
            return Regex.Replace(input, "([A-Z])", " $1", RegexOptions.Compiled).Trim();
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            string controllerFriendlyName = SplitCamelCase(ControllerName());
            ViewData["ControllerName"] = ControllerName();
            ViewData["ControllerFriendlyName"] = controllerFriendlyName;
            ViewData["ActionName"] = ActionName();
            ViewData["ActionNameLowerCase"] = ActionName().ToLower();
            ViewData["Title"] = controllerFriendlyName + " " + ActionName();
            base.OnActionExecuting(context);
        }

        public override Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            string controllerFriendlyName = SplitCamelCase(ControllerName());
            ViewData["ControllerName"] = ControllerName();
            ViewData["ControllerFriendlyName"] = controllerFriendlyName;
            ViewData["ActionName"] = ActionName();
            ViewData["ActionNameLowerCase"] = ActionName().ToLower();
            ViewData["Title"] = controllerFriendlyName + " " + ActionName();
            return base.OnActionExecutionAsync(context, next);
        }
    }
}