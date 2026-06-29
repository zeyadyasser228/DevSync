using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Members.Application.GetMemberById;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.GetMyMemberProfile;

public record GetMyMemberProfileQuery : IQuery<MemberDetailsDto>;

public class GetMyMemberProfileQueryHandler : IQueryHandler<GetMyMemberProfileQuery, MemberDetailsDto>
{
    private readonly MembersDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;
    private readonly ITenantProvider _tenantProvider;
    private readonly IUserQueryService _userQueryService;

    public GetMyMemberProfileQueryHandler(
        MembersDbContext dbContext,
        ICurrentUserProvider currentUserProvider,
        ITenantProvider tenantProvider,
        IUserQueryService userQueryService)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
        _tenantProvider = tenantProvider;
        _userQueryService = userQueryService;
    }

    public async Task<Result<MemberDetailsDto>> Handle(
        GetMyMemberProfileQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        var tenantId = _tenantProvider.TenantId;

        if (userId == null || tenantId == Guid.Empty)
        {
            return Result.Failure<MemberDetailsDto>(new Error("Member.Unauthorized", "Tenant context and user authentication are required."));
        }

        var member = await _dbContext.Members
            .Where(m => m.UserId == userId && m.OrganizationId == tenantId)
            .Include(m => m.Skills)
            .FirstOrDefaultAsync(cancellationToken);

        if (member == null)
        {
            return Result.Failure<MemberDetailsDto>(new Error("Member.NotFound", "Member profile not found in active organization."));
        }

        var user = await _userQueryService.GetUserByIdAsync(userId.Value, cancellationToken);
        var fullName = user?.FullName ?? "Unknown User";
        var email = user?.Email ?? "Unknown Email";

        var dto = new MemberDetailsDto(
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

        return Result.Success(dto);
    }
}
