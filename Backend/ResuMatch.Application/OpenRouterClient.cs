using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResuMatch.Application
{
    public class OpenRouterClient
    {
        private readonly HttpClient _http;

        private readonly IConfiguration _config;
        public OpenRouterClient(HttpClient http, IConfiguration config)
        {
            _http = http;
            _config = config;
            
            var apiKey = _config["OpenRouter:ApiKey"] 
                ?? throw new Exception("OpenRouter:ApiKey not found in configuration.");

            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);
        }

        public async Task<string> SendAsync(object payload)
        {
            var json = JsonSerializer.Serialize(payload);
            const int maxRetries = 3;
            int delayMs = 2000; // Start with 2s delay for free models

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                var res = await _http.PostAsync(
                    "https://openrouter.ai/api/v1/chat/completions",
                    new StringContent(json, Encoding.UTF8, "application/json"));

                if (res.StatusCode == System.Net.HttpStatusCode.TooManyRequests) // 429
                {
                    if (attempt == maxRetries) throw new Exception("OpenRouter Rate Limit exceeded after multiple retries.");
                    
                    await Task.Delay(delayMs);
                    delayMs *= 2; // Exponential backoff
                    continue;
                }

                res.EnsureSuccessStatusCode();

                var result = await res.Content.ReadAsStringAsync();
                var parsed = JsonSerializer.Deserialize<OpenRouterResponse>(result);
                
                // 🔴 Handle API error
                if (parsed?.Error != null)
                    throw new Exception($"OpenRouter Error: {parsed.Error.Message}");

                // 🔴 Handle missing data
                if (parsed?.Choices == null || parsed.Choices.Count == 0)
                    throw new Exception("No choices returned from OpenRouter");

                return parsed.Choices[0].Message?.Content
                    ?? throw new Exception("Message content is null");
            }

            throw new Exception("OpenRouter request failed.");
        }
    }

    public class OpenRouterResponse
    {
        [JsonPropertyName("choices")]
        public List<Choice> Choices { get; set; }

        [JsonPropertyName("error")]
        public Error Error { get; set; }
    }

    public class Choice
    {
        [JsonPropertyName("message")]
        public Message Message { get; set; }
    }

    public class Message
    {
        [JsonPropertyName("content")]
        public string Content { get; set; }
    }

    public class Error
    {
        [JsonPropertyName("message")]
        public string Message { get; set; }
    }
}
