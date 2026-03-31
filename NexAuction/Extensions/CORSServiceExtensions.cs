namespace NexAuction.Extensions
{
    public static class CORSServiceExtensions
    {
        //private readonly IServiceCollection services;
      
        public static IServiceCollection AddCustomCORS(this IServiceCollection services, IConfiguration config)
        {
            var origin = config["CorsSettings__Origin"];
            services.AddCors(option =>
            {
                option.AddPolicy("frontend", policy =>
                {
                    policy.WithOrigins(origin ?? "http://localhost:4200") // Agar .env mein value na mile toh backup ke liye default URL bhi de sakte hain
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials();
                });
            });
            return services;
        }
    }
}
