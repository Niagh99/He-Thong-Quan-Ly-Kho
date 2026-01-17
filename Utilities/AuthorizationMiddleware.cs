using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace DoAnCoSo.Utilities
{
    public class AuthorizationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IHttpContextAccessor _httpContextAccessor;
        
        public AuthorizationMiddleware(RequestDelegate next, IHttpContextAccessor httpContextAccessor)
        {
            _next = next;
            _httpContextAccessor = httpContextAccessor;
        }
        
        public async Task InvokeAsync(HttpContext context)
        {
            string path = context.Request.Path.Value?.ToLower() ?? "";
            
            // Skip authentication for login page and static files
            if (path.Contains("/account/login") || 
                path.Contains("/account/accessdenied") || 
                path.StartsWith("/lib/") || 
                path.StartsWith("/css/") || 
                path.StartsWith("/js/") || 
                path.StartsWith("/images/"))
            {
                await _next(context);
                return;
            }
            
            // Check if user is logged in
            bool isLoggedIn = context.Session.GetInt32("UserID").HasValue || 
                             !string.IsNullOrEmpty(context.Request.Cookies["UserID"]);
                
            if (!isLoggedIn)
            {
                // Redirect to login page
                context.Response.Redirect("/Account/Login");
                return;
            }
            
            // Continue processing
            await _next(context);
        }
    }
    
    // Extension method to add middleware to the pipeline
    public static class AuthorizationMiddlewareExtensions
    {
        public static IApplicationBuilder UseAuthorizationMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<AuthorizationMiddleware>();
        }
    }
} 