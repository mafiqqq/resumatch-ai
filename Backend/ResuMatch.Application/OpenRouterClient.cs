using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace ResuMatch.Application
{
    public class OpenRouterClient
    {
        private readonly HttpClient _http;

        public OpenRouterClient(HttpClient http, IConfiguration config)
        {
            _http = http;
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", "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");
        }

        public async Task<string> SendAsync(object payload)
        {
            var json = JsonConvert.SerializeObject(payload);

            var res = await _http.PostAsync(
                "https://openrouter.ai/api/v1/chat/completions",
                new StringContent(json, Encoding.UTF8, "application/json"));

            res.EnsureSuccessStatusCode();

            var result = await res.Content.ReadAsStringAsync();
            var parsed = JsonConvert.DeserializeObject<OpenRouterResponse>(result);
            
            // 🔴 Handle API error
            if (parsed?.Error != null)
                throw new Exception($"OpenRouter Error: {parsed.Error.Message}");

            // 🔴 Handle missing data
            if (parsed?.Choices == null || parsed.Choices.Count == 0)
                throw new Exception("No choices returned from OpenRouter");

            return parsed.Choices[0].Message?.Content
                ?? throw new Exception("Message content is null");
        }
    }

    public class OpenRouterResponse
    {
        public List<Choice> Choices { get; set; }
        public Error Error { get; set; }
    }

    public class Choice
    {
        public Message Message { get; set; }
    }

    public class Message
    {
        public string Content { get; set; }
    }

    public class Error
    {
        public string Message { get; set; }
    }
}
