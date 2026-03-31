using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;
using NexAuction.Infrastructure.Persistence;
using StackExchange.Redis;
using System;
using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;

namespace NexAuction.API.WebSockets
{//ws://localhost:7239/ws/auction/YOUR_PRODUCT_ID?access_token=YOUR_JWT_TOKEN
    public class WebSocketHandler
    {
        private static ConcurrentDictionary<Guid, AuctionRoom> auctionroom = new();
        private readonly IServiceScopeFactory scopeFactory;
        private readonly IDatabase db;

        public WebSocketHandler(IServiceScopeFactory scopeFactory,IConnectionMultiplexer redis)
        {
            this.scopeFactory = scopeFactory;
            db = redis.GetDatabase();
        }

        public async Task HandleConnection(HttpContext context, Guid productid)
        {//Raw WebSocket handler mein User ID claims se nikalne ka tareeka thora mukhtalif hota hai kyunki hum Controller ke bahar hain.
         //Aapko User ID HandleConnection method mein nikalni chahiye (kyunki wahan HttpContext mojood hota hai) aur phir usey baaki methods mein pass karna chahiye.
            var useridclaim = context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
            if(string.IsNullOrEmpty(useridclaim))
            {
                context.Response.StatusCode = 429;
                return;
            }
            Guid userid = Guid.Parse(useridclaim);
            if(context.WebSockets.IsWebSocketRequest)
            {
                using var websockets = await context.WebSockets.AcceptWebSocketAsync();//http request ko  websocket handshake me convert karega 
                var socketlist = auctionroom.GetOrAdd(productid, new AuctionRoom()); // GetOrAdd check karega productId list me hue to list return kaarega, agar nahi hue to add kar dega
                if(socketlist.Sockets==null)
                {
                    socketlist.Sockets = new List<WebSocket>(); //Agar kisi wajah se Sockets null hai toh naya bana den
                }
                 lock (socketlist.Sockets)//list thread safe nahi, is liye lock use kia he take system me ek waqt me ek socket add ho auction room ke list me race condition nahi ho
                {
                    socketlist.Sockets.Add(websockets);//har user jiska switcprotovcol hua he usko websocket ke list me add kia he
                }
                if(!socketlist.TimerStarted)
                {
                    //socketlist.TimerStarted = true;
                    ////await StartAuctionTimer(productid);
                    //_ = StartAuctionTimer(productid);
                    lock(socketlist)
                    {
                        if(!socketlist.TimerStarted)
                        {
                            socketlist.TimerStarted= true;
                            _ = StartAuctionTimer(productid);
                            Console.WriteLine("--- Timer Started for the first time ---");
                        }
                    }
                }
                try
                {
                    await ReceiveMessages(websockets, productid, userid);
                }
                catch(Exception ex)
                {
                    Console.WriteLine($"Socket Error: {ex.Message}");

                }
                finally
                {
                    // Jab loop khatam ho (disconnect), toh list se nikaal dein
                    lock (socketlist.Sockets)
                    {
                        socketlist.Sockets.Remove(websockets);
                    }
                }
                //await ReceiveMessages(websockets, productid, userid);

            }
        }
        private async Task ReceiveMessages(WebSocket webSocket, Guid productid, Guid Userid)
        {
            var buffer = new byte[1024 * 4];
            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if(result.MessageType == WebSocketMessageType.Text)
                {
                    var jsonstring = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    try
                    {
                        var biddata = JsonConvert.DeserializeObject<WebSocketBidMessage>(jsonstring);

                        if (biddata?.Action == "PLACE_BID") //agar user action me PLACE_BID dega to amount redis aur db me store hoge 
                        {// Bid processing (Redis + DB)

                            await ProcessBid(productid, biddata.Amount, Userid);
                        }
                    }
                    catch(Exception ex)
                    {
                        Console.WriteLine($"Invalid JSON received: {ex.Message}");
                    }
                }
                else if(result.MessageType == WebSocketMessageType.Close)
                {
                    //auctionroom[productid].Sockets.Remove(webSocket);
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", CancellationToken.None);
                }
            }
        }

