using Front.Auth;
using Front.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using System.Net.Http;

namespace Front
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);
            builder.RootComponents.Add<App>("#app");
            builder.RootComponents.Add<HeadOutlet>("head::after");

            // ✅ Configuration de l'URL de l'API Backend
            var baseUri = new Uri("http://localhost:5264/");

            // Configuration du HttpClient avec timeout
            builder.Services.AddScoped(sp => new HttpClient
            {
                BaseAddress = baseUri,
                Timeout = TimeSpan.FromSeconds(30)
            });

            // ✅ AuthService
            builder.Services.AddScoped<AuthService>();

            // ✅ EventService
            builder.Services.AddScoped<EventService>(sp =>
            {
                var http = sp.GetRequiredService<HttpClient>();
                var auth = sp.GetRequiredService<AuthService>();
                return new EventService(http, auth);
            });

            // ✅ UserService
            builder.Services.AddScoped<UserService>(sp =>
            {
                var http = sp.GetRequiredService<HttpClient>();
                var auth = sp.GetRequiredService<AuthService>();
                return new UserService(http, auth);
            });

            // ✅ ProfileService
            builder.Services.AddScoped<ProfileService>(sp =>
            {
                var http = sp.GetRequiredService<HttpClient>();
                var js = sp.GetRequiredService<IJSRuntime>();
                return new ProfileService(http, js);
            });

            // ✅ RegistrationService
            builder.Services.AddScoped<RegistrationService>(sp =>
            {
                var http = sp.GetRequiredService<HttpClient>();
                var auth = sp.GetRequiredService<AuthService>();
                return new RegistrationService(http, auth);
            });


            builder.Services.AddScoped<ResultService>(sp =>
            {
                var http = sp.GetRequiredService<HttpClient>();
                var auth = sp.GetRequiredService<AuthService>();

                // ✅ Si ResultService a maintenant un constructeur (HttpClient, AuthService)
                return new ResultService(http, auth);

                // ⚠️ Sinon, si ResultService n'accepte qu'un HttpClient :
                // return new ResultService(http);
            });


            // ✅ Authorization
            builder.Services.AddAuthorizationCore();
            builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthStateProvider>();

            await builder.Build().RunAsync();
        }
    }
}
