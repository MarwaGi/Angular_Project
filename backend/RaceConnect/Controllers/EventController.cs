using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using metiers;
using RaceConnect.DTO;
using RaceConnect.Repositories;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Collections.Generic;

namespace RaceConnect.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventController : ControllerBase
    {
        private readonly IEventRepository repository;
        private readonly IWebHostEnvironment env;
        private readonly string uploadPath;

        public EventController(IEventRepository repository, IWebHostEnvironment env)
        {
            this.repository = repository;
            this.env = env;

            // ✅ CORRECTION: Créer le dossier dans wwwroot/uploads
            var wwwrootPath = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            this.uploadPath = Path.Combine(wwwrootPath, "uploads");

            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }
        }

        // ============================================
        // GET ALL EVENTS
        // ============================================
        [HttpGet]
        public async Task<IActionResult> GetEvents()
        {
            var events = await repository.GetAllEvents();
            var eventsDto = new List<object>();

            foreach (var e in events)
            {
                var participantsCount = await repository.GetParticipantsCount(e.Id);
                var hasResults = await repository.HasResults(e.Id);

                eventsDto.Add(new
                {
                    e.Id,
                    e.Title,
                    e.Description,
                    e.Type,
                    e.DateTime,
                    e.Location,
                    e.DistanceKm,
                    e.Poster,
                    Organizer = e.Organizer == null ? null : new
                    {
                        e.Organizer.Id,
                        e.Organizer.FullName,
                        e.Organizer.Photo
                    },
                    ParticipantsCount = participantsCount,
                    HasResults = hasResults,
                    IsRegistrationOpen = e.DateTime > DateTime.Now
                });
            }

            return Ok(eventsDto);
        }

        // ============================================
        // GET EVENT BY ID
        // ============================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEvent(int id)
        {
            var eventItem = await repository.GetEventById(id);
            if (eventItem == null)
                return NotFound("Event not found");

            var participantsCount = await repository.GetParticipantsCount(id);
            var hasResults = await repository.HasResults(id);

            var eventDto = new
            {
                eventItem.Id,
                eventItem.Title,
                eventItem.Description,
                eventItem.Type,
                eventItem.DateTime,
                eventItem.Location,
                eventItem.DistanceKm,
                eventItem.Poster,
                Organizer = eventItem.Organizer == null ? null : new
                {
                    eventItem.Organizer.Id,
                    eventItem.Organizer.FullName,
                    eventItem.Organizer.Email,
                    eventItem.Organizer.PhoneNumber,
                    eventItem.Organizer.Photo
                },
                ParticipantsCount = participantsCount,
                HasResults = hasResults,
                IsRegistrationOpen = eventItem.DateTime > DateTime.Now
            };

            return Ok(eventDto);
        }

        // ============================================
        // CREATE EVENT
        // ============================================
        [Authorize(Roles = "Admin,Organizer")]
        [HttpPost]
        public async Task<IActionResult> CreateEvent([FromForm] CreateEventDTO eventDTO, IFormFile? PosterFile)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // Vérifie doublon titre
                var events = await repository.GetAllEvents();
                if (events.Any(e => e.Title.Equals(eventDTO.Title, StringComparison.OrdinalIgnoreCase)))
                    return BadRequest("An event with this title already exists");

                string? posterPath = null;

                if (PosterFile != null)
                {
                    // Validation du fichier
                    if (PosterFile.Length > 5 * 1024 * 1024) // 5MB max
                        return BadRequest("File size must not exceed 5MB");

                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(PosterFile.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                        return BadRequest("Invalid file type. Only JPG, PNG, and GIF are allowed");

                    // Générer un nom de fichier unique
                    var fileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadPath, fileName);

                    // Sauvegarder le fichier
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await PosterFile.CopyToAsync(stream);
                    }

                    // ✅ Retourner le chemin relatif pour l'URL
                    posterPath = $"/uploads/{fileName}";
                }

                var newEvent = new Event
                {
                    Title = eventDTO.Title,
                    Description = eventDTO.Description,
                    Type = eventDTO.Type,
                    DateTime = eventDTO.DateTime,
                    Location = eventDTO.Location,
                    DistanceKm = eventDTO.DistanceKm,
                    OrganizerId = userId,
                    Poster = posterPath
                };

                var createdEvent = await repository.CreateEvent(newEvent);

                return CreatedAtAction(
                    nameof(GetEvent),
                    new { id = createdEvent.Id },
                    new
                    {
                        message = "Event created successfully",
                        eventId = createdEvent.Id,
                        posterUrl = posterPath
                    });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating event: {ex.Message}");
            }
        }

        // ============================================
        // UPDATE EVENT
        // ============================================
        [Authorize(Roles = "Admin,Organizer")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEvent(int id, [FromForm] UpdateEventDTO eventDTO, IFormFile? PosterFile)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var isAdmin = User.IsInRole("Admin");

                if (!await repository.EventExists(id))
                    return NotFound("Event not found");

                if (!isAdmin && !await repository.IsOrganizer(id, userId))
                    return Forbid("You are not authorized to update this event");

                var eventItem = await repository.GetEventById(id);

                // Mise à jour des propriétés
                if (!string.IsNullOrEmpty(eventDTO.Title))
                    eventItem.Title = eventDTO.Title;

                if (!string.IsNullOrEmpty(eventDTO.Description))
                    eventItem.Description = eventDTO.Description;

                if (!string.IsNullOrEmpty(eventDTO.Type))
                    eventItem.Type = eventDTO.Type;

                if (eventDTO.DateTime.HasValue)
                    eventItem.DateTime = eventDTO.DateTime.Value;

                if (!string.IsNullOrEmpty(eventDTO.Location))
                    eventItem.Location = eventDTO.Location;

                if (eventDTO.DistanceKm.HasValue)
                    eventItem.DistanceKm = eventDTO.DistanceKm.Value;

                // Upload nouvelle image si fournie
                if (PosterFile != null)
                {
                    // Supprimer l'ancienne image si elle existe
                    if (!string.IsNullOrEmpty(eventItem.Poster))
                    {
                        var oldFileName = Path.GetFileName(eventItem.Poster);
                        var oldFilePath = Path.Combine(uploadPath, oldFileName);
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    // Validation
                    if (PosterFile.Length > 5 * 1024 * 1024)
                        return BadRequest("File size must not exceed 5MB");

                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(PosterFile.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                        return BadRequest("Invalid file type");

                    // Sauvegarder nouvelle image
                    var fileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await PosterFile.CopyToAsync(stream);
                    }

                    eventItem.Poster = $"/uploads/{fileName}";
                }

                var result = await repository.UpdateEvent(eventItem);

                return result ? Ok(new { message = "Event updated successfully" }) : BadRequest("Error updating event");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error updating event: {ex.Message}");
            }
        }

        // ============================================
        // DELETE EVENT
        // ============================================
        [Authorize(Roles = "Admin,Organizer")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var isAdmin = User.IsInRole("Admin");

                if (!await repository.EventExists(id))
                    return NotFound("Event not found");

                if (!isAdmin && !await repository.IsOrganizer(id, userId))
                    return Forbid("You are not authorized to delete this event");

                // Récupérer l'événement pour supprimer son image
                var eventItem = await repository.GetEventById(id);

                // Supprimer l'image si elle existe
                if (!string.IsNullOrEmpty(eventItem.Poster))
                {
                    var fileName = Path.GetFileName(eventItem.Poster);
                    var filePath = Path.Combine(uploadPath, fileName);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                var result = await repository.DeleteEvent(id);

                return result ? NoContent() : BadRequest("Error deleting event");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error deleting event: {ex.Message}");
            }
        }

        // ============================================
        // GET UPCOMING EVENTS
        // ============================================
        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcomingEvents()
        {
            var events = await repository.GetUpcomingEvents();

            var eventsDto = events.Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.Type,
                e.DateTime,
                e.Location,
                e.DistanceKm,
                e.Poster,
                OrganizerName = e.Organizer?.FullName,
                ParticipantsCount = repository.GetParticipantsCount(e.Id).Result
            });

            return Ok(eventsDto);
        }

        // ============================================
        // GET PAST EVENTS
        // ============================================
        [HttpGet("past")]
        public async Task<IActionResult> GetPastEvents()
        {
            var events = await repository.GetPastEvents();

            var eventsDto = events.Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.Type,
                e.DateTime,
                e.Location,
                e.DistanceKm,
                e.Poster,
                OrganizerName = e.Organizer?.FullName,
                ParticipantsCount = repository.GetParticipantsCount(e.Id).Result,
                HasResults = repository.HasResults(e.Id).Result
            });

            return Ok(eventsDto);
        }

        // ============================================
        // GET MY EVENTS (for Organizer)
        // ============================================
        [Authorize(Roles = "Admin,Organizer")]
        [HttpGet("my-events")]
        public async Task<IActionResult> GetMyEvents()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var myEvents = await repository.GetEventsByOrganizerId(userId);

            var eventsDto = myEvents.Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.Type,
                e.DateTime,
                e.Location,
                e.DistanceKm,
                e.Poster,
                ParticipantsCount = repository.GetParticipantsCount(e.Id).Result,
                HasResults = repository.HasResults(e.Id).Result,
                IsUpcoming = e.DateTime > DateTime.Now
            });

            return Ok(new
            {
                totalEvents = eventsDto.Count(),
                upcomingEvents = eventsDto.Count(e => e.IsUpcoming),
                pastEvents = eventsDto.Count(e => !e.IsUpcoming),
                events = eventsDto
            });
        }
    }
}