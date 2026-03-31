using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class Orders
    {
        [Key]
        public Guid OrderID { get; set; }

        public Guid AuctionId { get; set; }
        [ForeignKey("AuctionId")]
        public Auctions auctions { get; set; }


        public Guid UID { get; set; }
        [ForeignKey("UID")]
        public Users users { get; set; }


        public decimal TotalAmount { get; set; }
        public string Status { get; set; } //pending payment, paid , shipped

    }
}
