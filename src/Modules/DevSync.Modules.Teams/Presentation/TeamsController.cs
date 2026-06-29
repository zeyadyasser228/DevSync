using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DevSync.Modules.Teams.Application.CreateTeam;
using DevSync.Modules.Teams.Application.UpdateTeam;
using DevSync.Modules.Teams.Application.DeleteTeam;
using DevSync.Modules.Teams.Application.AssignTeamLead;
using DevSync.Modules.Teams.Application.AddTeamMember;
using DevSync.Modules.Teams.Application.RemoveTeamMember;
using DevSync.Modules.Teams.Application.GetTeams;
using DevSync.Modules.Teams.Application.GetTeamDetails;
using DevSync.Modules.Teams.Application.GetTeamMembers;

namespace DevSync.Modules.Teams.Presentation;

[ApiController]
[Route("api/v1/teams")]
public class TeamsController : ControllerBase
{
    private readonly ISender _sender;

    public TeamsController(ISender sender)
    {
        _sender = sender;
    }

    [Authorize(Policy = "Team.Create")]
    [HttpPost]
    public async Task<IActionResult> CreateTeam(
        [FromBody] CreateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CreateTeamCommand(request.Name, request.Description, request.TeamCode), cancellationToken);
        return result.IsSuccess ? CreatedAtAction(nameof(GetTeamById), new { id = result.Value }, result.Value) : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.View")]
    [HttpGet]
    public async Task<IActionResult> GetTeams(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTeamsQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.View")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTeamById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTeamDetailsQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.Update")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateTeam(
        Guid id,
        [FromBody] UpdateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdateTeamCommand(id, request.Name, request.Description, request.TeamCode), cancellationToken);
        return result.IsSuccess ? NoContent() : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.Delete")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTeam(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteTeamCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.View")]
    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> GetTeamMembers(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTeamMembersQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.ManageMembers")]
    [HttpPost("{id:guid}/members")]
    public async Task<IActionResult> AddTeamMember(
        Guid id,
        [FromBody] AddTeamMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new AddTeamMemberCommand(id, request.MemberId), cancellationToken);
        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.ManageMembers")]
    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveTeamMember(
        Guid id,
        Guid memberId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new RemoveTeamMemberCommand(id, memberId), cancellationToken);
        return result.IsSuccess ? NoContent() : BadRequest(result.Error);
    }

    [Authorize(Policy = "Team.AssignLead")]
    [HttpPatch("{id:guid}/lead")]
    public async Task<IActionResult> AssignTeamLead(
        Guid id,
        [FromBody] AssignTeamLeadRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new AssignTeamLeadCommand(id, request.MemberId), cancellationToken);
        return result.IsSuccess ? NoContent() : BadRequest(result.Error);
    }
}

public record CreateTeamRequest(string Name, string? Description, string? TeamCode);
public record UpdateTeamRequest(string Name, string? Description, string? TeamCode);
public record AddTeamMemberRequest(Guid MemberId);
public record AssignTeamLeadRequest(Guid? MemberId);
