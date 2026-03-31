namespace NexAuction.Core.Interfaces
{
    public interface IRateLimitingService
    {
        //fixed window for login 
        Task<(bool IsAllowed, int Remaining, DateTime? RetryAfter)> CheckFixedWindowAsync(string key, int limit, TimeSpan window);

        //sliding window counter  for bid:
        Task<(bool IsAllowed, int Remaining, DateTime? RetryAfter)> CheckSlidingWindowAsync(string key, int limit, TimeSpan window, int segment);
    }
}
