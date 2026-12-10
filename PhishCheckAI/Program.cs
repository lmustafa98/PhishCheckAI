using Microsoft.AspNetCore.Mvc;
using PhishCheckAI.Models;
using PhishCheckAI.Services;
using PhishCheckAI;

var builder = WebApplication.CreateBuilder(args);

// ✅ Load OpenAI key from AWS Secrets Manager (in AWS)
var openAiKey = AwsSecrets.GetOpenAiKeyAsync(builder.Configuration)
                          .GetAwaiter()
                          .GetResult();

if (!string.IsNullOrWhiteSpace(openAiKey))
{
    builder.Configuration["OpenAI:ApiKey"] = openAiKey;
}

// Services (dependency injection)
builder.Services.AddHttpClient();
builder.Services.AddScoped<RuleBasedAnalyzer>();
builder.Services.AddScoped<OpenAiPhishAnalyzer>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve HTML/CSS/JS from wwwroot
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();

// POST /api/analyze
app.MapPost("/api/analyze", async (
    [FromBody] AnalyzeRequest request,
    RuleBasedAnalyzer ruleAnalyzer,
    OpenAiPhishAnalyzer aiAnalyzer) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest("Text is required.");

    var ruleFindings = ruleAnalyzer.Analyze(request.Text);
    var ruleScore = ruleAnalyzer.GetRuleScore(ruleFindings);

    var result = new AnalyzeResponse
    {
        Score = ruleScore,
        RuleFindings = ruleFindings,
        Explanation = "This score is based on local phishing rules.",
        Tips = ["Verify the sender through a trusted contact method before acting."]
    };

    if (aiAnalyzer.IsConfigured)
    {
        var (aiScore, explanation, tips) =
            await aiAnalyzer.AnalyzeAsync(request.Text, request.Channel);
        result.Score = (int)Math.Round((ruleScore + aiScore) / 2.0);
        result.Explanation = explanation;
        result.Tips = tips;
    }

    result.RiskLevel = ruleAnalyzer.GetRiskLabel(result.Score);
    return Results.Ok(result);
})
.WithName("AnalyzePhish")
.WithOpenApi();

app.Run();
