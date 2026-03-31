using Newtonsoft.Json;
using NexAuction.Core.DTO.Events;
using NexAuction.Core.Interfaces;
using RabbitMQ.Client;
using System.Text;
using System.Threading.Tasks;

namespace NexAuction.Infrastructure.Messaging
{// yeh class producer he: jab bhi trigger me closed hoga to msg is class ko milega,   OutboxPollerWorker (Background Service) msg dege 
    //is class me publisher aur exchange honge 
    public class RabbitMQProducer :IMessageBus
    {
        private readonly IConfiguration config;
        public RabbitMQProducer(IConfiguration config)
        {
            this.config = config;
        }
        public async Task PublishAuctionFinalized(AuctionFinalizedEvent @event)
        {
            var factory = new ConnectionFactory() //host name of rabbit mwq instance 
            {
                HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost"
            };
            using var connection =await  factory.CreateConnectionAsync(); //rabbitmq broker connection open hojaega
            using var channel = await connection.CreateChannelAsync();  //communicate karenge broker instance ke sath, createmodel() bhi kar sakte 

            // Fanout Exchange: Takay Invoice aur Notification dono ko message milay, exchange decide karta he msg ke received karke konse queues ko bhejna he on specific rule 
            //fanout msg ko broadcast karta he every queue me 
            await channel.ExchangeDeclareAsync(exchange: "auction_events", type: ExchangeType.Fanout);

            var message = JsonConvert.SerializeObject(@event);
            var body = Encoding.UTF8.GetBytes(message);

            await channel.BasicPublishAsync(exchange: "auction_events", routingKey: "",body: body);
        }
    }
}
