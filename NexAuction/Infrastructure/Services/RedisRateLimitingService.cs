using NexAuction.Core.Interfaces;
using StackExchange.Redis;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace NexAuction.Infrastructure.Services
{
    public class RedisRateLimitingService:IRateLimitingService
    {
        private readonly IDatabase db; //redis ke db se baat karne ke lie 
        public RedisRateLimitingService(IConnectionMultiplexer redis) //IConnectionMultiplexer redis server se connect karne ke lie 
        {
            db= redis.GetDatabase();
        }

        // LOGIN: Fixed Window (Simple INCR + EXPIRE)
        public async Task<(bool IsAllowed, int Remaining, DateTime? RetryAfter)>
            CheckFixedWindowAsync(string key, int limit, TimeSpan window)
        {
            var current = await db.StringIncrementAsync(key); //is key se koi request hue to counter ke value ek barha dega 
            if(current ==1)
            {
                await db.KeyExpireAsync(key, window); //pehle request me db ko btaega ke 60 sec baad key expire kardena 
            }
            if(current > limit)
            {
                var ttl=  await db.KeyTimeToLiveAsync(key);
                return (false, 0, DateTime.UtcNow.Add(ttl ?? window));
            }
            return (true, limit - (int)current, null);
        }

        // BIDDING: Sliding Window Counter (Segmented approach)
        public async Task<(bool IsAllowed, int Remaining, DateTime? RetryAfter)> 
        CheckSlidingWindowAsync(string key, int limit, TimeSpan window, int segment)
        {
            long segemtDurationSec = (long)window.TotalSeconds / segment;
            long Currentsegment = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / segemtDurationSec;

            string memberkey = $"{key}:{Currentsegment}";
            var CurrentCount = await db.StringIncrementAsync(memberkey);

            // Pichle saare segments ka total nikalna
            long totalrequest = 0;
            for(int i = 0; i <segment; i++)
            {
                var val = await db.StringGetAsync($"{key}:{Currentsegment-i}");
                totalrequest +=(long)val;
            }
            if(totalrequest >limit)
            {
                return (false, 0, DateTime.UtcNow.AddSeconds(segemtDurationSec));
            }
            return (true, limit - (int)totalrequest, null);

//            IConnectionMultiplexer
// Redis ki INCR aur EXPIRE command kia hote hen
//redis key kia he ?

        }




    }
}
