using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace NexAuction.Core.Entites
{
    //[Index(IsUnique = true)]  ese unique define karte hen 
    [Index(nameof(Email),IsUnique =true)]
    public class Users
    {
        [Key]
        public Guid UID { get; set; }

        [Required] //email not null hoge 
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public string FullName { get; set; }
        public string Provider { get; set; } // locally login hua he yah google (OAuth)
        public string? ExternalId { get; set; }  //agar google se login hua to hoge warna null he rahege 
        public DateTime CreatedAt { get; set; }

    }
}
