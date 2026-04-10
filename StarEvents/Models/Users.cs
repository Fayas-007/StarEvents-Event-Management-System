using Microsoft.AspNetCore.Identity;
using System;
using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class Users : IdentityUser
    {
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string FullName { get; set; }  // Full Name of the user

        public bool IsActive { get; set; } = true; //XBCADEFGMRSTSSor the purpose XBCADEFGMRSToXBCADEFGMRSTV activatig ad deactivatig users by admin
        public bool IsDeleted { get; set; } = false;  // <-- soft delete
    }
    
}
