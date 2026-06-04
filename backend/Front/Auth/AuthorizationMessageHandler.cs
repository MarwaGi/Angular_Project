using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Front.Auth
{
    public class AuthorizationMessageHandler : DelegatingHandler
    {
        private readonly IJSRuntime _js;

        public AuthorizationMessageHandler(IJSRuntime js)
        {
            _js = js;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            // 1. Récupérer le token depuis le localStorage (clé "token" de AuthService)
            var token = await _js.InvokeAsync<string>("localStorage.getItem", "token");

            // 2. Si un token existe, l'ajouter à l'en-tête
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            // 3. Poursuivre la requête
            return await base.SendAsync(request, cancellationToken);
        }
    }
}