
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MTSS.Models;
using MTSS.Services;

namespace MTSS.Controllers
{
    [ApiController]
    [Route("api/resident/amenities")]
    [Authorize(Roles = "Resident")]
    public class ResidentAmenitiesController : ControllerBase
    {
        private readonly AmenityService _amenityService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ResidentAmenitiesController(
            AmenityService amenityService,
            UserManager<ApplicationUser> userManager)
        {
            _amenityService = amenityService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetActiveAmenities()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);

                if (user == null || !user.IsActive ||
                    !user.SocietyId.HasValue)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Invalid or inactive resident account."
                    });
                }

                var data = await _amenityService
                    .GetActiveForResidentAsync(user.Id);

                return Ok(new
                {
                    success = true,
                    message = "Available amenities retrieved successfully.",
                    data
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new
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
}
