using System.Net;
using System.Text.Json;

namespace NexAuction.API.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate next;
        private readonly ILogger<ExceptionMiddleware> logger;
        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            this.next = next;
            this.logger = logger;
        }
        public async Task Invoke(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                logger.LogError("something went wrong: " + ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }
        private static Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            // Agar response start ho chuka hai (e.g. WebSocket handshake ho gaya), 
            // toh hum headers change nahi kar sakte
            if(context.Response.HasStarted)
            {
                return Task.CompletedTask;          // Sirf log karein aur return ho jayein

            }


            context.Response.ContentType = "application/json";
            context.Response.StatusCode = 500;


            var response = new
            {
                statuscode = context.Response.StatusCode,
                message = "Internal Server Error. Please try again later.",
                detailed = ex.Message
            };
            return context.Response.WriteAsync(JsonSerializer.Serialize(response));

        }
    }
}


/* 
 Custom Exception Middleware Flow
Ye aapki application ka "Safety Net" (Hifazati Jaal) hai.
The Catch-All: Request pipeline mein ye sabse upar hota hai.
Flow:
User ne request bheji.
Controller mein koi error aa gaya (e.g., Database down hai).
App crash hone ke bajaye, control seedha is Middleware ke catch block mein chala jayega.
Logging: Middleware hamare InMemoryLogger ko use karke error log karega.
Clean Response: User ko "Yellow Screen of Death" ya lamba-chora stack trace nahi dikhega. Middleware ek saaf-suthra JSON return karega: { "message": "Something went wrong", "statusCode": 500 }. 
 
 
 */