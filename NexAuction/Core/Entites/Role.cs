using System.ComponentModel.DataAnnotations;

namespace NexAuction.Core.Entites
{
    public class Role
    {
        [Key]
        public Guid RId { get; set; }
        public string Name { get; set; } //yeh admin yah buyer
    }
}
