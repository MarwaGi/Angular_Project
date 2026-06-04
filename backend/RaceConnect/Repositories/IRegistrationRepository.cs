using metiers;

namespace RaceConnect.Repositories
{
    public interface IRegistrationRepository
    {
        // Récupération
        Task<IEnumerable<Registration>> GetAllRegistrations();
        Task<Registration?> GetRegistrationById(int id);
        Task<IEnumerable<Registration>> GetRegistrationsByUserId(string userId);
        Task<IEnumerable<Registration>> GetRegistrationsByEventId(int eventId);
        Task<Registration?> GetRegistrationByUserAndEvent(string userId, int eventId);
        Task<List<Registration>> GetConfirmedRegistrationsByEventAsync(int eventId);
        Task<bool> IsUserRegisteredAsync(string userId, int eventId);
        // Création et modification
        Task<Registration> CreateRegistration(Registration registration);
        Task<List<Registration>> GetAllRegistrationsAsync();

        Task<bool> UpdateRegistration(Registration registration);
        Task<bool> DeleteRegistration(int id);
        Task<bool> CancelRegistration(int id);
        Task<bool> ConfirmRegistration(int id);

        // Vérifications
        Task<bool> RegistrationExists(int id);
        Task<bool> IsUserRegistered(string userId, int eventId);
        Task<int> GetNextBibNumber(int eventId);
    }
}