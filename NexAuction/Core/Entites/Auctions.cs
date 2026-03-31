using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class Auctions
    {
        [Key]
        public Guid AuctionId { get; set; }

        
        public Guid ProductId { get; set; }
        [ForeignKey("ProductId")]
        public Product Product { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Status { get; set; } // auction :active, closed, draft
        //agar closed hua to database trigger fire hoga 
        public Guid? LastEventId { get; set; } // Nullable rakhein takay migration smooth ho

    }
}
