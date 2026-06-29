using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Members.Application.GetMemberById;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.GetMembers;

public record GetMembersQuery : IQuery<List<MemberDetailsDto>>;

public class GetMembersQueryHandler : IQueryHandler<GetMembersQuery, List<MemberDetailsDto>>
{
    private readonly MembersDbContext _dbContext;
    private readonly ITenantProvider _tenantProvider;
    private readonly IUserQueryService _userQueryService;

    public GetMembersQueryHandler(
        MembersDbContext dbContext,
        ITenantProvider tenantProvider,
        IUserQueryService userQueryService)
    {
        _dbContext = dbContext;
        _tenantProvider = tenantProvider;
        _userQueryService = userQueryService;
    }

    public async Task<Result<List<MemberDetailsDto>>> Handle(
        GetMembersQuery request,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId == Guid.Empty)
        {
            return Result.Failure<List<MemberDetailsDto>>(new Error("Member.TenantRequired", "Tenant context is required."));
        }

        var members = await _dbContext.Members
            .Where(m => m.OrganizationId == tenantId)
            .Include(m => m.Skills)
            .ToListAsync(cancellationToken);

        if (members.Count == 0)
        {
            return Result.Success(new List<MemberDetailsDto>());
        }

        var userIds = members.Select(m => m.UserId).Distinct().ToList();
        var users = await _userQueryService.GetUsersByIdsAsync(userIds, cancellationToken);
        var userMap = users.ToDictionary(u => u.Id);

        var list = members.Select(member =>
        {
            userMap.TryGetValue(member.UserId, out var user);
            var fullName = user?.FullName ?? "Unknown User";
            var email = user?.Email ?? "Unknown Email";

            return new MemberDetailsDto(
                member.Id,
                member.UserId,
                member.OrganizationId,
                fullName,
                email,
                member.JobTitle,
                member.EmployeeNumber,
                member.SeniorityLevel,
                member.EmploymentType,
                member.WorkStatus,
                member.HireDate,
                member.Bio,
                member.AvatarUrl,
                member.TimeZone,
                member.Skills.Select(s => new MemberSkillDto(s.SkillName, s.YearsOfExperience, s.SkillLevel)).ToList()
            );
        }).ToList();

        return Result.Success(list);
    }
}
