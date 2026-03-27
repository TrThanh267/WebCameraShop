using System.Text.Json;

namespace AssigmentC4_TrinhHuuThanh.Services
{
    public class GeminiService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public GeminiService(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        public async Task<string> CallGeminiAsync(string prompt, double temp = 0.7)
        {
            var apiKey = _config["Gemini:ApiKey"];
            string apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            var requestBody = new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } },
                generationConfig = new { temperature = temp, maxOutputTokens = 500 }
            };

            var client = _httpClientFactory.CreateClient();
            var response = await client.PostAsJsonAsync(apiUrl, requestBody);
            var jsonResponse = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode) return null;

            using JsonDocument doc = JsonDocument.Parse(jsonResponse);
            return doc.RootElement.GetProperty("candidates")[0]
                      .GetProperty("content").GetProperty("parts")[0]
                      .GetProperty("text").GetString();
        }
    }
}
