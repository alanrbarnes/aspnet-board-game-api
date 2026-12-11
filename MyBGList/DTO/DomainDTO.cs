using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MyBGList.DTO
{
    public class DomainDTO : IValidatableObject
    {
        [Required]
        public int Id { get; set; }

        [RegularExpression("^[A-Za-z]+$", ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
        [Required(ErrorMessage = "Value must contain only letters (no spaces, digits, or other chars)")]
        public string? Name { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            //check Id != 3 && Name != "Wargames". If true, yield return a ValidationResult with the exercise's message.
            if(Id != 3 && Name != "Wargames")
            {
                yield return new ValidationResult("Id and/or Name values must match an allowed Domain.");
                // yield return new ValidationResult("Id and/or Name values must match an allowed Domain.", new[] { nameof(Id), nameof(Name) });
            }

        }
    }
}
