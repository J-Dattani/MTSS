
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MTSS.Data;
using MTSS.Models;
using MTSS.Services;

namespace MTSS.Controllers
{
    [ApiController]
    [Route("api/resident/parcels")]
    [Authorize(Roles = "Resident")]
    public class ResidentParcelController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ParcelService _parcelService;

        public ResidentParcelController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ParcelService parcelService)
        {
            _context = context;
            _userManager = userManager;
            _parcelService = parcelService;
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

        // GET: api/resident/parcels
        [HttpGet]
        public async Task<IActionResult> GetMyParcels()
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

            try
            {
                var parcels = await _parcelService.GetResidentParcelsAsync(
                    resident.SocietyId,
                    resident.ResidentProfileId);

                return Ok(new
                {
                    success = true,
                    message = "Your parcels retrieved successfully.",
                    data = parcels
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // GET: api/resident/parcels/availability
        [HttpGet("availability")]
        public async Task<IActionResult> GetAvailability()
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

            return Ok(new
            {
                success = true,
                message = "Resident availability retrieved successfully.",
                data = new
                {
                    isHome = resident.IsHome
                }
            });
        }

        // PATCH: api/resident/parcels/availability
        [HttpPatch("availability")]
        public async Task<IActionResult> UpdateAvailability(
            [FromBody] UpdateAvailabilityRequest request)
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

            resident.IsHome = request.IsHome;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = resident.IsHome
                    ? "Your status is now Home."
                    : "Your status is now Away.",
                data = new
                {
                    isHome = resident.IsHome
                }
            });
        }

        // PATCH: api/resident/parcels/{id}/collect
        [HttpPatch("{id:int}/collect")]
        public async Task<IActionResult> ConfirmCollection(int id)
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

            try
            {
                var parcel = await _parcelService.ConfirmResidentCollectionAsync(
                    resident.SocietyId,
                    resident.ResidentProfileId,
                    id);

                return Ok(new
                {
                    success = true,
                    message = "Parcel collection confirmed successfully.",
                    data = parcel
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }

    public class UpdateAvailabilityRequest
    {
        public bool IsHome { get; set; }
    }
}
