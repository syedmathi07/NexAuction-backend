using System.Diagnostics;

namespace NexAuction.API.Middleware
{
    public class LoggingMiddleware
    {
        //yeh middleware har http request ko moniter karega aur time note karega ke kitna time lia he request ne 
        private readonly RequestDelegate requestDelegate;
        private readonly ILogger<LoggingMiddleware> logger;

        public LoggingMiddleware(RequestDelegate requestDelegate, ILogger<LoggingMiddleware> logger)
        {
             this.requestDelegate = requestDelegate;
            this.logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var method = context.Request.Method;
            var path = context.Request.Path;

            logger.LogInformation("request started: "+  method, path);

            var stopwatch = Stopwatch.StartNew();
            
            // 2. Agle middleware/controller par bhejen
            await requestDelegate(context);

            stopwatch.Stop();

            var statuscode= context.Response.StatusCode;
            logger.LogInformation("request finished: " +method,path + "| status : " +statuscode + "| time : " + stopwatch.ElapsedMilliseconds);
        }
    }
}
