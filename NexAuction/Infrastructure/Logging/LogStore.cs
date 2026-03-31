using System.Collections.Concurrent;

namespace NexAuction.Infrastructure.Logging
{
    public class LogStore
    {
        // Thread-safe queue jo memory mein logs rakhegi
        public static ConcurrentQueue<string> Logs = new ConcurrentQueue<string>(); 
    }
}
