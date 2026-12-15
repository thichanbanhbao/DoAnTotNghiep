using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;

namespace JobMarket.Web.Services
{
    /// <summary>
    /// [quality-docs] Cấu hình bảo mật tập trung: CSRF toàn cục, cookie an toàn, rate limit đăng nhập/quên mật khẩu,
    /// header bảo mật. Program.cs chỉ gọi AddJobMarketSecurity() và UseJobMarketSecurity().
    /// </summary>
    public static class SecurityConfig
    {
        public const string AuthPolicy = "auth";       // đăng nhập / đăng ký
        public const string ResetPolicy = "reset";     // quên / đặt lại mật khẩu

        public static IServiceCollection AddJobMarketSecurity(this IServiceCollection services, IWebHostEnvironment env)
        {
            var securePolicy = env.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

            // CSRF: tự động kiểm tra mọi POST/PUT/DELETE (trừ nơi gắn [IgnoreAntiforgeryToken] có chủ đích)
            services.Configure<MvcOptions>(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
            services.AddAntiforgery(o =>
            {
                o.HeaderName = "RequestVerificationToken";
                o.Cookie.Name = "JobMarket.Antiforgery";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = securePolicy;
            });

            // Cookie đăng nhập: HttpOnly + SameSite + Secure
            services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, o =>
            {
                o.Cookie.Name = "JobMarket.Auth";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = securePolicy;
                o.SlidingExpiration = true;
                o.AccessDeniedPath = "/Account/Login";
            });

            // Giới hạn tần suất (chống brute-force / spam email reset)
            services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.OnRejected = async (ctx, ct) =>
                {
                    ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                    await ctx.HttpContext.Response.WriteAsync("Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút.", ct);
                };
                o.AddPolicy(AuthPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                    "auth:" + Ip(http), _ => new FixedWindowRateLimiterOptions
                    { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
                o.AddPolicy(ResetPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                    "reset:" + Ip(http), _ => new FixedWindowRateLimiterOptions
                    { PermitLimit = 5, Window = TimeSpan.FromMinutes(15), QueueLimit = 0 }));
            });
            return services;
        }

        /// <summary>Gọi SAU app.UseRouting().</summary>
        public static IApplicationBuilder UseJobMarketSecurity(this IApplicationBuilder app)
        {
            app.UseRateLimiter();

            // Header bảo mật cơ bản + cấp cookie XSRF-TOKEN cho JavaScript (csrf.js)
            app.Use(async (ctx, next) =>
            {
                var h = ctx.Response.Headers;
                h["X-Content-Type-Options"] = "nosniff";
                h["X-Frame-Options"] = "SAMEORIGIN";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";

                if (HttpMethods.IsGet(ctx.Request.Method) &&
                    ctx.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
                {
                    var af = ctx.RequestServices.GetRequiredService<IAntiforgery>();
                    var tokens = af.GetAndStoreTokens(ctx);
                    ctx.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
                    {
                        HttpOnly = false, // JS cần đọc để gửi header
                        SameSite = SameSiteMode.Lax,
                        Secure = ctx.Request.IsHttps
                    });
                }
                await next();
            });
            return app;
        }

        private static string Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
