
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Services;
using StackExchange.Redis;

namespace NexAuction.Extensions
{
    public static class RateLimitingExtensions
    {
        public static IServiceCollection AddRateLimitingCus(this IServiceCollection services,IConfiguration configuration)
        {
            var rediscon = Environment.GetEnvironmentVariable("REDIS_CONNECTION") ?? "localhost:6379";
            //mene var rediscon =  config["REDIS_CONNECTION"]; is lie use nahi kia q k redis appsetting.json, .env file har jagah dundega REDIS_CONNECTION" kahan he 
            // agar Environment.GetEnvironmentVariable("REDIS_CONNECTION") me redis sirf .env file dekhega 

            // Strict connection ko khatam karne ke liye ye settings zaroori hain
            var option = new ConfigurationOptions
            {
                EndPoints = { rediscon },
                AbortOnConnectFail = false, // Yeh line app ko crash hone se bachayegi
                ConnectRetry = 5,
                ConnectTimeout = 10000 // 10 seconds ka time dein connect hone ke liye
            };

            try
            {
                var redis = ConnectionMultiplexer.Connect(option); //yeh connect karega redis aur api ko 
                services.AddSingleton<IConnectionMultiplexer>(redis); //IConnectionMultiplexer heavy obj  he is liye singleton use kia he pure app me sigle obj bnaega 
            }
            catch (Exception ex)
            {
                Console.WriteLine("redis connection failed: " + ex.Message);
            }
            services.AddSingleton<IRateLimitingService, RedisRateLimitingService>();

            return services;

        }
    }
}
