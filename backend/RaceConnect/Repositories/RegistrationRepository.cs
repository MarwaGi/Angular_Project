using metiers;
using Microsoft.EntityFrameworkCore;
using RaceConnect.Data;

namespace RaceConnect.Repositories
{
    public class RegistrationRepository : IRegistrationRepository
    {
        private readonly ApplicationDbContext context;

        public RegistrationRepository(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<IEnumerable<Registration>> GetAllRegistrations()
        {
            return await context.Registrations
                .Include(r => r.User)
                .Include(r => r.Event)
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();
        }

        public async Task<Registration?> GetRegistrationById(int id)
        {
            return await context.Registrations
                .Include(r => r.User)
                .Include(r => r.Event)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<IEnumerable<Registration>> GetRegistrationsByUserId(string userId)
        {
            return await context.Registrations
                .Include(r => r.Event)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Registration>> GetRegistrationsByEventId(int eventId)
        {
            return await context.Registrations
                .Include(r => r.User)
                .Where(r => r.EventId == eventId)
                .OrderBy(r => r.BibNumber)
                .ToListAsync();
        }

        public async Task<Registration?> GetRegistrationByUserAndEvent(string userId, int eventId)
        {
            return await context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.UserId == userId && r.EventId == eventId);
        }

        public async Task<Registration> CreateRegistration(Registration registration)
        {
            context.Registrations.Add(registration);
            await context.SaveChangesAsync();
            return registration;
        }

        public async Task<bool> UpdateRegistration(Registration registration)
        {
            try
            {
                context.Registrations.Update(registration);
                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ UpdateRegistration Error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteRegistration(int id)
        {
            try
            {
                var registration = await context.Registrations.FindAsync(id);
                if (registration == null) return false;

                context.Registrations.Remove(registration);
                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ DeleteRegistration Error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> CancelRegistration(int id)
        {
            try
            {
                var registration = await context.Registrations.FindAsync(id);
                if (registration == null) return false;

                registration.Status = "Cancelled";
                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ CancelRegistration Error: {ex.Message}");
                return false;
            }
        }

        // ============================================
        // ⭐ VERSION CORRIGÉE AVEC LOGS DÉTAILLÉS
        // ============================================
        public async Task<bool> ConfirmRegistration(int id)
        {
            try
            {
                Console.WriteLine($"🔵 [ConfirmRegistration] Début pour ID: {id}");

                // 1. RÉCUPÉRATION AVEC INCLUDE
                var registration = await context.Registrations
                    .Include(r => r.Event)
                    .Include(r => r.User)
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (registration == null)
                {
                    Console.WriteLine($"❌ [ConfirmRegistration] Registration ID {id} introuvable");
                    return false;
                }

                Console.WriteLine($"🔵 [ConfirmRegistration] Registration trouvée:");
                Console.WriteLine($"   - ID: {registration.Id}");
                Console.WriteLine($"   - EventId: {registration.EventId}");
                Console.WriteLine($"   - UserId: {registration.UserId}");
                Console.WriteLine($"   - Status actuel: {registration.Status}");
                Console.WriteLine($"   - BibNumber actuel: {registration.BibNumber}");

                // 2. ATTRIBUTION DU DOSSARD SI NÉCESSAIRE
                if (registration.BibNumber == 0)
                {
                    Console.WriteLine($"🔵 [ConfirmRegistration] BibNumber = 0, attribution en cours...");

                    try
                    {
                        var nextBib = await GetNextBibNumber(registration.EventId);
                        registration.BibNumber = nextBib;
                        Console.WriteLine($"✅ [ConfirmRegistration] BibNumber attribué: {nextBib}");
                    }
                    catch (Exception bibEx)
                    {
                        Console.WriteLine($"❌ [ConfirmRegistration] Erreur GetNextBibNumber: {bibEx.Message}");
                        throw;
                    }
                }
                else
                {
                    Console.WriteLine($"🔵 [ConfirmRegistration] BibNumber déjà attribué: {registration.BibNumber}");
                }

                // 3. MISE À JOUR DU STATUT
                Console.WriteLine($"🔵 [ConfirmRegistration] Changement de statut: {registration.Status} -> Confirmed");
                registration.Status = "Confirmed";

                // 4. SAUVEGARDE
                Console.WriteLine($"🔵 [ConfirmRegistration] Sauvegarde en cours...");
                await context.SaveChangesAsync();

                Console.WriteLine($"✅ [ConfirmRegistration] Succès! ID: {id}, BibNumber: {registration.BibNumber}, Status: {registration.Status}");
                return true;
            }
            catch (DbUpdateException dbEx)
            {
                Console.WriteLine($"❌ [ConfirmRegistration] DbUpdateException:");
                Console.WriteLine($"   Message: {dbEx.Message}");
                Console.WriteLine($"   InnerException: {dbEx.InnerException?.Message}");
                Console.WriteLine($"   StackTrace: {dbEx.StackTrace}");
                throw; // ⚠️ IMPORTANT: Rethrow pour que le controller renvoie 500
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [ConfirmRegistration] Exception générale:");
                Console.WriteLine($"   Type: {ex.GetType().Name}");
                Console.WriteLine($"   Message: {ex.Message}");
                Console.WriteLine($"   InnerException: {ex.InnerException?.Message}");
                Console.WriteLine($"   StackTrace: {ex.StackTrace}");
                throw; // ⚠️ IMPORTANT: Rethrow pour que le controller renvoie 500
            }
        }

        public async Task<bool> RegistrationExists(int id)
        {
            return await context.Registrations.AnyAsync(r => r.Id == id);
        }

        public async Task<bool> IsUserRegistered(string userId, int eventId)
        {
            return await context.Registrations
                .AnyAsync(r => r.UserId == userId && r.EventId == eventId);
        }

        // ============================================
        // ⭐ VERSION CORRIGÉE: GetNextBibNumber
        // ============================================
        public async Task<int> GetNextBibNumber(int eventId)
        {
            try
            {
                Console.WriteLine($"🔵 [GetNextBibNumber] Début pour EventId: {eventId}");

                // ✅ SOLUTION: Utiliser MaxAsync avec int? au lieu de DefaultIfEmpty
                var maxBib = await context.Registrations
                    .Where(r => r.EventId == eventId && r.BibNumber > 0)
                    .MaxAsync(r => (int?)r.BibNumber);

                // Si maxBib est null (aucune inscription), retourner 1, sinon maxBib + 1
                var nextBib = (maxBib ?? 0) + 1;

                Console.WriteLine($"✅ [GetNextBibNumber] Max actuel: {maxBib?.ToString() ?? "null"}, Prochain: {nextBib}");

                return nextBib;
            }
            catch (InvalidOperationException)
            {
                // Cas où aucune inscription n'existe pour cet événement
                Console.WriteLine($"✅ [GetNextBibNumber] Aucune inscription existante, retour de 1");
                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [GetNextBibNumber] Exception:");
                Console.WriteLine($"   Message: {ex.Message}");
                Console.WriteLine($"   StackTrace: {ex.StackTrace}");
                throw;
            }
        }
        public async Task<List<Registration>> GetConfirmedRegistrationsByEventAsync(int eventId)
        {
            return await context.Registrations
                .AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.EventId == eventId && r.Status == "Confirmed")
                .ToListAsync();
        }

        public async Task<bool> IsUserRegisteredAsync(string userId, int eventId)
        {
            return await context.Registrations
                .AnyAsync(r => r.EventId == eventId && r.UserId == userId);
        }
        public async Task<List<Registration>> GetAllRegistrationsAsync()
        {
            return await context.Registrations
                .Include(r => r.User)
                .Include(r => r.Event)
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();
        }


    }
}