namespace NCC_MMS.Utilities
{
    public static class CookieHelper
    {
        public static void CookieSet(HttpContext context, string key, string value, int? expireTime)
        {
            CookieOptions option = new CookieOptions();

            if (expireTime.HasValue)
                option.Expires = DateTime.Now.AddMinutes(expireTime.Value);
            else
                option.Expires = DateTime.Now.AddMilliseconds(10);

            context.Response.Cookies.Append(key, value, option);
        }
    }
}