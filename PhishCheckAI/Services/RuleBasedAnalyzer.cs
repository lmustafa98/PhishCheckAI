using System.Text.RegularExpressions;
using System.Linq;
using PhishCheckAI.Models;

namespace PhishCheckAI.Services
{
    public class RuleBasedAnalyzer
    {
        private static readonly Regex UrlRegex =
        new(@"https?://[^\s]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public List<RuleBasedFinding> Analyze(string text)
        {
            text ??= "";
            var findings = new List<RuleBasedFinding>();
            var lower = text.ToLowerInvariant();

            void Add(string type, string desc, int weight) =>
                findings.Add(new RuleBasedFinding { Type = type, Description = desc, Weight = weight });

            if (lower.Contains("urgent") || lower.Contains("immediately") || lower.Contains("within 24 hours"))
                Add("Urgency", "Message uses urgent language to pressure you.", 10);

            if (lower.Contains("verify your account") || lower.Contains("confirm your password"))
                Add("Credential Request", "Asks you to verify your account or provide a password.", 20);

            if (lower.Contains("gift card") || lower.Contains("amazon card") || lower.Contains("itunes card"))
                Add("Gift Cards", "Gift card payment is a common scam indicator.", 15);

            if (UrlRegex.IsMatch(text))
                Add("Links", "Contains links – verify they are legitimate before clicking.", 10);

            if (lower.Contains("bank") || lower.Contains("paypal") || lower.Contains("microsoft") || lower.Contains("apple"))
                Add("Impersonation", "Mentions brands that are often impersonated in phishing.", 5);

            return findings;
        }

        public int GetRuleScore(List<RuleBasedFinding> findings)
        {
            if (!findings.Any()) return 10;          // almost no red flags
            var sum = findings.Sum(f => f.Weight);
            return Math.Min(90, 20 + sum);           // clamp to 20–90
        }

        public string GetRiskLabel(int combinedScore)
        {
            if (combinedScore >= 70) return "Likely Phish";
            if (combinedScore >= 40) return "Suspicious";
            return "Likely Safe";
        }
    }
}
