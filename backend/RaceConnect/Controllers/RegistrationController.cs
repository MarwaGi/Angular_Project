using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using metiers;
using RaceConnect.Repositories;

namespace RaceConnect.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RegistrationController : ControllerBase
    {
        private readonly IRegistrationRepository registrationRepository;
        private readonly IEventRepository eventRepository;

        public RegistrationController(
            IRegistrationRepository registrationRepository,
            IEventRepository eventRepository)
        {
            this.registrationRepository = registrationRepository;
            this.eventRepository = eventRepository;
        }

        // ============================================
        // REGISTER TO EVENT (Participant)
        // ============================================
        [Authorize(Roles = "Participant")]
        [HttpPost("event/{eventId}")]
        public async Task<IActionResult> RegisterToEvent(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            Console.WriteLine($"📝 Inscription reçue - UserId: {userId}, EventId: {eventId}");

            if (!await eventRepository.EventExists(eventId))
            {
                Console.WriteLine("❌ Event not found");
                return NotFound("Event not found");
            }

            if (await registrationRepository.IsUserRegistered(userId, eventId))
            {
                Console.WriteLine("❌ Already registered");
                return BadRequest("You are already registered for this event");
            }

            var registration = new Registration
            {
                EventId = eventId,
                UserId = userId,
                RegisteredAt = DateTime.Now,
                BibNumber = 0,
                Status = "Pending"
            };

            var created = await registrationRepository.CreateRegistration(registration);

            Console.WriteLine($"✅ Registration créée - ID: {created.Id}");

            return CreatedAtAction(
                nameof(GetRegistration),
                new { id = created.Id },
                new
                {
                    message = "Registration successful, awaiting confirmation",
                    registrationId = created.Id
                }
            );
        }

        // ============================================
        // GET REGISTRATION BY ID
        // ============================================
        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetRegistration(int id)
        {
            var registration = await registrationRepository.GetRegistrationById(id);

            if (registration == null)
                return NotFound("Registration not found");

            return Ok(new
            {
                registration.Id,
                registration.EventId,
                Event = new
                {
                    registration.Event.Title,
                    registration.Event.DateTime,
                    registration.Event.Location,
                    registration.Event.Type,
                    registration.Event.DistanceKm,
                    registration.Event.Poster
                },
                registration.BibNumber,
                registration.Status,
                registration.RegisteredAt
            });
        }

        // ============================================
        // GET MY REGISTRATIONS (Participant)
        // ============================================
        [Authorize(Roles = "Participant")]
        [HttpGet("my-registrations")]
        public async Task<IActionResult> GetMyRegistrations()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var registrations = await registrationRepository.GetRegistrationsByUserId(userId);

            var registrationsDto = registrations.Select(r => new
            {
                r.Id,
                r.EventId,
                Event = new
                {
                    r.Event.Title,
                    r.Event.DateTime,
                    r.Event.Location,
                    r.Event.Type,
                    r.Event.DistanceKm,
                    r.Event.Poster
                },
                r.BibNumber,
                r.Status,
                r.RegisteredAt,
                IsUpcoming = r.Event.DateTime > DateTime.Now
            });

            return Ok(new
            {
                totalRegistrations = registrationsDto.Count(),
                upcomingEvents = registrationsDto.Count(r => r.IsUpcoming),
                pastEvents = registrationsDto.Count(r => !r.IsUpcoming),
                registrations = registrationsDto
            });
        }

        // ============================================
        // CANCEL REGISTRATION (Participant)
        // ============================================
        [Authorize(Roles = "Participant")]
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelRegistration(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var registration = await registrationRepository.GetRegistrationById(id);

            if (registration == null)
                return NotFound("Registration not found");

            if (registration.UserId != userId)
                return Forbid("You are not authorized to cancel this registration");

            if (registration.Event.DateTime <= DateTime.Now)
                return BadRequest("Cannot cancel registration for past events");

            var result = await registrationRepository.CancelRegistration(id);

            if (result)
                return Ok(new { message = "Registration cancelled successfully" });

            return BadRequest("Error cancelling registration");
        }

        // ============================================
        // GET REGISTRATIONS FOR EVENT (Organizer)
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpGet("event/{eventId}")]
        public async Task<IActionResult> GetEventRegistrations(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Ceci est basé sur l'hypothèse que seul l'Admin est ici (Rôle Admin)
            // Si le repository a une méthode IsOrganizer, il faut la laisser.
            // if (!await eventRepository.IsOrganizer(eventId, userId))
            //     return Forbid("You are not authorized to view these registrations");

            var registrations = await registrationRepository.GetRegistrationsByEventId(eventId);

            var registrationsDto = registrations.Select(r => new
            {
                r.Id,
                r.BibNumber,
                r.Status,
                r.RegisteredAt,
                Participant = new
                {
                    r.User.Id,
                    r.User.FullName,
                    r.User.Email,
                    r.User.PhoneNumber,
                    r.User.Photo
                }
            });

            return Ok(new
            {
                eventId,
                totalRegistrations = registrationsDto.Count(),
                confirmedRegistrations = registrationsDto.Count(r => r.Status == "Confirmed"),
                cancelledRegistrations = registrationsDto.Count(r => r.Status == "Cancelled"),
                registrations = registrationsDto
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}/confirm")]
        public async Task<IActionResult> ConfirmRegistration(int id)
        {
            Console.WriteLine($"🔵 [Controller] ConfirmRegistration appelé pour ID: {id}");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            Console.WriteLine($"🔵 [Controller] UserId: {userId}");

            var registration = await registrationRepository.GetRegistrationById(id);

            if (registration == null)
            {
                Console.WriteLine($"❌ [Controller] Registration ID {id} introuvable");
                return NotFound("Registration not found");
            }

            Console.WriteLine($"🔵 [Controller] Registration trouvée, appel ConfirmRegistration...");

            try
            {
                var result = await registrationRepository.ConfirmRegistration(id);

                if (result)
                {
                    Console.WriteLine($"✅ [Controller] Confirmation réussie");
                    return Ok(new { message = "Registration confirmed successfully" });
                }

                Console.WriteLine($"❌ [Controller] Confirmation a retourné false");
                return BadRequest("Error confirming registration");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [Controller] Exception capturée:");
                Console.WriteLine($"   Type: {ex.GetType().Name}");
                Console.WriteLine($"   Message: {ex.Message}");
                Console.WriteLine($"   InnerException: {ex.InnerException?.Message}");

                return StatusCode(500, new
                {
                    message = "Internal server error",
                    error = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }
        // ============================================
        // DELETE REGISTRATION (Organizer)
        // ============================================
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRegistration(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var registration = await registrationRepository.GetRegistrationById(id);

            if (registration == null)
                return NotFound("Registration not found");

            // Note: Cette vérification dépend de l'implémentation de IsOrganizer
            // if (!await eventRepository.IsOrganizer(registration.EventId, userId))
            //     return Forbid("You are not authorized to delete this registration");

            var result = await registrationRepository.DeleteRegistration(id);

            if (result)
                return NoContent();

            return BadRequest("Error deleting registration");
        }
    }
}