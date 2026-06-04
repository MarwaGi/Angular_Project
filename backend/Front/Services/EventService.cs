using System.Net.Http.Headers;
using System.Net.Http.Json;
using Front.Auth;
using System.Net;

namespace Front.Services
{
    public class EventService
    {
        private readonly HttpClient http;
        private readonly AuthService auth;
        private const string API_BASE_URL = "http://localhost:5264"; // ✅ URL de votre API

        public EventService(HttpClient http, AuthService auth)
        {
            this.http = http;
            this.auth = auth;
        }

        private async Task AddAuthHeader()
        {
            var token = await auth.GetTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
        }

        // ============================================
        // Modèles Front-end
        // ============================================
        public class EventVM
        {
            public int Id { get; set; }
            public string Title { get; set; } = "";
            public string Description { get; set; } = "";
            public string Type { get; set; } = "";
            public string Location { get; set; } = "";
            public DateTime DateTime { get; set; }
            public decimal DistanceKm { get; set; }
            public string Poster { get; set; } = "";
            public string OrganizerName { get; set; } = "";
            public bool IsRegistrationOpen { get; set; }

            // ✅ Propriété calculée pour obtenir l'URL complète de l'image
            public string PosterUrl
            {
                get
                {
                    if (string.IsNullOrEmpty(Poster))
                        return "";

                    // Si l'URL est déjà complète, la retourner telle quelle
                    if (Poster.StartsWith("http://") || Poster.StartsWith("https://"))
                        return Poster;

                    // Sinon, construire l'URL complète
                    return $"{API_BASE_URL}{Poster}";
                }
            }
        }

        public class EventCreationVM
        {
            public string Title { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string? Type { get; set; }
            public DateTime DateTime { get; set; }
            public string? Location { get; set; }
            public decimal DistanceKm { get; set; }
            public string? Poster { get; set; }
        }

        // ============================================
        // Lecture
        // ============================================
        public async Task<List<EventVM>> GetEvents()
        {
            await AddAuthHeader();
            using var response = await http.GetAsync("api/Event");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<EventVM>>() ?? new List<EventVM>();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Échec du chargement des événements: {response.StatusCode}. {error}");
            }
        }
        public async Task<EventVM> GetEventById(int eventId)
        {
            await AddAuthHeader();

            var response = await http.GetAsync($"api/Event/{eventId}");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<EventVM>()
                       ?? new EventVM();
            }

            var error = await response.Content.ReadAsStringAsync();
            throw new Exception(error);
        }


        // ============================================
        // CRUD JSON
        // ============================================
        public async Task CreateEvent(EventCreationVM eventData)
        {
            await AddAuthHeader();
            using var response = await http.PostAsJsonAsync("api/Event", eventData);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Échec création: {response.StatusCode}. {error}");
            }
        }

        public async Task UpdateEvent(int id, EventCreationVM eventData)
        {
            await AddAuthHeader();
            using var response = await http.PutAsJsonAsync($"api/Event/{id}", eventData);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Échec mise à jour: {response.StatusCode}. {error}");
            }
        }

        public async Task DeleteEvent(int id)
        {
            await AddAuthHeader();
            using var response = await http.DeleteAsync($"api/Event/{id}");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Accès refusé. Seul Admin ou organisateur peut supprimer.");
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Échec suppression: {response.StatusCode}. {error}");
            }
        }

        // ============================================
        // CREATE / UPDATE avec Multipart (upload image)
        // ============================================
        public async Task CreateEventMultipart(MultipartFormDataContent content)
        {
            await AddAuthHeader();
            using var response = await http.PostAsync("api/Event", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Échec création: {response.StatusCode}. {error}");
            }
        }

        public async Task UpdateEventMultipart(int id, MultipartFormDataContent content)
        {
            await AddAuthHeader();
            using var response = await http.PutAsync($"api/Event/{id}", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Échec mise à jour: {response.StatusCode}. {error}");
            }
        }
    }
}