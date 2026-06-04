using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using RaceConnect.Repositories;
using RaceConnect.DTO;
using metiers;

namespace RaceConnect.Controllers
{
    [ApiController]
    [Route("api/result")]
    public class ResultController : ControllerBase
    {
        private readonly IResultRepository _resultRepo;
        private readonly IRegistrationRepository _registrationRepo;

        public ResultController(IResultRepository resultRepo, IRegistrationRepository registrationRepo)
        {
            _resultRepo = resultRepo;          
            _registrationRepo = registrationRepo; 
        }

        
        [Authorize(Roles = "Admin")]
        [HttpGet("event/{eventId}/manage")]
        public async Task<IActionResult> GetManageResults(int eventId)
        {
            var registrations = await _registrationRepo.GetConfirmedRegistrationsByEventAsync(eventId);
            var results = (await _resultRepo.GetResultsByEventIdAsync(eventId)).ToList();

            var response = registrations.Select(r =>
            {
                var res = results.FirstOrDefault(x => x.UserId == r.UserId);
                return new
                {
                    r.UserId,
                    r.BibNumber,
                    FullName = r.User?.FullName ?? "Unknown",
                    FinishTime = res?.FinishTime ?? 0,  
                    Rank = res?.Rank,
                    Category = res?.Category,
                    EventTitle = r.Event?.Title ?? "Unknown Event"
                };
            });


            return Ok(response);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("event/{eventId}/save")]
        public async Task<IActionResult> SaveResults(int eventId, [FromBody] List<PublishResultDTO> results)
        {
            foreach (var dto in results)
            {
                var existing = await _resultRepo.GetResultByUserAndEventAsync(dto.UserId, eventId);

                if (existing != null)
                {
                    existing.FinishTime = dto.FinishTime;  
                    existing.Rank = dto.Rank;
                    existing.Category = dto.Category;
                    await _resultRepo.UpdateResultAsync(existing);
                }
                else
                {
                    await _resultRepo.CreateResultAsync(new Result
                    {
                        EventId = eventId,
                        UserId = dto.UserId,
                        FinishTime = dto.FinishTime, 
                        Rank = dto.Rank,
                        Category = dto.Category
                    });
                }
            }

            return Ok(new { message = "Résultats enregistrés avec succès" });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("all")]
        public async Task<IActionResult> GetAllResults()
        {
            var results = await _resultRepo.GetAllResultsAsync();
            var allRegistrations = await _registrationRepo.GetAllRegistrations();

            var response = results.Select(r =>
            {
                var registration = allRegistrations
                    .FirstOrDefault(reg => reg.UserId == r.UserId && reg.EventId == r.EventId);

                return new
                {
                    r.Id,
                    r.EventId,
                    r.UserId,
                    BibNumber = registration?.BibNumber ?? 0,
                    FullName = registration?.User.FullName ?? "Unknown",
                    FinishTime = r.FinishTime, // int
                    r.Rank,
                    r.Category,
                    EventTitle = registration?.Event?.Title ?? "Unknown Event"
                };
            });

            return Ok(response);
        }

        [Authorize(Roles = "Participant")]
        [HttpGet("me")]
        public async Task<IActionResult> MyResults()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var results = await _resultRepo.GetResultsByUserIdAsync(userId);

            var dto = results.Select(r => new
            {
                r.Rank,
                FinishTime = r.FinishTime, // int
                r.Category,
                Event = new
                {
                    r.Event.Title,
                    r.Event.DateTime,
                    r.Event.Location
                }
            });

            return Ok(dto);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateResult(int id, [FromBody] UpdateResultDTO dto)
        {
            var existing = await _resultRepo.GetResultByIdAsync(id);
            if (existing == null) return NotFound();

            if (dto.FinishTime.HasValue)
                existing.FinishTime = dto.FinishTime.Value;

            if (dto.Rank.HasValue)
                existing.Rank = dto.Rank.Value;

            if (!string.IsNullOrEmpty(dto.Category))
                existing.Category = dto.Category;

            await _resultRepo.UpdateResultAsync(existing);
            return Ok(existing);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _resultRepo.DeleteResultAsync(id);
            if (!deleted) return NotFound();
            return NoContent();
        }
    }
}
