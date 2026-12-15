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

            var accept = context.Request.Headers["Accept"].ToString();
            bool mayBeHtml = string.IsNullOrEmpty(Path.GetExtension(path)) &&
                             (accept.Contains("text/html", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(accept));

            if (!mayBeHtml || HttpMethods.IsPost(context.Request.Method))
            {
                await _next(context);
                return;
            }

            var originalBody = context.Response.Body;
            using var buffer = new MemoryStream();
            context.Response.Body = buffer;

            try
            {
                await _next(context);

                buffer.Seek(0, SeekOrigin.Begin);
                var contentType = context.Response.ContentType ?? "";

                if (contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase) &&
                    context.Response.StatusCode == StatusCodes.Status200OK)
                {
                    using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 4096, leaveOpen: true);
                    string html = await reader.ReadToEndAsync();
                    string cleaned = SanitizeHtmlOutput(html);
                    byte[] bytes = Encoding.UTF8.GetBytes(cleaned);
                    context.Response.ContentLength = bytes.Length;
                    await originalBody.WriteAsync(bytes, 0, bytes.Length);
                }
                else
                {
                    await buffer.CopyToAsync(originalBody);
                }
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        }

        private static string SanitizeHtmlOutput(string html)
        {
            if (string.IsNullOrEmpty(html)) return html;

            string result = HtmlCommentRegex.Replace(html, "");

            result = InlineScriptBlockRegex.Replace(result, match =>
            {
                string openTag = match.Groups[1].Value;
                string scriptBody = match.Groups[2].Value;
                string closeTag = match.Groups[3].Value;

                if (string.IsNullOrWhiteSpace(scriptBody))
                {
                    return openTag + closeTag;
                }

                string cleanScript = JsBlockCommentRegex.Replace(scriptBody, "");
                cleanScript = JsLineCommentRegex.Replace(cleanScript, "$1");
                cleanScript = ConsoleLogRegex.Replace(cleanScript, "");
                cleanScript = MultiBlankLinesRegex.Replace(cleanScript, "\n");
                return openTag + cleanScript.Trim() + closeTag;
            });

            result = MultiBlankLinesRegex.Replace(result, "\n");
            return result;
        }
    }
}
