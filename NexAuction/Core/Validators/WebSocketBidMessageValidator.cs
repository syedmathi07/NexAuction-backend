using FluentValidation;
using NexAuction.Core.DTO.Request;

namespace NexAuction.Core.Validators
{
    public class WebSocketBidMessageValidator :AbstractValidator<WebSocketBidMessage>
    {
        public WebSocketBidMessageValidator()
        {
            RuleFor(x => x.Productid).NotEmpty();
            RuleFor(x => x.Amount)
                .NotEmpty().GreaterThan(0).WithMessage("bid amount must be greater than zero");
        }

    }
}
