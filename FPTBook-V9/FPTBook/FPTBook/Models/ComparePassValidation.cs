using System;
using System.ComponentModel.DataAnnotations;

namespace FPTBook.Models
{
    // Áp dụng ở cấp class của model ChangePass
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class ComparePassValidation : ValidationAttribute
    {
        public ComparePassValidation()
            : base("Confirm password must match the new password.") { }

        // Dùng overload có ValidationContext để gắn lỗi vào đúng thuộc tính
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            // Nếu không phải model ChangePass thì bỏ qua
            if (value is not ChangePass pass)
            {
                return ValidationResult.Success;
            }

            // Null-safe
            var newPass = pass.NewPass ?? string.Empty;
            var confirm = pass.ConfirmNewPass ?? string.Empty;

            if (!string.Equals(newPass, confirm, StringComparison.Ordinal))
            {
                // Trả về lỗi gắn với ConfirmNewPass để hiện ngay dưới ô này
                return new ValidationResult(
                    ErrorMessage ?? "Confirm password must match the new password.",
                    new[] { nameof(ChangePass.ConfirmNewPass) }
                );
            }

            return ValidationResult.Success;
        }
    }
}
