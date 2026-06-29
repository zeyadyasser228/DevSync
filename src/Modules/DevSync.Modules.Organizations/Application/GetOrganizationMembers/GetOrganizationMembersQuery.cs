using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;

namespace DevSync.Modules.Organizations.Application.GetOrganizationMembers;

public record GetOrganizationMembersQuery(Guid OrganizationId) : IQuery<List<UserDto>>;

public class GetOrganizationMembersQueryHandler : IQueryHandler<GetOrganizationMembersQuery, List<UserDto>>
{
    private readonly IMembershipQueryService _membershipQueryService;
    private readonly IUserQueryService _userQueryService;

    public GetOrganizationMembersQueryHandler(
        IMembershipQueryService membershipQueryService,
        IUserQueryService userQueryService)
    {
        _membershipQueryService = membershipQueryService;
        _userQueryService = userQueryService;
    }

    public async Task<Result<List<UserDto>>> Handle(
        GetOrganizationMembersQuery request,
        CancellationToken cancellationToken)
    {
        var userIds = await _membershipQueryService.GetUserIdsForOrganizationAsync(request.OrganizationId, cancellationToken);

        if (userIds.Count == 0)
        {
            return Result.Success(new List<UserDto>());
        }

        var users = await _userQueryService.GetUsersByIdsAsync(userIds, cancellationToken);
        return Result.Success(users);
    }
}
