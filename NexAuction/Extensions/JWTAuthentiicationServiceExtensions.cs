using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace NexAuction.Extensions
{
    
    //isme hum complete authentication hoge 
    public static class JWTAuthentiicationServiceExtensions
    {

        public static IServiceCollection AddAuthenticationCus(this IServiceCollection services, IConfiguration config)
        {
            var jwtkey = config["AppSetting:Key"];
            var jwtIssuer = config["AppSetting:Issuer"];
            var jwtAudience = config["AppSetting:Audience"];

            var googleClientId = config["GOOGLE_CLIENT_ID"];
            var googleClientSecret = config["GOOGLE_CLIENT_SECRET"];

            services.AddAuthentication(option =>
            {
                option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtkey!)),
    };
})
.AddGoogle(option =>
{
    option.ClientId = googleClientId!;
    option.ClientSecret = googleClientSecret!;
    // Google callback ke baad data kahan bhejega
    option.CallbackPath = "/signin-google";
});
            //user ko authorize karega yah admin hoga yah buyer
            services.AddAuthorization(option =>
            {
                option.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
                option.AddPolicy("Buyer", policy => policy.RequireRole("Buyer"));
            });
            return services;
        }
    }
}
