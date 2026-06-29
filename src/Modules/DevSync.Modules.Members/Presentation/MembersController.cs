using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DevSync.Modules.Members.Application.GetMemberById;
using DevSync.Modules.Members.Application.GetMembers;
using DevSync.Modules.Members.Application.GetMyMemberProfile;
using DevSync.Modules.Members.Application.UpdateMemberProfile;
using DevSync.Modules.Members.Application.UpdateMemberStatus;
using DevSync.Modules.Members.Application.UpdateMemberSkills;
using DevSync.Modules.Members.Application.GetMemberActivities;
using DevSync.Modules.Members.Domain.Enums;

namespace DevSync.Modules.Members.Presentation;

[ApiController]
[Route("api/v1/members")]
public class MembersController : ControllerBase
{
    private readonly ISender _sender;

    public MembersController(ISender sender)
    {
        _sender = sender;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetMembers(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetMembersQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetMyMemberProfileQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Member.View")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetMemberByIdQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Member.Update")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProfile(
        Guid id,
        [FromBody] UpdateMemberProfileCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.MemberId)
        {
            return BadRequest("Member ID mismatch.");
        }
        var result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Member.Manage")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] WorkStatus status,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdateMemberStatusCommand(id, status), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Member.Update")]
    [HttpPatch("{id:guid}/skills")]
    public async Task<IActionResult> UpdateSkills(
        Guid id,
        [FromBody] List<SkillInputDto> skills,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdateMemberSkillsCommand(id, skills), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Error);
    }

    [Authorize]
    [Authorize(Policy = "Member.Activity.View")]
    [HttpGet("{id:guid}/activities")]
    public async Task<IActionResult> GetActivities(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetMemberActivitiesQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}
