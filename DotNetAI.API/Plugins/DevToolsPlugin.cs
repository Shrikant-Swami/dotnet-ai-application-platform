using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace DotNetAI.API.Plugins
{

    public class DevToolsPlugin
    {
        // Existing Plugin Function
        [KernelFunction("get_programming_tip")]
        [Description("Provides a programming tip for a given technology.")]
        public string GetProgrammingTip(
            [Description("Programming language or technology")]
            string technology)
        {
            return technology.ToLowerInvariant() switch
            {
                "c#" => "Use async/await for asynchronous operations.",

                "dotnet" => "Use dependency injection for managing services.",

                "azure" => "Store credentials securely using Azure Key Vault.",

                _ => $"Follow best practices when developing with {technology}."
            };
        }

        // New Plugin Function
        [KernelFunction]
        [Description("Suggests the best .NET design pattern for a described coding problem")]
        public string SuggestPattern(
            [Description("Description of the coding problem to solve")]
            string problem)
        {
            return problem.ToLowerInvariant() switch
            {
                var p when p.Contains("notify") || p.Contains("event")
                    => "Observer Pattern - one change triggers multiple listeners.",

                var p when p.Contains("create") || p.Contains("instantiate")
                    => "Factory Pattern - centralize object creation logic.",

                var p when p.Contains("database") || p.Contains("repository")
                    => "Repository Pattern - abstract data access from business logic.",

                var p when p.Contains("cache")
                    => "Decorator Pattern - wrap expensive calls with a caching layer.",

                _ => "Strategy Pattern - interchangeable algorithms or behaviours."
            };
        }
        [KernelFunction]
        [Description("Analyzes code complexity based on the number of lines.")]
        public string AnalyzeComplexity(
        [Description("Number of lines of code to evaluate")] int lineCount)
        {
            return lineCount switch
            {
                < 20 => $"{lineCount} lines - Simple. Easy to test.",

                < 60 => $"{lineCount} lines - Low complexity. Keep methods focused.",

                < 150 => $"{lineCount} lines - Moderate complexity. Consider splitting methods.",

                _ => $"{lineCount} lines - High complexity. Refactor into smaller classes."
            };
        }
    }
}
