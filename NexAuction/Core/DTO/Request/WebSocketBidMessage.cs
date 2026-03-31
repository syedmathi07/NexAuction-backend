namespace NexAuction.Core.DTO.Request
{
    public class WebSocketBidMessage
    { //WebSocketBidMessage me woh data hoga jo user bid ke time dega 
        public string Action { get; set; } //PLACE_BID
        public decimal Amount { get; set; }
        public Guid Productid { get; set; }

    }
}
