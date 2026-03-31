using NexAuction.Core.DTO.Events;

namespace NexAuction.Core.Interfaces
{
    public interface IMessageBus
    {
        Task PublishAuctionFinalized(AuctionFinalizedEvent @event);
    }
}
