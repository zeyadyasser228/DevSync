using FluentValidation;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;

namespace DevSync.Modules.Organizations.Application.RemoveMember;

public record RemoveMemberCommand(Guid OrganizationId, Guid MemberId) : ICommand;

public class RemoveMemberCommandValidator : AbstractValidator<RemoveMemberCommand>
{
    public RemoveMemberCommandValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.MemberId).NotEmpty();
    }
}

public class RemoveMemberCommandHandler : ICommandHandler<RemoveMemberCommand>
{
    private readonly IMembershipQueryService _membershipQueryService;

    public RemoveMemberCommandHandler(IMembershipQueryService membershipQueryService)
    {
        _membershipQueryService = membershipQueryService;
    }

    public async Task<Result> Handle(
        RemoveMemberCommand request,
        CancellationToken cancellationToken)
    {
        var isMember = await _membershipQueryService.IsMemberAsync(request.MemberId, request.OrganizationId, cancellationToken);
        if (!isMember)
        {
            return Result.Failure(new Error("Member.NotFound", "The user is not a member of this organization."));
        }

        await _membershipQueryService.RemoveMemberAsync(request.MemberId, request.OrganizationId, cancellationToken);
        return Result.Success();
    }
}
