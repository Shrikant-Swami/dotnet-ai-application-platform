namespace DotNetAI.API.Models
{
    public class PromptModels
    {
        // Code Review Request
        public record CodeReviewRequest(
            string code,
            string language = "csharp"
        );

        // Code Review Response
        public record CodeReviewResponse(
            string Verdict,        // APPROVED | NEEDS_WORK | REJECTED
            string[] Issues,       // Specific issues found
            string[] Suggestions,  // Improvement suggestions
            int ComplexityScore,   // 1-10
            string Summary
        );

        // Bug Report Request
        public record BugReportRequest(
            string description
        );

        // Bug Severity Result
        public record BugSeverityResult(
            string severity,
            string summary
        );
    }
}
