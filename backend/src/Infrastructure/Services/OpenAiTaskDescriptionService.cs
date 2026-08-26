using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartTaskManagement.Application.Interfaces;

namespace SmartTaskManagement.Infrastructure.Services;

/// <summary>
/// Improves a raw task description via the OpenAI Chat Completions API.
/// Falls back to returning the trimmed original description if the AI call
/// fails, so the feature degrades gracefully instead of breaking task creation.
/// </summary>
public class OpenAiTaskDescriptionService : ITaskDescriptionAiService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<OpenAiTaskDescriptionService> _logger;

    private const string SystemPrompt =
        "You are a helpful assistant embedded in a project management tool. " +
        "Rewrite the user's task description to be professional, clear, and actionable. " +
        "Fix grammar and spelling. Expand overly short input into a concrete, actionable sentence or two. " +
        "Do not invent specific dates, names, or numbers that were not implied by the input. " +
        "Return ONLY the improved description text, with no preamble, quotes, or explanation.";

    public OpenAiTaskDescriptionService(HttpClient httpClient, IConfiguration config, ILogger<OpenAiTaskDescriptionService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
    }

    public async Task<string> ImproveDescriptionAsync(string rawDescription, CancellationToken ct = default)
    {
        var apiKey = _config["OpenAI:ApiKey"];
        var model = _config["OpenAI:Model"] ?? "gpt-4o-mini";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("OpenAI API key not configured; returning original description unmodified.");
            return rawDescription.Trim();
        }

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = JsonContent.Create(new
            {
                model,
                messages = new object[]
                {
                    new { role = "system", content = SystemPrompt },
                    new { role = "user", content = rawDescription }
                },
                temperature = 0.4,
                max_tokens = 300
            });

            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            var improved = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return string.IsNullOrWhiteSpace(improved) ? rawDescription.Trim() : improved.Trim();
        }
        catch (Exception ex)
        {
            // Never let an AI provider outage break task creation/update.
            _logger.LogError(ex, "OpenAI task description improvement failed; falling back to original text.");
            return rawDescription.Trim();
        }
    }
}
