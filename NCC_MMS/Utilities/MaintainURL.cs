namespace NCC_MMS.Utilities
{
    public static class MaintainURL
    {
        public static string ReturnURL(HttpContext httpContext, string controllerName)
        {
            string cookieName = controllerName + "URL";
            string searchText = "/" + controllerName + "?";
            string returnURL = httpContext.Request.Headers["Referer"].ToString();

            if (returnURL.Contains(searchText))
            {
                returnURL = returnURL[returnURL.LastIndexOf(searchText)..];
                CookieHelper.CookieSet(httpContext, cookieName, returnURL, 30);
                return returnURL;
            }
            else
            {
                returnURL = httpContext.Request.Cookies[cookieName] ?? "/" + controllerName;
                return returnURL;
            }
        }
    }
}