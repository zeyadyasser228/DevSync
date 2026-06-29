using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Members.Domain;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.UpdateMemberSkills;

public record UpdateMemberSkillsCommand(Guid MemberId, List<SkillInputDto> Skills) : ICommand;

public record SkillInputDto(string SkillName, int YearsOfExperience, string SkillLevel);

public class UpdateMemberSkillsCommandValidator : AbstractValidator<UpdateMemberSkillsCommand>
{
    public UpdateMemberSkillsCommandValidator()
    {
        RuleFor(x => x.MemberId).NotEmpty();
        RuleForEach(x => x.Skills).ChildRules(skill =>
        {
            skill.RuleFor(s => s.SkillName).NotEmpty().MaximumLength(100);
            skill.RuleFor(s => s.YearsOfExperience).GreaterThanOrEqualTo(0);
            skill.RuleFor(s => s.SkillLevel).NotEmpty().MaximumLength(50);
        });
    }
}

public class UpdateMemberSkillsCommandHandler : ICommandHandler<UpdateMemberSkillsCommand>
{
    private readonly MembersDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;

    public UpdateMemberSkillsCommandHandler(
        MembersDbContext dbContext,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result> Handle(
        UpdateMemberSkillsCommand request,
        CancellationToken cancellationToken)
    {
        var member = await _dbContext.Members
            .Include(m => m.Skills)
            .FirstOrDefaultAsync(m => m.Id == request.MemberId, cancellationToken);

        if (member == null)
        {
            return Result.Failure(new Error("Member.NotFound", "Member profile not found."));
        }

        var performerId = _currentUserProvider.UserId ?? Guid.Empty;

        // 1. Physically delete previous skills (bypassing soft-delete in BaseDbContext)
        _dbContext.MemberSkills.RemoveRange(member.Skills);

        // 2. Add new skills explicitly to DbSet so EF Core tracks them as Added (not Modified)
        foreach (var s in request.Skills)
        {
            var skill = MemberSkill.Create(member.Id, s.SkillName, s.YearsOfExperience, s.SkillLevel);
            _dbContext.MemberSkills.Add(skill);
        }

        var skillsSummary = string.Join(",", request.Skills.Select(s => s.SkillName));
        var log = MemberActivityLog.Create(
            member.OrganizationId,
            member.Id,
            "SkillsUpdated",
            performerId,
            $"{{\"SkillsCount\":{request.Skills.Count},\"Skills\":\"{skillsSummary}\"}}"
        );
        _dbContext.MemberActivityLogs.Add(log);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
