using Microsoft.EntityFrameworkCore;
using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;
using NexAuction.Infrastructure.Persistence;

namespace NexAuction.API.GraphQL
{
    public class Query
    {
        //[UseDbContext(typeof(AppDbContext))]
        [UseFiltering]
        [UseSorting]
        public IQueryable<Product> GetProductDetails([Service] AppDbContext context)
        {
            return context.products;
        }

        public async Task<HighestBidInfo?> GetHighBidder(Guid auctionId, [Service] AppDbContext context)
        {
            // Manual Join: Bids aur Users table ko UID par join kiya
            var query = from b in context.bids
                        join u in context.users on b.UID equals u.UID
                        where b.AuctionId == auctionId
                        orderby b.Amount  descending
                        select new HighestBidInfo
                        {
                            Amount = b.Amount,
                            BidderName = u.FullName
                        };

            var result = await query.FirstOrDefaultAsync();

            return result;
        }
    }
}
//query {
//  highestbiddetails(auctionid: "c186971a-6d5e-4b9e-9d8c-7f6b5a4d3c2b") //auction id user dega  {
//    amount
//    biddername //agar user ko bidder name nahi chahye to sirf amount likhega 
//  }
//}
//query {
//  highBidder(auctionId: "737f3725-d763-41e7-976d-8b99df60ac87") {
//    amount
//    bidderName
//  }
//}
//ye url dena he https://localhost:7239/graphql