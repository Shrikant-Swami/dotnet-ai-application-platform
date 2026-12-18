using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenAI.Chat;
using System.Text.Json;
using static DotNetAI.API.Models.PromptModels;

namespace DotNetAI.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PromptController : ControllerBase
    {
        private readonly Azure.AI.OpenAI.AzureOpenAIClient _azureOpenAIClient;
        private readonly OpenAI.OpenAIClient _openAIClient;
        private readonly IConfiguration _configuration;


        public PromptController( Azure.AI.OpenAI.AzureOpenAIClient azureOpenAIClient, OpenAI.OpenAIClient openAIClient, IConfiguration configuration )
        {
            _azureOpenAIClient = azureOpenAIClient;
            _openAIClient = openAIClient;
            _configuration = configuration;
        }


        // Helper - gets the Azure OpenAI ChatClient
        private ChatClient GetChatClient()
        {
            return _azureOpenAIClient.GetChatClient(
                _configuration["AzureOpenAI:DeploymentName"]!);
        }



        [HttpPost("review")]
        public async Task<ActionResult<CodeReviewResponse>> Review([FromBody] CodeReviewRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.code))
                return BadRequest("Code cannot be empty.");

            // Pattern 1 - Role + Constraints
            // Weak: "You are a helpful assistant."
            // Strong: role + rules + exact format

            var systemPrompt = """
                                    You are a senior .NET code reviewer with 10 years experience.

                                    Rules you MUST follow:
                                    - Never use "Great question!" or "Certainly!".
                                    - Acceptable code -> respond with exactly APPROVED
                                    - Each issue on a new line: ISSUE: [description]
                                    - Each fix on a new line: SUGGEST: [description]
                                    - Max response: 200 words. Tone: direct, technical.
                                    """;

            // Pattern 2 - Dynamic Context Injection at runtime
                            var userContext = $"""
                            Review this {request.language} code.
                            Review date: {DateTime.UtcNow:yyyy-MM-dd}
                            (Adjust feedback depth to match developer level.)

                            Code:   {request.code} 
                            """;

                            var messages = new List<OpenAI.Chat.ChatMessage>
                            {
                            new SystemChatMessage(systemPrompt),
                            new UserChatMessage(userContext)
                            };

            var chatClient = GetChatClient();

            var result = await chatClient.CompleteChatAsync(messages);

            var responseText = result.Value.Content[0].Text;

            // Parse the response into CodeReviewResponse
            return Ok(new CodeReviewResponse(   Verdict: "APPROVED", Issues: Array.Empty<string>(),  Suggestions: new[] { responseText }, ComplexityScore: 5, Summary: responseText));
        }


        /// <summary>
        /// Pattern 3: Few-Shot Prompting
        /// Pattern 4: Reasoning before answering
        /// </summary>
        [HttpPost("classify")]
        public async Task<ActionResult<BugSeverityResult>> Classify(
            [FromBody] BugReportRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.description))
            {
                return BadRequest("Bug description cannot be empty.");
            }

                            // Pattern 3 - Few-Shot: examples teach format, not descriptions
                            var prompt = $"""
                        Classify the severity of this bug report.
                        Respond with ONLY: LOW, MEDIUM, HIGH, or CRITICAL.

                        Examples:
                        Bug: Button text misaligned by 2px → LOW
                        Bug: Dashboard slow with 1000+ records → MEDIUM
                        Bug: Payment fails for Visa 4111 cards → HIGH
                        Bug: All users logged out, cannot log in → CRITICAL

                        // Pattern 4 - Evaluate impact before answering
                        Consider:
                        1. Does this affect security or data integrity?
                        2. How many users are impacted?
                        3. Is there a workaround?
                        Final answer on the last line only.

                        Bug: {request.description}
                        """;

            var chatClient = GetChatClient();

            var result = await chatClient.CompleteChatAsync(prompt);

            var responseText = result.Value.Content[0].Text.Trim();

            var severity = responseText.ToUpperInvariant();

            // Validate model output
            if (severity is not ("LOW" or "MEDIUM" or "HIGH" or "CRITICAL"))
            {
                return StatusCode(
                    502,
                    "AI returned an invalid bug severity.");
            }

            return Ok(new BugSeverityResult(
                severity,
                request.description));
        }

        /// <summary>
        /// Pattern 5: Strict JSON - no markdown, no fences
        /// </summary>
        [HttpPost("analyze")]
        public async Task<ActionResult<CodeReviewResponse>> Analyze(
            [FromBody] CodeReviewRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.code))
            {
                return BadRequest("Code cannot be empty.");
            }

            // Describe the exact JSON schema in the prompt
            // Plain raw string - no interpolation
            var schemaPart = """
        You are a .NET code reviewer. Analyse the following code.

        Return a JSON object with EXACTLY these fields:

        {
          "verdict": "APPROVED | NEEDS_WORK | REJECTED",
          "issues": ["string", "..."],
          "suggestions": ["string", "..."],
          "complexityScore": 5,
          "summary": "one sentence max"
        }

        Rules:
        - Return ONLY the JSON. No markdown. No preamble.
        - verdict must be APPROVED, NEEDS_WORK, or REJECTED.
        - issues and suggestions must be arrays, even if empty.
        - complexityScore must be an integer from 1 to 10.
        - summary must be one sentence maximum.
        """;

            // Append interpolated parts (language and code)
            var prompt = schemaPart
                + "\n"
                + $"{request.language} code:\n"
                + request.code;

            // API-level constraint
            var options = new ChatCompletionOptions
            {
                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat()
            };

            var result = await GetChatClient()
                .CompleteChatAsync(
                    [new UserChatMessage(prompt)],
                    options);

            var responseText = result.Value.Content[0].Text;

            // Parse AI JSON into CodeReviewResponse
            CodeReviewResponse? review;

            try
            {
                review = JsonSerializer.Deserialize<CodeReviewResponse>(
                    responseText,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Failed to parse review result.");
            }

            if (review is null)
            {
                return StatusCode(
                    502,
                    "Failed to parse review result.");
            }

            return Ok(review);
        }

    }
}
