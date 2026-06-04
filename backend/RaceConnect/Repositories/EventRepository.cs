using metiers;
using Microsoft.EntityFrameworkCore;
using RaceConnect.Data;

namespace RaceConnect.Repositories
{
    public class EventRepository : IEventRepository
    {
        private readonly ApplicationDbContext context;

        public EventRepository(ApplicationDbContext context)
        {
            this.context = context;
        }

        // ============================================
        // RÉCUPÉRATION AVEC INCLUDES
        // ============================================
        public async Task<IEnumerable<Event>> GetAllEvents()
        {
            return await context.Events
                .Include(e => e.Organizer)
                .OrderByDescending(e => e.DateTime)
                .ToListAsync();
        }

        public async Task<Event?> GetEventById(int id)
        {
            return await context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<IEnumerable<Event>> GetEventsByOrganizerId(string organizerId)
        {
            return await context.Events
                .Include(e => e.Organizer)
                .Where(e => e.OrganizerId == organizerId)
                .OrderByDescending(e => e.DateTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Event>> GetUpcomingEvents()
        {
            return await context.Events
                .Include(e => e.Organizer)
                .Where(e => e.DateTime > DateTime.Now)
                .OrderBy(e => e.DateTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Event>> GetPastEvents()
        {
            return await context.Events
                .Include(e => e.Organizer)
                .Where(e => e.DateTime <= DateTime.Now)
                .OrderByDescending(e => e.DateTime)
                .ToListAsync();
        }

        // ============================================
        // CRÉATION / MODIFICATION
        // ============================================
        public async Task<Event> CreateEvent(Event eventItem)
        {
            context.Events.Add(eventItem);
            await context.SaveChangesAsync();
            return eventItem;
        }

        public async Task<bool> UpdateEvent(Event eventItem)
        {
            try
            {
                context.Events.Update(eventItem);
                await context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteEvent(int id)
        {
            var eventItem = await context.Events.FirstOrDefaultAsync(e => e.Id == id);
            if (eventItem == null) return false;

            // Supprimer les inscriptions et résultats via le context directement
            var registrations = context.Registrations.Where(r => r.EventId == id);
            var results = context.Results.Where(r => r.EventId == id);

            context.Registrations.RemoveRange(registrations);
            context.Results.RemoveRange(results);
            context.Events.Remove(eventItem);

            await context.SaveChangesAsync();
            return true;
        }

        // ============================================
        // VÉRIFICATIONS
        // ============================================
        public async Task<bool> EventExists(int id)
        {
            return await context.Events.AnyAsync(e => e.Id == id);
        }

        public async Task<bool> IsOrganizer(int eventId, string userId)
        {
            var eventItem = await context.Events.FindAsync(eventId);
            return eventItem?.OrganizerId == userId;
        }

        // ============================================
        // STATISTIQUES
        // ============================================
        public async Task<int> GetParticipantsCount(int eventId)
        {
            return await context.Registrations
                .CountAsync(r => r.EventId == eventId && r.Status == "Confirmed");
        }

        public async Task<bool> HasResults(int eventId)
        {
            return await context.Results.AnyAsync(r => r.EventId == eventId);
        }
    }
}
