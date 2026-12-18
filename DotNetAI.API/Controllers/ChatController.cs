using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenAI.Chat;
using static DotNetAI.API.Models.ChatModels;

namespace DotNetAI.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly Azure.AI.OpenAI.AzureOpenAIClient _azureOpenAIClient;
        private readonly OpenAI.OpenAIClient _openAIClient;
        private readonly IConfiguration _configuration;

        public ChatController(Azure.AI.OpenAI.AzureOpenAIClient azureOpenAIClient, OpenAI.OpenAIClient openAIClient, IConfiguration configuration)
        {
            _azureOpenAIClient = azureOpenAIClient;
            _openAIClient = openAIClient;
            _configuration = configuration;
        }



        [HttpPost]
        public async Task<ActionResult<ChatResponse>> Post([FromBody] ChatRequest request, [FromQuery] string? provider = "azure")
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest("Message cannot be empty,Please enter a message.");

            //var chatClient = _azureOpenAIClient.GetChatClient(_configuration["AzureOpenAI:DeploymentName"]!);

            (ChatClient chatClient, string providerName) = provider.ToLower() switch
            {
                "openai" => (
                    _openAIClient.GetChatClient(
                        _configuration["OpenAI:Model"]!),
                    "OpenAI Direct"),

                _ => (
                    _azureOpenAIClient.GetChatClient(
                        _configuration["AzureOpenAI:DeploymentName"]!),
                    "Azure OpenAI")
            };

            var messages = new List<ChatMessage>
    {
        new SystemChatMessage( "You are a helpful .NET developer assistant."),
        new UserChatMessage(request.Message)
    };

            var result = await chatClient.CompleteChatAsync(messages);

            return Ok(new ChatResponse(  result.Value.Content[0].Text, providerName));
        }
    }
}
