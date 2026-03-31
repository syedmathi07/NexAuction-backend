using FluentValidation;
using NexAuction.Core.DTO.Request;

namespace NexAuction.Core.Validators
{
    public class LoginDTOValidator:AbstractValidator<LoginDTO>
    {
        public LoginDTOValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Please enter a valid email address.");
            RuleFor(x => x.Passwordlogin)
                .NotEmpty().WithMessage("password is required");
        }
    }
}
