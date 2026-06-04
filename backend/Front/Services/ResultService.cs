using System.Net.Http.Json;

namespace Front.Services
{
    public class ResultService
    {
        private readonly HttpClient _http;
        private readonly AuthService _auth;

        public ResultService(HttpClient http, AuthService auth)
        {
            _http = http;
            _auth = auth;
        }

        // --- Méthode privée pour ajouter le token automatiquement ---
        private async Task AddAuthHeaderAsync()
        {
            var token = await _auth.GetTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                _http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
        }

        // GET manage results pour un événement
        public async Task<List<ManageResultVM>> GetManageResultsAsync(int eventId)
        {
            await AddAuthHeaderAsync();
            return await _http.GetFromJsonAsync<List<ManageResultVM>>($"api/result/event/{eventId}/manage")
                   ?? new List<ManageResultVM>();
        }

        // GET tous les résultats
        public async Task<List<ManageResultVM>> GetAllResultsAsync()
        {
            await AddAuthHeaderAsync();
            return await _http.GetFromJsonAsync<List<ManageResultVM>>("api/result/all")
                   ?? new List<ManageResultVM>();
        }

        // GET mes résultats (participant)
        public async Task<List<MyResultVM>> GetMyResultsAsync()
        {
            await AddAuthHeaderAsync();
            return await _http.GetFromJsonAsync<List<MyResultVM>>("api/result/me")
                   ?? new List<MyResultVM>();
        }

        // SAVE results
        public async Task SaveResultsAsync(int eventId, List<PublishResultVM> results)
        {
            await AddAuthHeaderAsync();
            var response = await _http.PostAsJsonAsync($"api/result/event/{eventId}/save", results);
            response.EnsureSuccessStatusCode();
        }

        // UPDATE result
        public async Task UpdateResultAsync(int resultId, UpdateResultDTO dto)
        {
            await AddAuthHeaderAsync();
            var response = await _http.PutAsJsonAsync($"api/result/{resultId}", dto);
            response.EnsureSuccessStatusCode();
        }

        // DELETE result
        public async Task DeleteResultAsync(int resultId)
        {
            await AddAuthHeaderAsync();
            var response = await _http.DeleteAsync($"api/result/{resultId}");
            response.EnsureSuccessStatusCode();
        }

        // --- ViewModels ---
        public class ManageResultVM
        {
            public int Id { get; set; }
            public int EventId { get; set; }
            public string EventTitle { get; set; } = "";
            public string UserId { get; set; } = "";
            public int BibNumber { get; set; }
            public string FullName { get; set; } = "";
            public int FinishTime { get; set; }      // int en secondes
            public int? Rank { get; set; }
            public string? Category { get; set; }
        }

        public class PublishResultVM
        {
            public string UserId { get; set; } = "";
            public int FinishTime { get; set; }      // int
            public int? Rank { get; set; }
            public string? Category { get; set; }
        }

        public class UpdateResultDTO
        {
            public int? FinishTime { get; set; }    // int
            public int? Rank { get; set; }
            public string? Category { get; set; }
        }

        public class MyResultVM
        {
            public int FinishTime { get; set; }    // secondes
            public int Rank { get; set; }
            public string Category { get; set; } = string.Empty;
            public EventVM Event { get; set; } = new EventVM();
        }

        public class EventVM
        {
            public string Title { get; set; } = string.Empty;
            public DateTime DateTime { get; set; }
            public string Location { get; set; } = string.Empty;
        }
    }
}
