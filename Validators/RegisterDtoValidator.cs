// Validators/RegisterDtoValidator.cs
using System;
using System.Linq;
using DigContMngtAndSubsPtfrmApi.DTOs;
using FluentValidation;

namespace DigContMngtAndSubsPtfrmApi.Validators
{
    public class RegisterDtoValidator : AbstractValidator<RegisterDto>
    {
        // Allow only "User" and "Admin" (canonical casing).
        private static readonly string[] AllowedRoles = new[] { "User", "Admin" };

        public RegisterDtoValidator()
        {
            // Username: letters, numbers, underscore; 3–20
            RuleFor(x => x.UserName)
                .NotEmpty().WithMessage("Username is required.")
                .Matches(@"^[A-Za-z0-9_]{3,20}$")
                .WithMessage("Username must be 3–20 characters and can contain only letters, numbers, and underscore (_).");

            // Full Name: letters and spaces only; 2–100
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full Name is required.")
                .Matches(@"^[A-Za-z ]{2,100}$")
                .WithMessage("Full Name can contain only letters and spaces, and must be 2–100 characters long.");

            // Email (stricter: must include TLD)
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .MaximumLength(256).WithMessage("Email cannot exceed 256 characters.")
                .EmailAddress().WithMessage("Invalid email format.")
                .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")
                .WithMessage("Invalid email address (must include a valid domain and TLD).");

            // Strong password: at least 1 upper, 1 lower, 1 digit, 1 special; 6–100
            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .Matches(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{6,100}$")
                .WithMessage("Password must be 6–100 chars and include at least 1 uppercase, 1 lowercase, 1 number, and 1 special character.");

            // Role: case-insensitive validation; keep message in proper casing
            RuleFor(x => x.Role)
                .NotEmpty().WithMessage("Role is required.")
                .Must(r => !string.IsNullOrWhiteSpace(r) &&
                           AllowedRoles.Contains(r.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage("Role must be 'User' or 'Admin'.");

            // City: required; <=100 chars
            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required.")
                .MaximumLength(100).WithMessage("City cannot exceed 100 characters.");
        }
    }
}
