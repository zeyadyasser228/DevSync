using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Members.Domain.Enums;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.GetMemberById;

public record GetMemberByIdQuery(Guid MemberId) : IQuery<MemberDetailsDto>;

public record MemberDetailsDto(
    Guid Id,
    Guid UserId,
    Guid OrganizationId,
    string FullName,
    string Email,
    string JobTitle,
    string? EmployeeNumber,
    SeniorityLevel SeniorityLevel,
    EmploymentType EmploymentType,
    WorkStatus WorkStatus,
    DateTime? HireDate,
    string? Bio,
    string? AvatarUrl,
    string TimeZone,
    List<MemberSkillDto> Skills);

public record MemberSkillDto(string SkillName, int YearsOfExperience, string SkillLevel);

public class GetMemberByIdQueryHandler : IQueryHandler<GetMemberByIdQuery, MemberDetailsDto>
{
    private readonly MembersDbContext _dbContext;
    private readonly IUserQueryService _userQueryService;

    public GetMemberByIdQueryHandler(
        MembersDbContext dbContext,
        IUserQueryService userQueryService)
    {
        _dbContext = dbContext;
        _userQueryService = userQueryService;
    }

    public async Task<Result<MemberDetailsDto>> Handle(
        GetMemberByIdQuery request,
        CancellationToken cancellationToken)
    {
        var member = await _dbContext.Members
            .Include(m => m.Skills)
            .FirstOrDefaultAsync(m => m.Id == request.MemberId, cancellationToken);

        if (member == null)
        {
            return Result.Failure<MemberDetailsDto>(new Error("Member.NotFound", "Member not found."));
        }

        var user = await _userQueryService.GetUserByIdAsync(member.UserId, cancellationToken);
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
