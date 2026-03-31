namespace NexAuction.Core.DTO.Events
{
    public class AuctionFinalizedEvent
    {
        public Guid AuctionId {  get; set; } 
        public Guid WinnerId {  get; set; } //jis user ne auction jeeta he uske user id
        public decimal FinalPrice { get; set; } // kis price me jeeta he 
        public string WinnerEmail {  get; set; } //jis user ne auction jeeta he uske user ke email 

    }
}
