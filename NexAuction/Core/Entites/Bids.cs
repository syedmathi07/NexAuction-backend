using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class Bids
    {
        [Key]
        public Guid BidID { get; set; }

        public Guid AuctionId { get; set; }
        [ForeignKey("AuctionId")]
        public Auctions Auctions { get; set; }

        public Guid UID { get; set; }
        [ForeignKey("UID")]
        public Users Users { get; set; }

        public decimal Amount { get; set; }
        public DateTime Timestamp { get; set; }

        //latest bid (bidid, auctionid, userid) sare detail redis me store honge take websocket broadcast karde 

    }
}
