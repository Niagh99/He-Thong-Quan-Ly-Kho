using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class Employee
    {
        [Key]
        public int EmployeeID { get; set; }
        
        [Required(ErrorMessage = "Name is required")]
        [MaxLength(100)]
        [Display(Name = "Employee Name")]
        public string Name { get; set; } = string.Empty;
        
        [ForeignKey("User")]
        public int UserID { get; set; }
        
        // Navigation property
        public User? User { get; set; }
    }
} 