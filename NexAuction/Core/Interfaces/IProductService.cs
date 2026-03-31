using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;

namespace NexAuction.Core.Interfaces
{ //product crud, pagination and filter ke method honge, inke implementation ProductService me hoge, use controller me karenge 
    public interface IProductService
    {
        // Buyer/Public Methods (Filtering & Pagination)
        Task<PagedResponse<Product>> GetFilterProductAsync(string? categoryname, int PageNumber, int PageSize);
        Task<Product?> GetProductByIdAsync(Guid id);
        Task<Product?> GetProductNameAsync(string name);

        // Admin Only Methods (CRUD)
        Task<Product> CreateProductAsync(ProductDto productDto);
        Task<Product?> UpdateProductAsync(Guid id, ProductDto productDto);
        Task<Product?> DeleteProductAsync(Guid id);

    }
}
