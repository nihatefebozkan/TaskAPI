using System.Globalization;
using Microsoft.AspNetCore.Http;
using TaskAPI.Core.Rules.Business;

namespace TaskAPI.Core.Middleware
{
    // İsteğin kültürünü erişim anahtarındaki "culture" claim'inden kurar (tr/en).
    // Girişsiz isteklerde varsayılan kültür kullanılır.
    public class CultureMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            var culture = AccountRules.ResolveCulture(context.User.FindFirst(AccountRules.CultureClaim)?.Value);
            var cultureInfo = CultureInfo.GetCultureInfo(culture);

            CultureInfo.CurrentCulture = cultureInfo;
            CultureInfo.CurrentUICulture = cultureInfo;

            await next(context);
        }
    }
}
