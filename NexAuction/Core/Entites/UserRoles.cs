using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexAuction.Core.Entites
{
    public class UserRoles
    {
        public Guid UID { get; set; }
        [ForeignKey("UID")]
        public Users users { get; set; }


        public Guid RId { get; set; }

        [ForeignKey("RId")]
        public Role role { get; set; }
    }
}
//protected override void OnModelCreating(ModelBuilder modelBuilder)
//{
//    // Ye line bata rahi hai ke UId aur RId mil kar Primary Key hain
//    modelBuilder.Entity<UserRoles>()
//        .HasKey(ur => new { ur.UId, ur.RId });

//    base.OnModelCreating(modelBuilder);
//}
//DBCONTEXT ME YEH CODE LIKHNA HE 