using NexAuction.Core.Entites;

namespace NexAuction.Core.Interfaces
{
    public interface ICategoryService
    {
        Task<List<Categories>> GetCategoriesAsync();
    }
}
