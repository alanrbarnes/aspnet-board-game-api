using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MyBGList.DTO
{
    public class DomainDTO
    {
        [Required]
        public int Id { get; set; }

        [RegularExpression("^[A-Za-z]+$", ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
        [Required(ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
        public string? Name { get; set; }
    }
}
