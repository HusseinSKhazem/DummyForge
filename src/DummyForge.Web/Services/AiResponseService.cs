using System.Text;
using System.Text.Json;

namespace DummyForge.Web.Services;

public interface IAiResponseService
{
    Task<string> GenerateAsync(string template, string? hint, CancellationToken ct = default);
}

public sealed class AiResponseService : IAiResponseService, IDisposable
{
    private readonly HttpClient _http;
    private readonly ILogger<AiResponseService> _logger;
    private readonly bool _configured;

    public AiResponseService(IConfiguration config, ILogger<AiResponseService> logger)
    {
        _logger = logger;

        var apiKey = config["Anthropic:ApiKey"]
            ?? config["ANTHROPIC_API_KEY"]
            ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _configured = false;
            _http = new HttpClient();
            _logger.LogWarning("Anthropic:ApiKey is not configured — AI responses will fall back to static body.");
            return;
        }

        _configured = true;
        _http = new HttpClient
        {
            BaseAddress = new Uri("https://api.anthropic.com"),
            Timeout = TimeSpan.FromSeconds(30)
        };
        _http.DefaultRequestHeaders.Add("x-api-key", apiKey);
        _http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _http.DefaultRequestHeaders.Add("anthropic-beta", "prompt-caching-2024-07-31");
    }

    public async Task<string> GenerateAsync(string template, string? hint, CancellationToken ct = default)
    {
        if (!_configured) return template;

        try
        {
            var hintPart = string.IsNullOrWhiteSpace(hint) ? "" : $"\n\nContext: {hint.Trim()}";

            var payload = new
            {
                model = "claude-haiku-4-5-20251001",
                max_tokens = 2048,
                system = new[]
                {
                    new
                    {
                        type = "text",
                        text = "You are a mock API data generator. Given a JSON template, return a COMPLETELY NEW JSON object with the EXACT same keys and nested structure. IMPORTANT: treat the template as a structural blueprint only — do NOT reuse the same names, IDs, cities, emails, dates, or any values from the template. Invent entirely new realistic data every single time: different person, different location, different numbers. Vary gender, nationality, age range, values significantly. Return ONLY the raw JSON — no markdown fences, no commentary.",
                        cache_control = new { type = "ephemeral" }
                    }
                },
                messages = new[]
                {
                    new { role = "user", content = $"Generate fresh JSON (request #{Random.Shared.Next(100000, 999999)}) with completely new invented values matching this structure:{hintPart}\n\n{template}" }
                }
            };

            var body = JsonSerializer.Serialize(payload);
            using var response = await _http.PostAsync(
                "/v1/messages",
                new StringContent(body, Encoding.UTF8, "application/json"),
                ct);

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("Anthropic API {Status}: {Error}", (int)response.StatusCode, err[..Math.Min(300, err.Length)]);
                return template;
            }

            var raw = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(raw);
            var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(text)) return template;

            return StripCodeFences(text.Trim());
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI generation failed — serving static template.");
            return template;
        }
    }

    private static string StripCodeFences(string text)
    {
        if (!text.StartsWith("```")) return text;
        var lines = text.Split('\n');
        var end = lines.Length - 1;
        while (end > 1 && !lines[end].TrimStart().StartsWith("```")) end--;
        return string.Join('\n', lines[1..end]).Trim();
    }

    public void Dispose() => _http.Dispose();
}
