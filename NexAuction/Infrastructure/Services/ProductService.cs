using Microsoft.EntityFrameworkCore;
using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Persistence;
using System.Diagnostics.Metrics;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NexAuction.Infrastructure.Services
{
    public class ProductService :IProductService
    {
        /* 
         Pagination & Filtering: agar buyer ke particular category ka product mang raha he to api only
        returns only 10 products per page and filters by example "Category: Electronics." 
        pagination ke lie pffset use karo

        isme hum product crud, filter and pagination apply karenge 
         */
        private readonly AppDbContext context;
        public ProductService(AppDbContext context)
        {
            this.context = context;
        }
        // 1. BUYER: Filtering & Pagination Logic
        public async Task<PagedResponse<Product>> GetFilterProductAsync(string? categoryname, int PageNumber, int PageSize)
        {
            var query = from p in context.products
                    join c in context.categories on p.CategoryId equals c.CategoryId
                    select new { p, c };
            //me manual join use kar raha hun to tbahi var query = context.products.AsQueryable(); use nahi kia 
            if (!string.IsNullOrEmpty(categoryname))
            {
                query = query.Where(x =>x.c.Name.ToLower() == categoryname.ToLower());

            }
            int totalrecord = await query.CountAsync();//total record count karega meta data ke lie 
            //metadata: yeh additional info(TotalCount,PageSize,CurrentPage) etc hote he take frontend ko pta chal sake ke kitan data ayega costomer ke list ke ssath

            // Pagination aur Data fetching
            var data = await query
                       .OrderByDescending(x => x.p.CreatedAt)
                       .Skip((PageNumber -1) * PageSize) // Offset: Kitne records chorne hain, previous record ko by pass karega  
                       .Take(PageSize) // take current page ko lege ayega, // Limit: Kitne records uthane hain
                       .Select(x=>x.p)
                       .ToListAsync();

            return new PagedResponse<Product>
            {
                Data = data,
                PageNumber = PageNumber,
                PageSize = PageSize,
                TotalRecords = totalrecord
            };
        }
        public async Task<Product?> GetProductByIdAsync(Guid id)
        {
            return await context.products.FindAsync(id);
        }
        public async Task<Product?> GetProductNameAsync(string name)
        {
            //return  await context.products.FirstOrDefaultAsync(x => x.Name == name);
            //yeh use nahi karunga q ke user ko "Rolex Watch" dhoondne ke liye pura naam exact likhna parega, warna result nahi milega.

            return await context.products
                .Include(p => p.categories)
                .FirstOrDefaultAsync(p => p.Name.ToLower().Contains(name.ToLower()));
            //Agar user "Watch" likhega, toh use "Rolex Watch" aur "Apple Watch" dono mil
            //jayenge(Better for E - commerce).
        }

        public async Task<Product> CreateProductAsync(ProductDto productDto)
        {
            var product = new Product
            {
                ProductId = Guid.NewGuid(),
                CategoryId = productDto.PdtoCategoryid,
                Name = productDto.NamePdto,
                Description = productDto.DescriptionPdto,
                Price = productDto.PricePdto,
                CreatedAt = DateTime.UtcNow,
            };
            await context.products .AddAsync(product);
            await context.SaveChangesAsync();
            return product;
        }
        public async Task<Product?> UpdateProductAsync(Guid id, ProductDto productDto)
        {
            var existingproduct = await context.products.FindAsync(id);
            if (existingproduct == null)
            {
                return null;
            }
            existingproduct.CategoryId= productDto.PdtoCategoryid;
            existingproduct.Name = productDto.NamePdto;
            existingproduct.Description = productDto.DescriptionPdto;
            existingproduct.Price = productDto.PricePdto;

            context.products.Update(existingproduct);
            await context.SaveChangesAsync(); //kaam sirf SaveChangesAsync bhi hosakta tha mene jan buj ke context.products.Update(existingproduct);
            return existingproduct;
        }
        public async Task<Product?> DeleteProductAsync(Guid id)
        {
            var delete= await context.products.FindAsync(id);
            if(delete == null)
            {
                return null;
            }
             context.products.Remove(delete);
            await context.SaveChangesAsync();
            return delete;
        }

    }
}
