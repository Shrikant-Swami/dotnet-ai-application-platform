using Azure;
using Azure.AI.OpenAI;
using DotNetAI.API.Plugins;
using DotNetAI.API.Services;
using Microsoft.SemanticKernel;
using OpenAI;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();



// Register AzureOpenAIClient - reused across every request
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();

    return new AzureOpenAIClient(
        new Uri(config["AzureOpenAI:Endpoint"]!),
        new AzureKeyCredential(config["AzureOpenAI:ApiKey"]!));
});

// Register OpenAIClient - reused across every request
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();

    return new OpenAIClient(        
        new AzureKeyCredential(config["OpenAI:ApiKey"]!));
});

// Register Semantic Kernel
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();

    var kb = Kernel.CreateBuilder();

    kb.AddAzureOpenAIChatCompletion(
        deploymentName: config["AzureOpenAI:DeploymentName"]!,
        endpoint: config["AzureOpenAI:Endpoint"]!,
        apiKey: config["AzureOpenAI:ApiKey"]!);

    var kernel = kb.Build();

    kernel.Plugins.AddFromType<DevToolsPlugin>();

    return kernel;
});

builder.Services.AddSingleton<RagService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
