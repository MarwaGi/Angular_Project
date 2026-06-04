using Front.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Net.Http.Json;

namespace Front.Services
{
    public class AuthService
    {
        private readonly HttpClient http;
        private readonly IJSRuntime js;
        private readonly CustomAuthStateProvider authProvider;

        public AuthService(
          HttpClient http,
          IJSRuntime js,
          AuthenticationStateProvider authProvider)
        {
            this.http = http;
            this.js = js;
            this.authProvider = (CustomAuthStateProvider)authProvider;
        }

        // =========================
        // LOGIN (CORRIGÉ)
        // =========================
        public async Task<LoginResult?> Login(object loginData)
        {
            var response = await http.PostAsJsonAsync("api/Account/login", loginData);

            if (!response.IsSuccessStatusCode)
                return null;

            var result = await response.Content.ReadFromJsonAsync<LoginResult>();

            if (result != null)
            {
                await js.InvokeVoidAsync("localStorage.setItem", "token", result.Token);
                await js.InvokeVoidAsync("localStorage.setItem", "role", result.Role);

                // ✅ NOUVEAU : Stocke le nom complet
                await js.InvokeVoidAsync("localStorage.setItem", "fullName", result.FullName);

                // L'ancienne ligne sur "username" n'est plus nécessaire si on utilise "fullName" pour l'affichage
                // await js.InvokeVoidAsync("localStorage.setItem", "username", result.Username);

                authProvider.NotifyUserAuthentication();
            }

            return result;
        }

        // =========================
        // REGISTER (FIX ERROR)
        // =========================
        public async Task<bool> Register(object registerData)
        {
            var response = await http.PostAsJsonAsync(
              "api/Account/register",
              registerData
            );

            return response.IsSuccessStatusCode;
        }

        // =========================
        // GET TOKEN (FIX ERROR)
        // =========================
        public async Task<string?> GetTokenAsync()
        {
            return await js.InvokeAsync<string>(
              "localStorage.getItem",
              "token"
            );
        }

        // =========================
        // LOGOUT (CORRIGÉ)
        // =========================
        public async Task Logout()
        {
            // Nettoyage de toutes les clés utilisées
            await js.InvokeVoidAsync("localStorage.removeItem", "token");
            await js.InvokeVoidAsync("localStorage.removeItem", "role");
            await js.InvokeVoidAsync("localStorage.removeItem", "fullName");
            await js.InvokeVoidAsync("localStorage.removeItem", "username"); 

            authProvider.NotifyUserLogout();
        }
    }

    // =========================
    // LOGIN RESULT MODEL (CORRIGÉ)
    // =========================
    // Modèle LoginResult (où qu'il soit défini)
    public class LoginResult
    {
        public string Token { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public DateTime Expiration { get; set; }
        // ✅ LIGNE MANQUANTE
        public string FullName { get; set; } = string.Empty;
    }

    // Ajouté pour la cohérence
    public class LoginDTO
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}