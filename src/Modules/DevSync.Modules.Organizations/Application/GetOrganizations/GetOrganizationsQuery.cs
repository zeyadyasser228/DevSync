using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Organizations.Infrastructure;

namespace DevSync.Modules.Organizations.Application.GetOrganizations;

public record GetOrganizationsQuery : IQuery<List<OrganizationDto>>;

public record OrganizationDto(Guid Id, string Name, string SubscriptionStatus);

public class GetOrganizationsQueryHandler : IQueryHandler<GetOrganizationsQuery, List<OrganizationDto>>
{
    private readonly OrganizationsDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;
    private readonly IMembershipQueryService _membershipQueryService;

    public GetOrganizationsQueryHandler(
        OrganizationsDbContext dbContext,
        ICurrentUserProvider currentUserProvider,
        IMembershipQueryService membershipQueryService)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
        _membershipQueryService = membershipQueryService;
    }

    public async Task<Result<List<OrganizationDto>>> Handle(
        GetOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        if (userId == null)
        {
            return Result.Failure<List<OrganizationDto>>(new Error("Organization.Unauthorized", "User is not authenticated."));
        }

        var orgIds = await _membershipQueryService.GetOrganizationIdsForUserAsync(userId.Value, cancellationToken);

        var orgs = await _dbContext.Organizations
            .Where(o => orgIds.Contains(o.Id))
            .Select(o => new OrganizationDto(o.Id, o.Name, o.SubscriptionStatus))
            .ToListAsync(cancellationToken);

        return Result.Success(orgs);
    }
}
