// Front/Services/UserService.cs
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Front.Auth;
using System.Net;
using System.Collections.Generic;
using System; // <== NÉCESSAIRE pour DateTime
using System.Text.Json.Serialization; // NÉCESSAIRE
namespace Front.Services
{
    public class UserService
    {
        private readonly HttpClient http;
        private readonly AuthService auth;
        // Front/Services/UserService.cs
        private const string API_BASE_URL = "https://localhost:5264"; // ✅ Utiliser HTTPS
        public UserService(HttpClient http, AuthService auth)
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
        // Modèles
        // ============================================
        public class UserVM
        {
            public string Id { get; set; } = "";
            public string FullName { get; set; } = "";
            public string Email { get; set; } = "";
            public string? PhoneNumber { get; set; }
            public string? Photo { get; set; }
            public List<string> Roles { get; set; } = new();

            // CORRECTION CS1061: Propriété manquante/typée incorrectement
            [JsonPropertyName("registration_date")]
            public DateTime? RegistrationDate { get; set; }

            public string PhotoUrl
            {
                get
                {
                    if (string.IsNullOrEmpty(Photo))
                        return "";

                    if (Photo.StartsWith("http://") || Photo.StartsWith("https://") || Photo.StartsWith("data:"))
                        return Photo;

                    return $"{API_BASE_URL}{Photo}";
                }
            }

            public string PrimaryRole => Roles.FirstOrDefault() ?? "Participant";
        }

        public class CreateUserRequest
        {
            public string FullName { get; set; } = "";
            public string Email { get; set; } = "";
            public string Password { get; set; } = "";
            public string? PhoneNumber { get; set; }
            public string Role { get; set; } = "Participant";
            public string? Photo { get; set; }
        }

        // ============================================
        // Lecture des utilisateurs
        // ============================================
        public async Task<List<UserVM>> GetAllUsers()
        {
            await AddAuthHeader();
            using var response = await http.GetAsync("api/Account/users");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<UserVM>>() ?? new List<UserVM>();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Erreur de chargement: {response.StatusCode}. {error}");
            }
        }

        // ============================================
        // Création d'utilisateur par Admin
        // ============================================
        public async Task CreateUser(string fullName, string email, string password, string? phoneNumber, string role, string? photo = null)
        {
            await AddAuthHeader();

            var request = new CreateUserRequest
            {
                FullName = fullName,
                Email = email,
                Password = password,
                PhoneNumber = phoneNumber,
                Role = role,
                Photo = photo
            };

            using var response = await http.PostAsJsonAsync("api/Account/register-by-admin", request);

            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Accès refusé. Seul Admin peut créer des utilisateurs.");

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Erreur: {error}");
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Erreur de création: {response.StatusCode}. {error}");
            }
        }

        // ============================================
        // Mise à jour du rôle
        // ============================================
        public async Task UpdateUserRole(string userId, string newRole)
        {
            await AddAuthHeader();

            var content = new StringContent($"\"{newRole}\"", System.Text.Encoding.UTF8, "application/json");

            using var response = await http.PutAsync($"api/Account/users/{userId}/role", content);

            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Accès refusé. Seul Admin peut modifier les rôles.");

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Erreur de mise à jour: {response.StatusCode}. {error}");
            }
        }

        // ============================================
        // Suppression d'utilisateur
        // ============================================
        public async Task DeleteUser(string userId)
        {
            await AddAuthHeader();
            using var response = await http.DeleteAsync($"api/Account/users/{userId}");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Accès refusé. Seul Admin peut supprimer.");

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Erreur de suppression: {response.StatusCode}. {error}");
            }
        }
    }
}