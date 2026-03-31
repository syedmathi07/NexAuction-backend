using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Persistence;

namespace NexAuction.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IProductService productService;
        private readonly ICategoryService categoryService;
        private readonly AppDbContext context;
        public ProductController(IProductService productService, ICategoryService categoryService, AppDbContext context)
        {
            this.productService = productService;
            this.categoryService = categoryService;
            this.context = context;
        }

        [HttpGet("categories")]
        [Authorize(Roles = "Admin,Buyer")]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await categoryService.GetCategoriesAsync();
            return Ok(categories);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Buyer")]
        public async Task<IActionResult> FilterProduct([FromQuery] string catname, [FromQuery] int pageno = 1)
        {
            int pagesize = 10;
            var result = await productService.GetFilterProductAsync(catname, pageno, pagesize);
            return Ok(result);
        }

        [HttpGet("search/{name}")]
        [Authorize(Roles = "Admin,Buyer")]
        public async Task<IActionResult> GetProductByName(string name)
        {
            var product = await productService.GetProductNameAsync(name);
            if (product == null)
            {
                return NotFound("product with name " + name + " is not found");
            }
            return Ok(product);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Buyer")]
        public async Task<IActionResult> GetProductById(Guid id)
        {
            var product = await productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound("product with name " + id + " is not found");
            }
            return Ok(product);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateProduct([FromBody] ProductDto productDto)
        {
            if (productDto == null) { return BadRequest(); }
            var createproduct = await productService.CreateProductAsync(productDto);

            return Ok("product has been created");
        }

        [HttpPut("{id}")]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] ProductDto productDto)
        {
            var update = await productService.UpdateProductAsync(id, productDto);
            if (update == null) { return NotFound(); }
            return Ok("product updated successfully" + update);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> DeleteProduct(Guid id)
        {
            var product = await productService.DeleteProductAsync(id);
            if (product == null) { return NotFound(); };
            return Ok("product deleted succesfully");
        }
    }
}
