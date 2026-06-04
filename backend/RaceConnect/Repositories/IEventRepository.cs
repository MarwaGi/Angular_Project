using metiers;

namespace RaceConnect.Repositories
{
    public interface IEventRepository
    {
        // Récupération
        Task<IEnumerable<Event>> GetAllEvents();
        Task<Event?> GetEventById(int id);
        Task<IEnumerable<Event>> GetEventsByOrganizerId(string organizerId);
        Task<IEnumerable<Event>> GetUpcomingEvents();
        Task<IEnumerable<Event>> GetPastEvents();

        // Création et modification
        Task<Event> CreateEvent(Event eventItem);
        Task<bool> UpdateEvent(Event eventItem);
        Task<bool> DeleteEvent(int id);

        // Vérifications
        Task<bool> EventExists(int id);
        Task<bool> IsOrganizer(int eventId, string userId);

        // Statistiques
        Task<int> GetParticipantsCount(int eventId);
        Task<bool> HasResults(int eventId);
    }
}