using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class Product
    {
        [Key]
        public Guid ProductId { get; set; }

        public int CategoryId { get; set; }
        [ForeignKey("CategoryId")]
        public Categories categories { get; set; }

        [Required]
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
