using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PhishCheckAI.Models;

namespace PhishCheckAI.Services
{
    public class OpenAiPhishAnalyzer
    {
        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

        public OpenAiPhishAnalyzer(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClient = httpClientFactory.CreateClient();
            _apiKey = config["OpenAI:ApiKey"];
        }

        public async Task<(int aiScore, string explanation, List<string> tips)> AnalyzeAsync(
            string text,
            string? channel)
        {
            var url = "https://api.openai.com/v1/chat/completions";

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _apiKey);

            var systemPrompt = """
        You are an assistant that classifies messages as phishing or safe.
        Return:
        - A phishing risk score from 0 to 100 (only number).
        - A short explanation (2-3 sentences).
        - Exactly 3 short safety tips in bullet form.

        Respond in this format:
        Score: <number>
        Explanation: <text>
        Tips:
        - <tip1>
        - <tip2>
        - <tip3>
        """;

            var userContent = $"Channel: {channel ?? "unknown"}\n\nMessage:\n{text}";

            var payload = new
            {
                model = "gpt-4o-mini",
                messages = new[]
                {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userContent }
            },
                temperature = 0.2
            };

            var json = JsonSerializer.Serialize(payload);
            var response = await _httpClient.PostAsync(
                url,
                new StringContent(json, Encoding.UTF8, "application/json"));

            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);

            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "";

            // Simple parsing of the text response
            var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            int aiScore = 50;
            var explanationLines = new List<string>();
            var tips = new List<string>();

            foreach (var line in lines)
            {
                var l = line.Trim();
                if (l.StartsWith("Score", StringComparison.OrdinalIgnoreCase))
                {
                    var digits = new string(l.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out var s))
                        aiScore = Math.Clamp(s, 0, 100);
                }
                else if (l.StartsWith("-"))
                {
                    tips.Add(l.TrimStart('-', ' ').Trim());
                }
                else if (l.StartsWith("Explanation", StringComparison.OrdinalIgnoreCase))
                {
                    var idx = l.IndexOf(':');
                    if (idx >= 0) explanationLines.Add(l[(idx + 1)..].Trim());
                    else explanationLines.Add(l);
                }
                else if (!l.StartsWith("Tips", StringComparison.OrdinalIgnoreCase))
                {
                    explanationLines.Add(l);
                }
            }

            var explanation = string.Join(" ", explanationLines);

            if (!tips.Any())
            {
                tips.AddRange(new[]
                {
                "Never share passwords or verification codes.",
                "Check sender address and URL spelling carefully.",
                "When in doubt, contact the company via official channels."
            });
            }

            return (aiScore, explanation, tips);
        }
    }
}
