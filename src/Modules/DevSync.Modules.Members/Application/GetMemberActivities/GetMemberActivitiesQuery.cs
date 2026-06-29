using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.GetMemberActivities;

public record GetMemberActivitiesQuery(Guid MemberId) : IQuery<List<MemberActivityDto>>;

public record MemberActivityDto(
    Guid Id,
    Guid MemberId,
    string ActivityType,
    Guid PerformedBy,
    DateTime OccurredAt,
    string? Metadata);

public class GetMemberActivitiesQueryHandler : IQueryHandler<GetMemberActivitiesQuery, List<MemberActivityDto>>
{
    private readonly MembersDbContext _dbContext;

    public GetMemberActivitiesQueryHandler(MembersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<MemberActivityDto>>> Handle(
        GetMemberActivitiesQuery request,
        CancellationToken cancellationToken)
    {
        var logs = await _dbContext.MemberActivityLogs
            .Where(l => l.MemberId == request.MemberId)
            .OrderByDescending(l => l.OccurredAt)
            .Select(l => new MemberActivityDto(l.Id, l.MemberId, l.ActivityType, l.PerformedBy, l.OccurredAt, l.Metadata))
            .ToListAsync(cancellationToken);

        return Result.Success(logs);
    }
}
