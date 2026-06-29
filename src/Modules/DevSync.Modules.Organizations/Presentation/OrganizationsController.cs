using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DevSync.Modules.Organizations.Application.CreateOrganization;
using DevSync.Modules.Organizations.Application.UpdateOrganization;
using DevSync.Modules.Organizations.Application.GetOrganizations;
using DevSync.Modules.Organizations.Application.GetOrganizationMembers;
using DevSync.Modules.Organizations.Application.InviteMember;
using DevSync.Modules.Organizations.Application.AcceptInvite;
using DevSync.Modules.Organizations.Application.RemoveMember;

namespace DevSync.Modules.Organizations.Presentation;

[ApiController]
[Route("api/v1/organizations")]
public class OrganizationsController : ControllerBase
{
    private readonly ISender _sender;

    public OrganizationsController(ISender sender)
    {
        _sender = sender;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrganizationCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess ? CreatedAtAction(nameof(Create), new { id = result.Value }, result.Value) : BadRequest(result.Error);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetUserOrganizations(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetOrganizationsQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    // Dynamic Permission Policy Authorization check using the dynamic provider
    [Authorize]
    [Authorize(Policy = "Organization.Manage")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] string name,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdateOrganizationCommand(id, name), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Member.Invite")]
    [HttpPost("{id:guid}/invites")]
    public async Task<IActionResult> InviteMember(
        Guid id, // Scoped Organization (header Tenant resolution handles it too)
        [FromBody] InviteMemberCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess ? Ok(new { token = result.Value }) : BadRequest(result.Error);
    }

    [Authorize]
    [HttpPost("invites/{token}/accept")]
    public async Task<IActionResult> AcceptInvite(
        string token,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new AcceptInviteCommand(token), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Error);
    }

    [Authorize]
    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> GetMembers(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetOrganizationMembersQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Organization.Manage")]
    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(
        Guid id,
        Guid memberId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new RemoveMemberCommand(id, memberId), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Error);
    }
}
