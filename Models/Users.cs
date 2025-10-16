using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    public class Users
    {
        [Key]
        public int idUser { get; set; }
        public string email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string password { get; set; }
        [NotMapped]
        public string confirmPassword { get; set; }

        public string FullName()
        {
            return this.FirstName + " " + this.LastName;
        }


    }
}