        private async Task ProcessBid(Guid productid, decimal amount,Guid userid)
        {
            try
            {


                using var scope = scopeFactory.CreateScope();
                var dbcontext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                Console.WriteLine($"[DB DEBUG] Checking Auction for Product: {productid}");
                var productExists = await dbcontext.products.AnyAsync(p => p.ProductId == productid);
                if (!productExists)
                {
                    Console.WriteLine($"[DB ERROR] Product with ID {productid} does not exist in Products table. Insertion aborted.");
                    return;
                }


                var auction = await dbcontext.auctions.FirstOrDefaultAsync(a => a.ProductId == productid && a.Status == "active"); //chech karga auction pehle se chal rahe yah nahi
                if (auction == null)
                {
                    Console.WriteLine("[DB DEBUG] No active auction found. Creating new one...");

                    auction = new Auctions
                    {
                        AuctionId = Guid.NewGuid(),
                        ProductId = productid,
                        StartTime = DateTime.UtcNow,
                        Status = "active"
                    };
                    //await dbcontext.AddAsync(auction);
                    await dbcontext.auctions.AddAsync(auction);
                    await dbcontext.SaveChangesAsync();
                    Console.WriteLine($"[DB SUCCESS] New Auction Created: {auction.AuctionId}");

                }
                // 1. Redis High Bid Check
                string rediskey = $"auction:highbid:{productid}";
                var cachebid = await db.StringGetAsync(rediskey);// is key pe value hue to return karega agar nahi hue to null return karega 
                decimal currentbid = cachebid.HasValue ? (decimal)cachebid : 0; //Ternary opeation matlab: cachebid.HasValue agar cachebid me value hoge to true hoga yah false hoga 
                                                                                //agar cachebid.HasValue ? matlab: true, value hue to value ko decimal me convert karega aur agar value nahi hue to zero deega 

                //Ternary opeation ke elawa dusra tareka 
                //if (cachebid.HasValue)
                //{
                //    // Agar Redis mein purani bid hai, toh wo uthao
                //    currentbid = (decimal)cachebid;
                //}
                //else
                //{
                //    // Agar Redis khali hai (matlab abhi tak koi bid nahi aayi), toh 0 maano
                //    currentbid = 0;
                //}

                if (amount > currentbid)
                {
                    var auction1 = await dbcontext.auctions.FirstOrDefaultAsync(a => a.ProductId == productid && a.Status == "active");
                    if (auction1 != null)
                    {
                        Console.WriteLine($"[DB DEBUG] Valid bid {amount} is higher than current {currentbid}. Saving Bid...");

                        var newbid = new Bids //auction pehele se he uper dhund le the 
                        {
                            BidID = Guid.NewGuid(),
                            AuctionId = auction1.AuctionId,
                            UID = userid,
                            Amount = amount,
                            Timestamp = DateTime.UtcNow,
                        };
                        await dbcontext.bids.AddAsync(newbid);
                        await dbcontext.SaveChangesAsync();

                        await db.StringSetAsync(rediskey, (double)amount);
                        await BroadcastToRoom(productid, $"NEW_BID: {amount}");
                        Console.WriteLine("[DB SUCCESS] Bid saved successfully!");

                    }

                }
                else
                {
                    Console.WriteLine($"[BID REJECTED] Amount {amount} is lower than current high {currentbid}"); 
                }
            }
            catch(Exception ex)
            {
                // YAHAN ASLI ERROR NAZAR AAYEGA
                Console.WriteLine($"[CRITICAL ERROR] DB Persistence failed: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"[INNER ERROR] {ex.InnerException.Message}");
            }

        }
        private async Task StartAuctionTimer(Guid productid)
        {
            var room = auctionroom[productid];
            while(room.Secoundleft >0)
            {
                await Task.Delay(1000);
                room.Secoundleft--;
                await BroadcastToRoom(productid, $"TIMER:{room.Secoundleft}");
            }
            //jab 60 sec pure honge to auction closed hojaega 
            await CloseAuction(productid);
        }
        private async Task CloseAuction(Guid productid)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var dbcontext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                Console.WriteLine($"[TIMER DEBUG] Timer ended. Attempting to close auction for Product: {productid}");

                var auction = await dbcontext.auctions.FirstOrDefaultAsync(a => a.ProductId == productid && (a.Status.ToLower() == "active" || a.Status=="action"));
                if (auction != null)
                {
                    Console.WriteLine($"[TIMER DEBUG] Found active auction: {auction.AuctionId}. Changing status to closed.");

                    auction.Status = "closed"; //yahan trigger fire hoga 
                    auction.LastEventId = Guid.NewGuid(); // Ye column trigger ke liye hai
                    dbcontext.Update(auction);

                    int result=  await dbcontext.SaveChangesAsync();
                    if(result > 0)
                    {
                        Console.WriteLine("[TIMER DEBUG] DB Update Successful. Broadcasting message...");
                        await BroadcastToRoom(productid, "AUCTION_CLOSED");
                    }
                    else
                    {
                        Console.WriteLine("[TIMER DEBUG] DB Update failed: No rows affected.");
                    }
                    //await BroadcastToRoom(productid, "AUCTION_CLOSED");
                }
                else
                {
                    // Agar yahan aata hai toh matlab query ne record nahi dhoonda
                    Console.WriteLine($"[TIMER ERROR] No ACTIVE auction found in DB for Product ID: {productid}");


                }
            }
            catch(Exception ex)
            {
                Console.WriteLine($"[TIMER CRITICAL ERROR] Exception in CloseAuction: {ex.Message}");
                if(ex.InnerException != null)
                {
                    Console.WriteLine($"[TIMER INNER ERROR] {ex.InnerException.Message}");
                }
            }
        }
        private async Task BroadcastToRoom(Guid productid, string message)
        {
            if (auctionroom.TryGetValue(productid, out var room))
            {
                var buffer = Encoding.UTF8.GetBytes(message);
                foreach(var socket in room.Sockets.ToList())
                {
                    if(socket.State == WebSocketState.Open)
                    {
                        await socket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                }
            }
        }
        //public ClaimsPrincipal ValidateToken(string token) //yeh token se claim extract karega 
        //{//Raw WebSockets mein [Authorize] attribute kaam nahi karta kyunki ye controller nahi hai. Isliye humein Manual Validation karni parrti hai.
        //    try
        //    {
        //        var tokenhandler = new JwtSecurityTokenHandler(); //jwt token ko validate karne ke lie 
        //        var key = Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("AppSetting__Key")!); //me env se le raha is lie underscore likha agar Iconfiguration se leta to AppSetting:Key likhta 

        //        tokenhandler.ValidateToken(token, new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        //        {
        //            ValidateIssuerSigningKey = true,
        //            IssuerSigningKey = new SymmetricSecurityKey(key),
        //            ValidateIssuer = true,
        //            ValidIssuer = Environment.GetEnvironmentVariable("AppSetting__Issuer"),
        //            ValidateAudience = true,
        //            ValidAudience = Environment.GetEnvironmentVariable("AppSetting__Audience"),
        //            ClockSkew = TimeSpan.Zero
        //        }, out SecurityToken validatedToken);

        //        return new ClaimsPrincipal(new ClaimsIdentity(((JwtSecurityToken)validatedToken).Claims, "Jwt")); //agar kese user ke multiple claim(role ) hue to unko bhi extract karega 
        //    }
        //    catch
        //    {
        //        return null;// Token invalid hai
        //    }
        //}
    }
}
//4.Postman se Test kaise karein?
//Postman mein WebSocket request banate waqt:
//URL: ws://localhost:7239/ws/auction/YOUR_PRODUCT_ID?access_token=YOUR_JWT_TOKEN
//Connect dabayein.
//Agar token sahi hai, toh timer shuru ho jayega.
//Message bhejte waqt (Bidding):
//JSON select karein aur ye bhejrein:
//code
//JSON
//{
//    "Action": "PLACE_BID",
//  "Amount": 5000,
//  "ProductId": "YOUR_PRODUCT_ID"
//}