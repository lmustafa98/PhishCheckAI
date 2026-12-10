namespace PhishCheckAI.Models
{
    public class AnalyzeRequest
    {
        public string? Text { get; set; }
        public string? Channel { get; set; } // email, sms, whatsapp, etc.
    }

    public class RuleBasedFinding
    {
        public string Type { get; set; } = "";
        public string Description { get; set; } = "";
        public int Weight { get; set; }
    }

    public class AnalyzeResponse
    {
        public string RiskLevel { get; set; } = "Unknown"; // Likely Safe / Suspicious / Likely Phish
        public int Score { get; set; }                     // 0–100
        public string Explanation { get; set; } = "";
        public List<RuleBasedFinding> RuleFindings { get; set; } = new();
        public List<string> Tips { get; set; } = new();
    }
}
