using HelpDeskApi.Models;
using System.Text;
using System.Text.Json;

public class TicketAnalysisResult
{
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; }
}

public interface IGeminiService
{
    Task<TicketAnalysisResult?> AnalyzeTicketAsync(string subject, string description); //identify category and priority of ticket
    Task<string?> SuggestReplyAsync(string subject, string description, List<KnowledgeBaseArticle> articles);
}

public class GeminiService : IGeminiService
{
    private readonly HttpClient _http; //used for sending HTTP requests to the Gemini API
    private readonly string _model;
    private readonly ILogger<GeminiService> _logger; //for logging information, warnings, and errors

    public GeminiService(HttpClient http, IConfiguration config, ILogger<GeminiService> logger)
    {
        _http = http;
        _logger = logger;
        _model = config["Gemini:Model"] ?? "gemini-2.5-flash"; //read the model name

        _http.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
        _http.Timeout = TimeSpan.FromSeconds(20);
        _http.DefaultRequestHeaders.Add("x-goog-api-key", config["Gemini:ApiKey"]); //sending the API key in the request header.
    }

    public async Task<TicketAnalysisResult?> AnalyzeTicketAsync(string subject, string description)
    {
        var prompt = $@"You are a support ticket classifier for a company that calibrates and tests energy/gas meters and instruments.
                Category rules:
                - Technical: meter or instrument problems, calibration, accuracy, deviation
                - Billing: invoices, payments
                - Documentation: certificates, reports, paperwork
                - General: anything else

                Priority rules:
                - High: wrong readings affecting billing or safety, or an urgent deadline
                - Medium: normal issue
                - Low: general question

                Subject: {subject}
                Description: {description}";

        var schema = new
        {
            type = "OBJECT",
            properties = new
            {
                category = new { type = "STRING", @enum = new[] { "Technical", "Billing", "Documentation", "General" } },
                priority = new { type = "STRING", @enum = new[] { "Low", "Medium", "High" } }
            },
            required = new[] { "category", "priority" }
        };

        var json = await CallGeminiAsync(prompt, schema);
        if (json == null) return null;

        try
        {
            //convert the JSON response from the Gemini API into a TicketAnalysisResult object
            using var doc = JsonDocument.Parse(json);
            var cat = doc.RootElement.GetProperty("category").GetString();
            var pri = doc.RootElement.GetProperty("priority").GetString();

            if (Enum.TryParse<TicketCategory>(cat, true, out var category) &&
                Enum.TryParse<TicketPriority>(pri, true, out var priority))
            {
                return new TicketAnalysisResult { Category = category, Priority = priority };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini analysis response not parsed");
        }

        return null;
    }

    public async Task<string?> SuggestReplyAsync(string subject, string description, List<KnowledgeBaseArticle> articles)
    {
        var kb = articles.Count == 0
            ? "No relevant articles found.": string.Join("\n\n", articles.Select(a => $"### {a.Title}\n{a.Content}"));

        var prompt = $@"You are a helpful support agent for a company that calibrates and tests energy/gas meters and instruments.
            Write a short, polite reply (maximum 120 words) to the customer's ticket below.
            Use ONLY the knowledge base information given. If it does not cover the issue, say a team member will follow up.
            Do not invent facts, prices or dates.

            KNOWLEDGE BASE:
            {kb}

            TICKET SUBJECT: {subject}
            TICKET DESCRIPTION: {description}";

        return await CallGeminiAsync(prompt, null);
    }

    private async Task<string?> CallGeminiAsync(string prompt, object? schema)
    {
        try
        {
            var body = new Dictionary<string, object>
            {
                ["contents"] = new[] { new { parts = new[] { new { text = prompt } } } }
            };

            if (schema != null)
            {
                body["generationConfig"] = new
                {
                    responseMimeType = "application/json",
                    responseSchema = schema
                };
            }

            var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"v1beta/models/{_model}:generateContent", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Gemini API error {Status}: {Error}", response.StatusCode, error);
                return null;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini call failed");
            return null;
        }
    }
}