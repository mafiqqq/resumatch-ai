using System.Threading.Tasks;

namespace ResuMatch.Application
{
    public class LlmExecutor
    {
        private readonly OpenRouterClient _client;

        public LlmExecutor(OpenRouterClient client)
        {
            _client = client;
        }

        public async Task<string> ExecuteAsync(object payload)
        {
            var raw = await _client.SendAsync(payload);

            return raw.Replace("```json", "").Replace("```", "").Trim();
        }
    }
}
