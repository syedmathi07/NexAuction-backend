
using Newtonsoft.Json;
using NexAuction.Core.DTO.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace NexAuction.Worker.Consumers
{
    public class AuctionEventConsumer : BackgroundService
    {// is service me exchange( se jo msg ayega woh do queues(invoice, notification) me jaega aur consumer queue se msg leke process karega 
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory() //host name of rabbit mwq instance 
            {
                HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
                //DispatchConsumersAsync = true,
            };
            using var connection = await factory.CreateConnectionAsync(); //rabbitmq broker connection open hojaega
            using var channel = await connection.CreateChannelAsync();  //communicate karenge broker instance ke sath, createmodel() bhi kar sakte 

            await channel.ExchangeDeclareAsync(exchange: "auction_events", type: ExchangeType.Fanout); //same exhange jo producer me de he 

            // Queue 1: Invoice Service
            var invoiceQueue = (await channel.QueueDeclareAsync(queue: "invoice_queue")).QueueName;
             await channel.QueueBindAsync(queue: invoiceQueue, exchange: "auction_events", routingKey:"");

            // Queue 2: Notification Service
            var notifyqueue = (await channel.QueueDeclareAsync(queue: "notification_queue")).QueueName;
            await channel.QueueBindAsync(queue: notifyqueue, exchange: "auction_events", routingKey: "");

            //consumer:
            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray(); //AuctionFinalizedEvent ka obj @event he jo producer se bheja he BasicPublishAsync method se 
                var message = Encoding.UTF8.GetString(body);
                var @event = JsonConvert.DeserializeObject<AuctionFinalizedEvent>(message);

                Console.WriteLine($"Invoice Service: Generating PDF for {@event?.WinnerEmail} Amount: {@event?.FinalPrice}");

                Console.WriteLine($"Notification Service: Sending Email to {@event?.WinnerEmail}: Congratulations");
                await Task.CompletedTask;
            };
            await channel.BasicConsumeAsync(queue: invoiceQueue, autoAck:true, consumer: consumer);
            await channel.BasicConsumeAsync(queue: notifyqueue, autoAck: true, consumer: consumer);

            while(!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000);
            } //yeh service bhi outboxpoller ke tarha chalte rahe ge q ke humne stopasync call nahi kia he 


        }

    }
}
