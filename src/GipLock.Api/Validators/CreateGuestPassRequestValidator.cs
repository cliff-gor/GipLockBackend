using FluentValidation;
using GipLock.Application.DTOs;

namespace GipLock.Api.Validators;

public class CreateGuestPassRequestValidator : AbstractValidator<CreateGuestPassRequest>
{
    public CreateGuestPassRequestValidator()
    {
        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("Device ID is required");

        RuleFor(x => x.ValidFrom)
            .NotEmpty().WithMessage("Valid from date is required")
            .LessThan(x => x.ValidTo).WithMessage("Valid from must be before valid to");

        RuleFor(x => x.ValidTo)
            .NotEmpty().WithMessage("Valid to date is required")
            .GreaterThan(DateTime.UtcNow).WithMessage("Valid to must be in the future");
    }
}
