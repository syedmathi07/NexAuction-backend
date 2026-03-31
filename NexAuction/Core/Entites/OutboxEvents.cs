using Microsoft.AspNetCore.Components.Web;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class OutboxEvents
    {
        [Key]
        public Guid OutboxEventsId { get; set; } //iske value auction table se LastEventId ke ayege jo hum trigger se denge 

        [Required]
        [MaxLength(255)]
        public string EventType { get; set; } //"Auction_Closed" or "Stock_Low", trigger dega

        [Column(TypeName ="text")]
        public string Payload { get; set; } //auction table ka auctionid he 

        public bool IsProcessed { get; set; } = false;  //trigger isko true karega jab auction status closed hoga, phir Background service user emailaur pdf invoice bhej dege to
         
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
