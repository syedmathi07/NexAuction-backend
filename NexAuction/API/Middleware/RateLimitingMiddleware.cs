using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using System.Security.Claims;

namespace NexAuction.API.Middleware
{
    //Ye middleware check karega ke request kis endpoint par ja rahi hai.
    public class RateLimitingMiddleware
    {
        private readonly RequestDelegate requestDelegate;
        private readonly IRateLimitingService rateLimitingService;
        public RateLimitingMiddleware(RequestDelegate requestDelegate, IRateLimitingService rateLimitingService)
        {
            this.requestDelegate = requestDelegate;
            this.rateLimitingService = rateLimitingService;
        }
        public async Task Invoke(HttpContext context)
        {
            var path= context.Request.Path.ToString().ToLower();
            string key = "";
            bool IsAllowed = true;
            int Remaining = 0;
            DateTime? RetryAfter = null;

            //Masla yeh hai ke jab WebSocket request aati hai, toh Middleware context.User dhoondne nikalta hai, lekin tab tak token validate nahi hua hota
            //(kyunki token validation app.Map ke andar hai). Is wajah se NullReferenceException aati hai.

            // 1. LOGIN RATE LIMIT (Fixed Window)
            if (path.Contains("/api/auth/Login"))
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip"; //null value ese handle karna 
                key = $"rl:login:{ip}";
                (IsAllowed, Remaining, RetryAfter) = await rateLimitingService.CheckFixedWindowAsync(key, 5, TimeSpan.FromMinutes(1));
            }

            // 2.WEBSOCKET BIDDING RATE LIMIT (Sliding Window Counter)
            else if (path.Contains("/ws/auction"))
            {
                var userid = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value; //check karenge user authenticate he WebSocketAuthMiddleware se yah nahi  
                var identifier = userid?? context.Connection.RemoteIpAddress?.ToString() ?? "anon"; //jo user he uske UID use karenge warna ip address use karenge 

                key = $"rl:ws_connect:{identifier}";
                (IsAllowed, Remaining, RetryAfter) = await rateLimitingService.CheckSlidingWindowAsync(key, 20, TimeSpan.FromSeconds(30), 3);
            }

            if (!string.IsNullOrEmpty(key))
            {
                // HTTP HEADERS SET KARNA , har request ka header redis me save hoga 
                context.Response.Headers["X-RateLimit-Limit"] = path.Contains("login") ? "5" : "20";
                context.Response.Headers["X-RateLimit-Remaining"] = Remaining.ToString();

                if (!IsAllowed)
                {
                    context.Response.Headers["Retry-After"] = RetryAfter?.ToString("R");
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        Error = "to many request. slow down!"
                    });
                    return;
                }
            }
            
            await requestDelegate(context);
        }
        
    }
}
