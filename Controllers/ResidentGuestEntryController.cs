
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MTSS.Data;
using MTSS.DTOs.GuestEntry;
using MTSS.Models;

namespace MTSS.Controllers
{
    [ApiController]
    [Route("api/resident/guest-entries")]
    [Authorize(Roles = "Resident")]
    public class ResidentGuestEntryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ResidentGuestEntryController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<ResidentProfile?> GetCurrentResidentAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || !user.IsActive)
                return null;

            return await _context.ResidentProfiles
                .FirstOrDefaultAsync(r =>
                    r.ApplicationUserId == user.Id &&
                    r.IsActive);
        }

        // GET: api/resident/guest-entries
        // Retrieves all guest entries belonging to the logged-in Resident.
        [HttpGet]
        public async Task<IActionResult> GetMyGuestEntries()
        {
            var resident = await GetCurrentResidentAsync();

            if (resident == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "No active resident profile is linked to this account."
                });
            }

            var guestEntries = await _context.GuestEntryRequests
                .Where(g =>
                    g.ResidentProfileId == resident.ResidentProfileId &&
                    g.SocietyId == resident.SocietyId)
                .OrderByDescending(g => g.CreatedAt)
                .Select(g => new
                {
                    guestEntryRequestId = g.GuestEntryRequestId,
                    societyId = g.SocietyId,
                    flatId = g.FlatId,
                    residentProfileId = g.ResidentProfileId,
                    guestName = g.GuestName,
                    guestPhone = g.GuestPhone,
                    purpose = g.Purpose,
                    status = g.Status,
                    createdAt = g.CreatedAt,
                    residentRespondedAt = g.ResidentRespondedAt,
                    allowedEntryAt = g.AllowedEntryAt
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                message = "Guest entries retrieved successfully.",
                data = guestEntries
            });
        }

        // PATCH: api/resident/guest-entries/{id}/status
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(
            int id,
            [FromBody] UpdateGuestEntryStatusRequest request)
        {
            var resident = await GetCurrentResidentAsync();

            if (resident == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "No active resident profile is linked to this account."
                });
            }

            if (request.Status != "Approved" &&
                request.Status != "Rejected")
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Status must be Approved or Rejected."
                });
            }

            var guestRequest = await _context.GuestEntryRequests
                .FirstOrDefaultAsync(g =>
                    g.GuestEntryRequestId == id &&
                    g.ResidentProfileId == resident.ResidentProfileId &&
                    g.SocietyId == resident.SocietyId);

            if (guestRequest == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Guest entry request not found for this resident."
                });
            }

            if (guestRequest.Status != "Pending")
            {
                return Conflict(new
                {
                    success = false,
                    message = "Only pending guest entry requests can be approved or rejected."
                });
            }

            var now = DateTime.UtcNow;

            guestRequest.Status = request.Status;
            guestRequest.ResidentRespondedAt = now;
            guestRequest.AllowedEntryAt =
                request.Status == "Approved" ? now : null;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = $"Guest entry request {request.Status.ToLowerInvariant()} successfully.",
                data = new
                {
                    guestEntryRequestId = guestRequest.GuestEntryRequestId,
                    residentProfileId = guestRequest.ResidentProfileId,
                    status = guestRequest.Status,
                    residentRespondedAt = guestRequest.ResidentRespondedAt,
                    allowedEntryAt = guestRequest.AllowedEntryAt
                }
            });
        }
    }
}
