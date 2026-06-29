using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Members.Domain;
using DevSync.Modules.Members.Domain.Enums;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.UpdateMemberStatus;

public record UpdateMemberStatusCommand(Guid MemberId, WorkStatus Status) : ICommand;

public class UpdateMemberStatusCommandValidator : AbstractValidator<UpdateMemberStatusCommand>
{
    public UpdateMemberStatusCommandValidator()
    {
        RuleFor(x => x.MemberId).NotEmpty();
    }
}

public class UpdateMemberStatusCommandHandler : ICommandHandler<UpdateMemberStatusCommand>
{
    private readonly MembersDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;

    public UpdateMemberStatusCommandHandler(
        MembersDbContext dbContext,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result> Handle(
        UpdateMemberStatusCommand request,
        CancellationToken cancellationToken)
    {
        var member = await _dbContext.Members
            .FirstOrDefaultAsync(m => m.Id == request.MemberId, cancellationToken);

        if (member == null)
        {
            return Result.Failure(new Error("Member.NotFound", "Member profile not found."));
        }

        var oldStatus = member.WorkStatus;
        member.UpdateStatus(request.Status);

        var performerId = _currentUserProvider.UserId ?? Guid.Empty;

        var log = MemberActivityLog.Create(
            member.OrganizationId,
            member.Id,
            "StatusChanged",
            performerId,
            $"{{\"OldStatus\":\"{oldStatus}\",\"NewStatus\":\"{request.Status}\"}}"
        );
        _dbContext.MemberActivityLogs.Add(log);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
