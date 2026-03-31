using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Persistence;

namespace NexAuction.Infrastructure.Services
{
    public class CategoryService :ICategoryService
    {
        private readonly AppDbContext context;
        private readonly IMemoryCache memoryCache;
        private const string CategoryCacheKey = "CategoriesList";

        public CategoryService(AppDbContext context, IMemoryCache memoryCache)
        {
            this.context = context;
            this.memoryCache = memoryCache;
        }
        public async Task<List<Categories>> GetCategoriesAsync()
        {
            if (!memoryCache.TryGetValue(CategoryCacheKey, out List<Categories> categories)) //check karega categories cache me exist karege yah nahi
            {
                categories = await context.categories.ToListAsync(); //CategoryCacheKey is key pe in mempeycachhe nahi he to db se lage key ko value dega 

                var cacheoption = new MemoryCacheEntryOptions()
                    .SetSlidingExpiration(TimeSpan.FromHours(24));

                memoryCache.Set(CategoryCacheKey, categories, cacheoption);
            }
            return categories!;
        }

    }
}
