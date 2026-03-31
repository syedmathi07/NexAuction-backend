using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace NexAuction.API.Middleware
{
    public class WebSocketAuthMiddleware
    {
        //Masla yeh hai ke jab WebSocket request aati hai, toh Middleware context.User dhoondne nikalta hai, lekin tab tak token validate nahi hua hota
        //(kyunki token validation app.Map ke andar hai). Is wajah se NullReferenceException aati hai.
        //is lie hum websocket ke custom middleware bnaenge 


        /*
          Aapki observation bilkul sahi hai. app.Map ke andar logic rakhne se pipeline block ho rahi hai aur RateLimitingMiddleware jab context.User ko access karne ki koshish 
          karta hai toh usey user nahi milta, jis se 500 Internal Server Error aata hai.
          Isko fix karne ke liye hum aik dedicated WebSocketAuthMiddleware banayenge jo standard Authentication se pehle chalega.
         */

        private readonly RequestDelegate requestDelegate;
        private readonly IConfiguration configuration;

        public WebSocketAuthMiddleware(RequestDelegate requestDelegate, IConfiguration configuration)
        {
            this.requestDelegate = requestDelegate;
            this.configuration = configuration;
        }
        public async Task InvokeAsync(HttpContext context)
        {
            //agar request ko lega jiske yeh path aur query me access token hoga jo age jake token validate karenge 
            if (context.Request.Path.StartsWithSegments("/ws/auction") && context.Request.Query.ContainsKey("access_token"))
            {
                var token = context.Request.Query["access_token"].ToString().Trim();
                try
                {
                    var tokenhandler = new JwtSecurityTokenHandler(); //jwt token ko validate karne ke lie 
                    var key = Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("AppSetting__Key")!); //me env se le raha is lie underscore likha agar Iconfiguration se leta to AppSetting:Key likhta 

                    var principle = tokenhandler.ValidateToken(token, new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(key),
                        ValidateIssuer = true,
                        ValidIssuer = Environment.GetEnvironmentVariable("AppSetting__Issuer"),
                        ValidateAudience = true,
                        ValidAudience = Environment.GetEnvironmentVariable("AppSetting__Audience"),
                        ClockSkew = TimeSpan.Zero
                    }, out SecurityToken validatedToken);

                    context.User = principle; //context.User set karna takay RateLimiter use kar sakay

                }
                catch (Exception ex)
                {
                    //agar token invalid hoto switching protocol se pehle 401 dunga 
                    context.Response.StatusCode= StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("Invalid token for WebSocket connection");

                }

                await requestDelegate(context);
            }
            else
            {
                await requestDelegate(context);  //agar me else nahi likunga to request agar /ws/auction hue to proceed hoge warna sare request ko yahin ruk jaenge aur baki middlware
                //pipeline pe nahi jaenge 
            }




        }

    }
}
