using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Organizations.Infrastructure;

namespace DevSync.Modules.Organizations.Application.UpdateOrganization;

public record UpdateOrganizationCommand(Guid Id, string Name) : ICommand;

public class UpdateOrganizationCommandValidator : AbstractValidator<UpdateOrganizationCommand>
{
    public UpdateOrganizationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
    }
}

public class UpdateOrganizationCommandHandler : ICommandHandler<UpdateOrganizationCommand>
{
    private readonly OrganizationsDbContext _dbContext;

    public UpdateOrganizationCommandHandler(OrganizationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        UpdateOrganizationCommand request,
        CancellationToken cancellationToken)
    {
        var organization = await _dbContext.Organizations
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (organization == null)
        {
            return Result.Failure(new Error("Organization.NotFound", "Organization not found."));
        }

        organization.UpdateProfile(request.Name);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
