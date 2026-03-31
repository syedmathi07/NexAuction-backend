using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class RefreshToken
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public string Token { get; set; }

        public Guid UID { get; set; }
        [ForeignKey("UID")]
        public Users users { get; set; }

        public DateTime Expirydate { get; set; }
        public bool IsRevokes {  get; set; }
    }
}
