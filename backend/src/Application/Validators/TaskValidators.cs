using FluentValidation;
using SmartTaskManagement.Application.DTOs.Tasks;

namespace SmartTaskManagement.Application.Validators;

public class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public class UpdateTaskRequestValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public class ImproveTaskDescriptionRequestValidator : AbstractValidator<DTOs.Tasks.ImproveTaskDescriptionRequest>
{
    public ImproveTaskDescriptionRequestValidator()
    {
        RuleFor(x => x.RawDescription).NotEmpty().MaximumLength(2000);
    }
}
