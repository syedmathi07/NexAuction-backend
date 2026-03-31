using System.ComponentModel.DataAnnotations;

namespace NexAuction.Core.Entites
{
    public class Categories
    {//categories ka data in memory cache me store karenge 
        [Key]
        public int CategoryId { get; set; }

        public string Name { get; set; }
    }
}
