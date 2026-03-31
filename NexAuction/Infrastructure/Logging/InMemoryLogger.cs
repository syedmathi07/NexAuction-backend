using Microsoft.Extensions.Logging;
namespace NexAuction.Infrastructure.Logging
{
    /* 
     The Storage: Hum ek static ConcurrentQueue<string> banate hain. ConcurrentQueue isliye takay jab ek saath 100 users ke logs aayein, toh system crash na ho.
The Logger (InMemoryLogger.cs): Ye .NET ke ILogger interface ko implement karta hai. Jab bhi aap kisi controller mein _logger.LogInformation("Login started") likhenge, ye class us message ko uthayegi aur hamari ConcurrentQueue mein Enqueue (add) kar degi.
The Provider: Ek ILoggerProvider banaya jata hai jo .NET ko batata hai ke "Bhai, default logging choro, mera wala InMemoryLogger use karo."
The Retrieval (The Goal): Iska asal faida tab hai jab aap AuthController mein ek endpoint banayenge GET /api/auth/logs. Ye endpoint us ConcurrentQueue ko list mein convert karke return karega, takay aap browser mein dekh saken ke server par kya chal raha hai.
     
    1. In-Memory Logging Flow
Aapne Serilog ya File logging use nahi karni, sirf RAM (Memory) mein logs rakhne hain.
The Storage: Hum ek static ConcurrentQueue<string> banate hain. ConcurrentQueue isliye takay jab ek saath 100 users ke logs aayein, toh system crash na ho.
The Logger (InMemoryLogger.cs): Ye .NET ke ILogger interface ko implement karta hai. Jab bhi aap kisi controller mein _logger.LogInformation("Login started") likhenge, ye class us message ko uthayegi aur hamari ConcurrentQueue mein Enqueue (add) kar degi.
The Provider: Ek ILoggerProvider banaya jata hai jo .NET ko batata hai ke "Bhai, default logging choro, mera wala InMemoryLogger use karo."
The Retrieval (The Goal): Iska asal faida tab hai jab aap AuthController mein ek endpoint banayenge GET /api/auth/logs. Ye endpoint us ConcurrentQueue ko list mein convert karke return karega, takay aap browser mein dekh saken ke server par kya chal raha hai.

     */
    public class InMemoryLogger : ILogger
    {
        private readonly string CategoryName;
        public InMemoryLogger(string CategoryNam)
        {
            this.CategoryName = CategoryNam;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var message = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]  [{logLevel}] [{CategoryName}] : {formatter(state, exception)}";
        }
    }
    public class InMemoryLoggerProvider : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryname) => new InMemoryLogger(categoryname);
        //{
        //    new InMemoryLogger(categoryname);
        //}
        public void Dispose() { }
    }

}