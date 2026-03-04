using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UsersService.Application.Interfaces;
using UsersService.Application.Models.Requests;

namespace UsersService.Api.Controllers
{
    /// <summary>
    /// Управление учебными группами.
    /// </summary>
    [ApiController]
    [Route("api/groups")]
    [Authorize]
    public class GroupsController : ControllerBase
    {
        private readonly IGroupService _groupService;

        public GroupsController(IGroupService groupService) => _groupService = groupService;

        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Нет ID в токене");

        // ── LIST ─────────────────────────────────────────────────────────────

        /// <summary>[Admin, Moderator] — все группы.</summary>
        [HttpGet]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> GetAll(CancellationToken ct)
            => Ok(await _groupService.GetAllGroupsAsync(ct));

        /// <summary>[Admin, Moderator] — детали группы с участниками.</summary>
        [HttpGet("{groupId:guid}")]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> GetById(Guid groupId, CancellationToken ct)
            => Ok(await _groupService.GetGroupAsync(groupId, ct));

        /// <summary>
        /// [Teacher] — получить участников своей группы.
        /// Teacher видит только группы, в которых состоит.
        /// </summary>
        [HttpGet("{groupId:guid}/members")]
        [Authorize(Policy = "TeacherOrAbove")]
        public async Task<IActionResult> GetMembers(Guid groupId, CancellationToken ct)
            => Ok(await _groupService.GetGroupUsersAsync(groupId, CurrentUserId, ct));

        // ── CREATE / DELETE ──────────────────────────────────────────────────

        /// <summary>[Admin] — создать группу.</summary>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create(
            [FromBody] CreateGroupRequest request, CancellationToken ct)
        {
            var group = await _groupService.CreateGroupAsync(CurrentUserId, request, ct);
            return CreatedAtAction(nameof(GetById), new { groupId = group.Id }, group);
        }

        /// <summary>[Admin] — удалить группу.</summary>
        [HttpDelete("{groupId:guid}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(Guid groupId, CancellationToken ct)
        {
            await _groupService.DeleteGroupAsync(CurrentUserId, groupId, ct);
            return NoContent();
        }

        // ── MEMBERS ──────────────────────────────────────────────────────────

        /// <summary>[Admin, Moderator] — добавить участника (Teacher или User).</summary>
        [HttpPost("{groupId:guid}/members")]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> AddMember(
            Guid groupId, [FromBody] AddGroupMemberRequest request, CancellationToken ct)
        {
            await _groupService.AddMemberAsync(CurrentUserId, groupId, request, ct);
            return NoContent();
        }

        /// <summary>[Admin, Moderator] — удалить участника из группы.</summary>
        [HttpDelete("{groupId:guid}/members/{memberId}")]
        [Authorize(Policy = "ModeratorOrAbove")]
        public async Task<IActionResult> RemoveMember(
            Guid groupId, string memberId, CancellationToken ct)
        {
            await _groupService.RemoveMemberAsync(CurrentUserId, groupId, memberId, ct);
            return NoContent();
        }
    }
}
