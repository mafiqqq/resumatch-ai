using System.Threading.Tasks;

namespace ResuMatch.Application
{
    public class CoverLetterAgent
    {
        private readonly LlmExecutor _executor;

        public CoverLetterAgent(LlmExecutor executor)
        {
            _executor = executor;
        }

        public async Task<string> Run(string resume, string jd)
        {
            var payload = new
            {
                model = "openai/gpt-4o",
                messages = new[]
                {
                    new { role = "system", content = "Write professional cover letter" },
                    new { role = "user", content = $"RESUME:\n{resume}\nJOB:\n{jd}" }
                }
            };

            return await _executor.ExecuteAsync(payload);
        }
    }
}
