using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace JobMarket.Web.Services
{
    public class SourceProtectionMiddleware
    {
        private readonly RequestDelegate _next;

        private static readonly string[] BlockedExtensions = new[]
        {
            ".cs", ".cshtml", ".csproj", ".sln", ".ascx", ".sql", ".pkl", ".py", ".env", ".config"
        };

        private static readonly Regex HtmlCommentRegex = new(@"<!--(?!\[if)[\s\S]*?-->", RegexOptions.Compiled);
        private static readonly Regex MultiBlankLinesRegex = new(@"(\r?\n\s*){2,}", RegexOptions.Compiled);
        private static readonly Regex InlineScriptBlockRegex = new(@"(<script\b[^>]*>)([\s\S]*?)(</script>)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex JsBlockCommentRegex = new(@"/\*[\s\S]*?\*/", RegexOptions.Compiled);
        private static readonly Regex JsLineCommentRegex = new(@"(^|[\r\n\t ])//[^\r\n]*", RegexOptions.Compiled);
        private static readonly Regex ConsoleLogRegex = new(@"console\.(log|debug|info)\s*\([^;]*\)\s*;?", RegexOptions.Compiled);

        public SourceProtectionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? "";

            foreach (var ext in BlockedExtensions)
            {
                if (path.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
            }

            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.Remove("Server");
                headers.Remove("X-Powered-By");
                headers.Remove("X-AspNet-Version");
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "SAMEORIGIN";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                return Task.CompletedTask;
            });

            await _next(context);
        }
    }
}
