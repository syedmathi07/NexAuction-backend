using Microsoft.EntityFrameworkCore;
using NexAuction.Core.DTO.Events;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Persistence;

namespace NexAuction.Infrastructure.BackgroundServices
{// Ye worker har 5 second baad OutboxEvents table check karega jahan IsProcessed == true (Trigger ne set kiya) hai.
 // OutboxPollerWorker sare processing (outboxevent check karte rahe kahi auction closed hua he to uska msg producer ko bhejega )
    public class OutboxPollerWorker : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly IMessageBus messageBus;
        private readonly ILogger<OutboxPollerWorker> logger;

        public OutboxPollerWorker(IServiceScopeFactory scopeFactory, IMessageBus messageBus, ILogger<OutboxPollerWorker> logger)
        {
            this.scopeFactory = scopeFactory;
            this.messageBus = messageBus;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken) //long running operation he, jab tak stop nahi hoga jab tak stop async call nahi ho
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    using (var scope = scopeFactory.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                        // 1. Detect New Signal: Jo Trigger ne insert kiya (IsProcessed = true)
                        var pendingevent = await context.outboxEvents
                            //.AsNoTracking() //sirf data Read kar raha hai dispatch karne ke liye, toh query mein .AsNoTracking() use kia.Isse memory kam consume hoti hai aur speed barhti hai.
                           .Where(x => x.EventType == "Auction_Closed" && x.IsProcessed == true)
                           .ToListAsync(stoppingToken);

                        foreach (var ev in pendingevent)
                        {
                            try
                            {
                                var auctionid = Guid.Parse(ev.Payload);
                                // jis user ne auction win kia use detail lenge 
                                var winnerdetails = await (from b in context.bids
                                                           join u in context.users
                                                           on b.UID equals u.UID
                                                           where (b.AuctionId == auctionid)
                                                           orderby b.Amount descending
                                                           select new
                                                           {
                                                               u.UID,
                                                               u.Email,
                                                               b.Amount,
                                                           })
                                                           .FirstOrDefaultAsync(stoppingToken);
                                if (winnerdetails != null)
                                {
                                    ev.IsProcessed = false; //otboxevent ka status trigger ne true kia tha abh rabbiatmq ko bhejne ke baad isprocess false kia he take agli bar query me nahi aye 
                                    var auctionstatus = await context.auctions.FindAsync(auctionid);
                                    if (auctionstatus != null)
                                    {
                                        auctionstatus.Status = "shipped";
                                        auctionstatus.EndTime = DateTime.UtcNow;
                                    }
                                    // DB Save pehle karein takay loop foran break ho jaye
                                    await context.SaveChangesAsync(stoppingToken);
                                    Console.WriteLine($"[POLLER] DB Updated for Auction {auctionid}. Now sending to RabbitMQ...");



                                    var auctionevent = new AuctionFinalizedEvent
                                    {
                                        AuctionId = auctionid,
                                        WinnerId = winnerdetails.UID,
                                        FinalPrice = winnerdetails.Amount,
                                        WinnerEmail = winnerdetails.Email
                                    };
                                    //yeh signal (auctionevent) ko mere publisher messageBus ko bhejunga 
                                    await messageBus.PublishAuctionFinalized(auctionevent);
                                    Console.WriteLine($"[POLLER SUCCESS] Signal dispatched to RabbitMQ.");



                                    //var auctionstatus = await context.auctions.findasync(auctionid);

                                    //if (auctionstatus != null)
                                    //{
                                    //    auctionstatus.EndTime = DateTime.UtcNow;
                                    //    auctionstatus.Status = "shipped";

                                    //    ev.IsProcessed = false; //otboxevent ka status trigger ne true kia tha abh rabbiatmq ko bhejne ke baad isprocess false kia he take agli bar query me nahi aye 
                                    //    await context.SaveChangesAsync(stoppingToken);
                                    //    Console.WriteLine($"[POLLER SUCCESS] Processed and removed auction {auctionid}");

                                    //    //yeh signal (auctionevent) ko mere publisher messageBus ko bhejunga 
                                    //    await messageBus.PublishAuctionFinalized(auctionevent);
                                    //    logger.LogInformation("[POLLER] Signal sent to RabbitMQ for Auction: " + auctionid);


                                }
                                else
                                {
                                        //esa bhi hosakta he ke user auction me aya lekin usne bid kia he nahi 
                                        context.outboxEvents.Remove(ev);
                                        await context.SaveChangesAsync(stoppingToken);
                                        Console.WriteLine($"[POLLER skip] No bids found for auction {auctionid}. Event removed.");
                                }

                                    //logger.LogInformation("signal given to rabbit mq for auction " + auctionid);


                                    
                                
                                //await context.SaveChangesAsync();
                            }

                            catch (Exception ex)
                            {
                                logger.LogError($"[POLLER ERROR] Fail to process event {ev.OutboxEventsId}: {ex.Message}");

                                //logger.LogError("error in processing outbox event " + ex.Message);
                            }

                        }
                    }
                    await Task.Delay(5000, stoppingToken); //har 5sec ke baad OutboxEvents check karega kahin trigger ne  IsProcessed == true set kia he 
                }

            }
            catch(Exception ex)
            {
                Console.WriteLine("poller crash at startup beacuse: " + ex.Message);
            }
            //while (!stoppingToken.IsCancellationRequested)
            //{
            //    using (var scope = scopeFactory.CreateScope())
            //    {
            //        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            //        // 1. Detect New Signal: Jo Trigger ne insert kiya (IsProcessed = true)
            //        var pendingevent = await context.outboxEvents
            //            .AsNoTracking() //sirf data Read kar raha hai dispatch karne ke liye, toh query mein .AsNoTracking() use kia.Isse memory kam consume hoti hai aur speed barhti hai.
            //           .Where(x => x.EventType == "Auction_Closed" && x.IsProcessed == true)
            //           .ToListAsync();

            //        foreach (var ev in pendingevent)
            //        {
            //            try
            //            {
            //                var auctionid = Guid.Parse(ev.Payload);
            //                // jis user ne auction win kia use detail lenge 
            //                var winnerdetails = await (from b in context.bids
            //                                           join u in context.users
            //                                           on b.UID equals u.UID
            //                                           where (b.AuctionId == auctionid)
            //                                           orderby b.Amount descending
            //                                           select new
            //                                           {
            //                                               u.UID,
            //                                               u.Email,
            //                                               b.Amount,
            //                                           })
            //                                           .FirstOrDefaultAsync();
            //                if (winnerdetails != null)
            //                {
            //                    var auctionevent = new AuctionFinalizedEvent
            //                    {
            //                        AuctionId = auctionid,
            //                        WinnerId = winnerdetails.UID,
            //                        FinalPrice = winnerdetails.Amount,
            //                        WinnerEmail = winnerdetails.Email
            //                    };

            //                    //yeh signal (auctionevent) ko mere publisher messageBus ko bhejunga 
            //                    await messageBus.PublishAuctionFinalized(auctionevent);

            //                    var auctionstatus = await context.auctions.FindAsync(auctionid);

            //                    if (auctionstatus != null)
            //                    {
            //                        auctionstatus.EndTime = DateTime.UtcNow;
            //                        auctionstatus.Status = "shipped";
            //                        context.Update(auctionstatus);
            //                        await context.SaveChangesAsync();
            //                    }

            //                    logger.LogInformation("signal given to rabbit mq for auction " + auctionid);
            //                }
            //                await context.SaveChangesAsync();
            //            }
            //            catch (Exception ex)
            //            {
            //                logger.LogError("error in processing outbox event " + ex.Message);
            //            }

            //        }
            //    }
            //    await Task.Delay(5000, stoppingToken); //har 5sec ke baad OutboxEvents check karega kahin trigger ne  IsProcessed == true set kia he 
            //}
        }
    }
}

