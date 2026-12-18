using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel;
using static DotNetAI.API.Models.ChatModels;

namespace DotNetAI.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class KernelController : ControllerBase
    {

        private readonly Kernel _kernel;
        public KernelController(Kernel kernel)
        {
            _kernel = kernel;
        }


        [HttpPost("ask")]
        public async Task<ActionResult<ChatResponse>> Ask(
    [FromBody] ChatRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("Message cannot be empty.");
            }

            var settings = new PromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            };

            var arguments = new KernelArguments(settings);

            var result = await _kernel.InvokePromptAsync(
                request.Message,
                arguments);

            return Ok(new ChatResponse(
                result.ToString(),
                "Semantic Kernel"));
        }

         
    }
}
