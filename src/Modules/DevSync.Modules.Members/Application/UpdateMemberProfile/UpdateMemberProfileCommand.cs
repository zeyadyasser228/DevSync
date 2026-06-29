using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Members.Domain;
using DevSync.Modules.Members.Domain.Enums;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.UpdateMemberProfile;

public record UpdateMemberProfileCommand(
    Guid MemberId,
    string JobTitle,
    SeniorityLevel SeniorityLevel,
    EmploymentType EmploymentType,
    string? EmployeeNumber,
    string? Bio,
    string? AvatarUrl,
    string TimeZone) : ICommand;

public class UpdateMemberProfileCommandValidator : AbstractValidator<UpdateMemberProfileCommand>
{
    public UpdateMemberProfileCommandValidator()
    {
        RuleFor(x => x.MemberId).NotEmpty();
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TimeZone).NotEmpty().MaximumLength(100);
    }
}

public class UpdateMemberProfileCommandHandler : ICommandHandler<UpdateMemberProfileCommand>
{
    private readonly MembersDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;

    public UpdateMemberProfileCommandHandler(
        MembersDbContext dbContext,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result> Handle(
        UpdateMemberProfileCommand request,
        CancellationToken cancellationToken)
    {
        var member = await _dbContext.Members
            .FirstOrDefaultAsync(m => m.Id == request.MemberId, cancellationToken);

        if (member == null)
        {
            return Result.Failure(new Error("Member.NotFound", "Member profile not found."));
        }

        member.UpdateProfile(
            request.JobTitle,
            request.SeniorityLevel,
            request.EmploymentType,
            request.EmployeeNumber,
            request.Bio,
            request.AvatarUrl,
            request.TimeZone
        );

        var performerId = _currentUserProvider.UserId ?? Guid.Empty;

        var log = MemberActivityLog.Create(
            member.OrganizationId,
            member.Id,
            "ProfileUpdated",
            performerId,
            $"{{\"JobTitle\":\"{request.JobTitle}\",\"SeniorityLevel\":\"{request.SeniorityLevel}\",\"EmploymentType\":\"{request.EmploymentType}\"}}"
        );
        _dbContext.MemberActivityLogs.Add(log);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
