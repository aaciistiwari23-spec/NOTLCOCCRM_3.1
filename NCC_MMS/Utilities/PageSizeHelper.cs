using Microsoft.AspNetCore.Mvc.Rendering;

namespace NCC_MMS.Utilities
{
    public static class PageSizeHelper
    {
        private const string CookiePrefix = "PageSize_";


        public static int SetPageSize(HttpContext httpContext, int? pageSizeID, string controllerName)
        {
            int pageSize = 10;
            string cookieName = CookiePrefix + controllerName;

            // If user selected a new page size
            if (pageSizeID.HasValue && pageSizeID.Value > 0)
            {
                pageSize = pageSizeID.Value;
                httpContext.Response.Cookies.Append(cookieName, pageSize.ToString(),
                    new CookieOptions { Expires = DateTimeOffset.Now.AddDays(30) });
            }
            else
            {
                // Otherwise read from cookie if available
                if (httpContext.Request.Cookies.TryGetValue(cookieName, out string? cookieValue))
                {
                    if (int.TryParse(cookieValue, out int storedSize))
                    {
                        pageSize = storedSize;
                    }
                }
            }

            return pageSize;
        }


        public static SelectList PageSizeList(int pageSize)
        {
            var sizes = new List<int> { 5, 10, 20, 50, 100 };
            return new SelectList(sizes, pageSize);
        }
    }
}
