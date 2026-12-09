using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

/*
1. Inherit from ValidationAttribute.
2. Pass the default error message to base(...) in the constructor.
3. Override IsValid(object? value, ValidationContext validationContext).
4. Return ValidationResult.Success or new ValidationResult(ErrorMessageString).
*/

namespace MyBGList.Attributes
{

    public class LettersOnlyAttribute : ValidationAttribute
    {
        public bool UseRegex { get; set; } = false;
        public LettersOnlyAttribute()
          : base("Value must contain only letters (no spaces, digits, or other chars)"){ }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            /*
            */
            // 1. Cast value to string
            var strValue = value as string;

            // 2. If it's null or empty, it's invalid
            if (string.IsNullOrEmpty(strValue))
            {
                return new ValidationResult(ErrorMessageString);
            } 
            // 3. Check with regex or string manipulation
            bool isValid;
            if (UseRegex)
            {
                isValid = Regex.IsMatch(strValue, "^[A-Za-z]+$");
            }
            else
            {
                isValid = strValue.All(char.IsAsciiLetter);
            }
            // 4. Return success or an error to match
            return isValid 
              ? ValidationResult.Success
              : new ValidationResult(ErrorMessageString);
        }

    }
}