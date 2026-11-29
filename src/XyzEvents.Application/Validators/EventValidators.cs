using FluentValidation;
using XyzEvents.Application.DTOs.Events;

namespace XyzEvents.Application.Validators;

public class CreateEventRequestValidator : AbstractValidator<CreateEventRequestDto>
{
    public CreateEventRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(4000).WithMessage("Description cannot exceed 4000 characters.");

        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("A valid event category must be specified.");

        RuleFor(x => x.LocationOrMeetingLink)
            .NotEmpty().WithMessage("Location or meeting link is required.")
            .MaximumLength(500).WithMessage("Location or meeting link cannot exceed 500 characters.");

        RuleFor(x => x.Capacity)
            .GreaterThan(0).WithMessage("Capacity must be greater than zero.");

        RuleFor(x => x.StartDateUtc)
            .NotEmpty().WithMessage("Start date is required.")
            .GreaterThan(DateTime.UtcNow.AddMinutes(-5))
            .WithMessage("Start date must be in the future.");

        RuleFor(x => x.EndDateUtc)
            .NotEmpty().WithMessage("End date is required.")
            .GreaterThan(x => x.StartDateUtc)
            .WithMessage("End date must be strictly after the start date.");
    }
}

public class UpdateEventRequestValidator : AbstractValidator<UpdateEventRequestDto>
{
    public UpdateEventRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(4000).WithMessage("Description cannot exceed 4000 characters.");

        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("A valid event category must be specified.");

        RuleFor(x => x.LocationOrMeetingLink)
            .NotEmpty().WithMessage("Location or meeting link is required.")
            .MaximumLength(500).WithMessage("Location or meeting link cannot exceed 500 characters.");

        RuleFor(x => x.Capacity)
            .GreaterThan(0).WithMessage("Capacity must be greater than zero.");

        RuleFor(x => x.EndDateUtc)
            .NotEmpty().WithMessage("End date is required.")
            .GreaterThan(x => x.StartDateUtc)
            .WithMessage("End date must be strictly after the start date.");
    }
}
