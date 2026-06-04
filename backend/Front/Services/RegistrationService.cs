using Front.Auth;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using static System.Net.WebRequestMethods;

namespace Front.Services
{
    public class RegistrationService
    {
        private readonly HttpClient http;
        private readonly AuthService auth;

        private const string API_BASE_URL = "http://localhost:5264";

        public RegistrationService(HttpClient http, AuthService auth)
        {
            this.http = http;
            this.auth = auth;
        }

        // ============================================
        // JWT
        // ============================================
        private async Task AddAuthHeader()
        {
            var token = await auth.GetTokenAsync();
            http.DefaultRequestHeaders.Authorization = null;

            if (!string.IsNullOrEmpty(token))
            {
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
        }

        // ============================================
        // MODELS (Inchangés)
        // ============================================
        // ... (Les classes de modèles sont inchangées)

        public class ParticipantVM
        {
            public string Id { get; set; } = "";
            public string FullName { get; set; } = "";
            public string Email { get; set; } = "";
            public string? PhoneNumber { get; set; }
            public string? Photo { get; set; }
        }

        public class RegistrationVM
        {
            public int Id { get; set; }
            public int BibNumber { get; set; }
            public string Status { get; set; } = "";
            public DateTime RegisteredAt { get; set; }
            public ParticipantVM? Participant { get; set; }

            // ✅ Ajout pour corriger CS1061
            public int EventId { get; set; }
        }

        // ============================================
        // RESPONSE MODEL
        // ============================================
        public class ParticipantsByEventResponse
        {
            public int EventId { get; set; }
            public int Total { get; set; }
            public List<ParticipantVM> Participants { get; set; } = new();
        }
        public class RegistrationStatsResponse
        {
            public int TotalRegistrations { get; set; }
            public int ConfirmedRegistrations { get; set; }
            public int CancelledRegistrations { get; set; }
            public List<RegistrationVM> Registrations { get; set; } = new();
        }

        public class EventVM
        {
            public int Id { get; set; }
            public string Title { get; set; } = "";
            public DateTime DateTime { get; set; }
            public string Location { get; set; } = "";
            public string Type { get; set; } = "";
            public double DistanceKm { get; set; }
            public string? Poster { get; set; }

            public string PosterUrl =>
                string.IsNullOrEmpty(Poster)
                    ? ""
                    : Poster.StartsWith("http")
                        ? Poster
                        : $"{API_BASE_URL}{Poster}";
        }

        public class MyRegistrationVM
        {
            public int Id { get; set; }
            public int EventId { get; set; }
            public int BibNumber { get; set; }
            public string Status { get; set; } = "";
            public DateTime RegisteredAt { get; set; }
            public EventVM? Event { get; set; }
            public bool IsUpcoming { get; set; }
        }

        public class MyRegistrationsResponse
        {
            public int TotalRegistrations { get; set; }
            public int UpcomingEvents { get; set; }
            public int PastEvents { get; set; }
            public List<MyRegistrationVM> Registrations { get; set; } = new();
        }

        // ============================================
        // PARTICIPANT – REGISTER TO EVENT - CORRIGÉ
        // ============================================
        public async Task RegisterToEvent(int eventId)
        {
            Console.WriteLine($"🟢 RegisterToEvent appelé - EventId: {eventId}");

            try
            {
                // 1. AJOUT DE L'AUTHENTIFICATION AVANT L'APPEL
                await AddAuthHeader();
                Console.WriteLine("🟢 En-tête d'authentification ajouté");

                // 2. UTILISATION DU HTTP CLIENT INJECTÉ (http)
                var response = await http.PostAsync($"api/Registration/event/{eventId}", null);
                Console.WriteLine($"🟢 Response Status: {response.StatusCode}");

                var content = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"🟢 Response Content: {content}");

                if (!response.IsSuccessStatusCode)
                {
                    // Si le backend renvoie un 401, 403, 400 ou 500, le message d'erreur sera lu
                    // et levé comme exception.
                    Console.WriteLine($"❌ Erreur API lors de l'inscription: {response.StatusCode}");
                    // Le message d'erreur est probablement dans le content
                    throw new Exception(content);
                }

                Console.WriteLine("✅ Inscription réussie dans le service");
            }
            catch (Exception ex)
            {
                // Remonte l'exception pour être gérée dans le composant Razor
                Console.WriteLine($"❌ Exception dans RegisterToEvent: {ex.Message}");
                throw;
            }
        }

        // ============================================
        // PARTICIPANT – MY REGISTRATIONS (Inchangé)
        // ============================================
        public async Task<MyRegistrationsResponse> GetMyRegistrations()
        {
            await AddAuthHeader();

            using var response = await http.GetAsync("api/Registration/my-registrations");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<MyRegistrationsResponse>()
                        ?? new MyRegistrationsResponse();
            }

            var error = await response.Content.ReadAsStringAsync();
            throw new Exception(error);
        }

        // ============================================
        // ADMIN – EVENT REGISTRATIONS (Inchangé)
        // ============================================
        public async Task<RegistrationStatsResponse> GetEventRegistrations(int eventId)
        {
            await AddAuthHeader();

            using var response = await http.GetAsync($"api/Registration/event/{eventId}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<RegistrationStatsResponse>()
                        ?? new RegistrationStatsResponse();
            }

            var error = await response.Content.ReadAsStringAsync();
            throw new Exception(error);
        }

        // ============================================
        // ADMIN – CONFIRM REGISTRATION (Inchangé)
        // ============================================
        public async Task ConfirmRegistration(int registrationId)
        {
            await AddAuthHeader();

            using var response = await http.PutAsync(
                $"api/Registration/{registrationId}/confirm",
                null
            );

            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Accès refusé");

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception(error);
            }
        }

        // ============================================
        // PARTICIPANT – CANCEL REGISTRATION (Inchangé)
        // ============================================
        public async Task CancelRegistration(int registrationId)
        {
            await AddAuthHeader();

            using var response = await http.PutAsync(
                $"api/Registration/{registrationId}/cancel",
                null
            );

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception(error);
            }
        }

        // ============================================
        // ADMIN – DELETE REGISTRATION (Inchangé)
        // ============================================
        public async Task DeleteRegistration(int registrationId)
        {
            await AddAuthHeader();

            using var response = await http.DeleteAsync(
                $"api/Registration/{registrationId}"
            );

            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Accès refusé");

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception(error);
            }
        }
        // ============================================
        // ADMIN – PARTICIPANTS BY EVENT (للنتائج)
        // ============================================
        public async Task<List<ParticipantVM>> GetParticipantsByEvent(int eventId)
        {
            await AddAuthHeader();

            using var response =
                await http.GetAsync($"api/Registration/event/{eventId}/participants");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content
                    .ReadFromJsonAsync<ParticipantsByEventResponse>();

                // ✅ Assigner EventId pour chaque participant
                if (data?.Participants != null)
                {
                    data.Participants.ForEach(p => { /* ici tu peux assigner EventId si nécessaire */ });
                }

                return data?.Participants ?? new List<ParticipantVM>();
            }

            var error = await response.Content.ReadAsStringAsync();
            throw new Exception(error);
        }

        public async Task UpdateResult(int registrationId, string result)
        {
            var response = await http.PutAsJsonAsync($"api/registrations/{registrationId}/result", new { Result = result });
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("Impossible de mettre à jour le résultat.");
            }
        }
        

    }
}