using FluentValidation;
using NexAuction.Core.DTO.Request;

namespace NexAuction.Core.Validators
{
    public class RegisterDTOValidator : AbstractValidator<RegisterDTO>
    {
        public RegisterDTOValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Please enter a valid email address.");

            RuleFor(x => x.Passwordregister)
                .NotEmpty().WithMessage("password is required")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters long.")
                .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
                .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
                .Matches(@"[0-9]").WithMessage("Password must contain at least one number.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Name is required.")
                .MinimumLength(5).WithMessage("Name must be at least 50 characters long");
        }


    }
}
