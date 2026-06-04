// Front/Services/ProfileService.cs
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.ComponentModel.DataAnnotations;
using Microsoft.JSInterop;

namespace Front.Services
{
    // DTO pour la mise à jour du profil
    public class UpdateProfileDTO
    {
        [Required(ErrorMessage = "Le nom complet est requis.")]
        [StringLength(150, ErrorMessage = "Le nom complet ne doit pas dépasser 150 caractères.")]
        public string? FullName { get; set; }

        [Phone(ErrorMessage = "Le format du numéro de téléphone n'est pas valide.")]
        public string? PhoneNumber { get; set; }

        public string? Photo { get; set; } // Photo en Base64 ou URL

        // Champs pour le changement de mot de passe
        public string? CurrentPassword { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir entre 6 et 100 caractères.")]
        public string? NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Les mots de passe ne correspondent pas.")]
        public string? ConfirmPassword { get; set; }
    }

    public class ProfileService
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _jsRuntime;

        public ProfileService(HttpClient httpClient, IJSRuntime jsRuntime)
        {
            _httpClient = httpClient;
            _jsRuntime = jsRuntime;
        }

        private const string ApiUrl = "api/account/profile";

        // ✅ Ajoute le token d'authentification aux requêtes
        private async Task AddAuthHeader()
        {
            var token = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "token");
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
        }

        // ✅ GET : Récupère le profil avec authentification
        public async Task<UpdateProfileDTO> GetProfileAsync()
        {
            await AddAuthHeader();
            var response = await _httpClient.GetAsync(ApiUrl);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Erreur lors de la récupération du profil: {response.StatusCode}");
            }

            var profileDto = await response.Content.ReadFromJsonAsync<UpdateProfileDTO>();
            return profileDto ?? new UpdateProfileDTO();
        }

        // ✅ PUT : Met à jour le profil avec authentification (incluant mot de passe optionnel)
        public async Task UpdateProfileAsync(UpdateProfileDTO updateDTO)
        {
            await AddAuthHeader();

            var response = await _httpClient.PutAsJsonAsync(ApiUrl, updateDTO);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Erreur lors de la mise à jour: {errorContent}");
            }
        }
    }
}