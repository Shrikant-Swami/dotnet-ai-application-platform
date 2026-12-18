# .NET AI Application Platform

**An evolving ASP.NET Core application exploring enterprise AI integration patterns with Azure OpenAI, Microsoft Semantic Kernel, custom developer tools, and retrieval-augmented generation (RAG).**

**Status:** Active development | **Milestone:** AI integration and RAG foundation 
## Project Overview

This project brings essential generative AI building blocks into a single C#/.NET backend. It explores how to integrate managed AI models, extend their capabilities through plugins, apply structured prompting, and ground answers in indexed documents rather than relying solely on model knowledge.

The focus is on **backend integration, maintainable service boundaries, cloud resource configuration and practical AI workflows**. It is an implementation portfolio project, not a claim of production readiness.

## Technology Stack

| Area | Technologies and concepts |
| --- | --- |
| Backend | C#, ASP.NET Core Web API, .NET dependency injection, async/await |
| AI integration | Azure OpenAI, OpenAI .NET SDK, GPT-4.1-mini |
| AI orchestration | Microsoft Semantic Kernel, native plugins, function calling |
| Prompt engineering | Role-based prompting, few-shot classification, context injection, JSON response formatting |
| Knowledge retrieval | RAG, Azure AI Search, vector similarity search, HNSW |
| Embeddings | Azure OpenAI `text-embedding-ada-002`, 1536-dimensional vector index |
| Development | Visual Studio, NuGet, Scalar for API exploration, Git/GitHub |
| Configuration | `appsettings.json`, .NET User Secrets |

## Engineering Capabilities

### Multi-provider AI integration
- Integrates Azure OpenAI and direct OpenAI through separate configured clients.
- Supports model-backed developer assistance through an ASP.NET Core service layer.

### Semantic Kernel and extensibility
- Configures Semantic Kernel with Azure-hosted chat completion.
- Adds a custom `DevToolsPlugin` for programming tips, design-pattern suggestions, and size-based code complexity guidance.
- Explores model-selected plugin invocation for developer workflows.

### AI-driven developer workflows
- Implements code review concepts using role constraints and runtime context.
- Explores few-shot bug severity classification and structured JSON code analysis.
- Keeps model-generated assessments distinct from deterministic program analysis.

### Retrieval-augmented generation
- Splits source documents into overlapping chunks and generates embeddings using Azure OpenAI.
- Stores text, source metadata, and embeddings in an Azure AI Search vector index.
- Retrieves relevant document chunks and supplies them as grounding context for generated answers.
- Uses source names to support a traceable retrieval workflow.

## How the RAG flow works
 
```mermaid
flowchart LR
    D[Documents] --> C[Chunking] --> I[(Azure AI Search)]
    Q[Question] --> R[Retrieval]
    I --> R --> M[Foundry model] --> A[Grounded answer]
```

**Verification checkpoint:** The search index and RAG service implementation exist. The embedding client was corrected from direct OpenAI to Azure OpenAI following a billing-related API error. A successful end-to-end ingestion and retrieval result has not yet been confirmed.

## Design Approach

- **Separation of responsibilities:** Web API controllers expose application operations while service classes own AI integrations and retrieval behavior.
- **Dependency injection:** Reusable AI and search clients are supplied through the application service container.
- **Configuration discipline:** Deployment names and service endpoints are configurable; credentials belong outside source control.
- **Grounded generation:** RAG answers are constructed from retrieved knowledge context.
- **Incremental delivery:** Capabilities are added and tested as the learning/application milestones progress.

## Local Development

1. Open the solution in Visual Studio and select `DotNetAI.API` as the startup project.
2. Set Azure OpenAI deployments and Azure AI Search resource configuration in `appsettings.json`.
3. Store API keys using **Manage User Secrets** for the API project. Do not commit secrets.
4. Restore NuGet packages, build, and run the solution.
5. Use Scalar to exercise implemented workflows; validate Azure quotas and search indexing separately.

Required configuration sections include `AzureOpenAI` (`Endpoint`, `DeploymentName`, `EmbeddingDeployment`, `ApiKey`) and `AzureSearch` (`Endpoint`, `IndexName`, `ApiKey`). Direct OpenAI is optional and requires its own `OpenAI:ApiKey`.

## Development Roadmap

**Current milestone:** Azure AI integration, Semantic Kernel plugins, prompting patterns, and RAG implementation.

**Remaining course coverage (six modules):**
- [ ] AI memory and conversation history
- [ ] Streaming AI responses
- [ ] Multi-tool AI agents
- [ ] Vector database comparison and Qdrant exploration
- [ ] Function calling integration and refinement
- [ ] Final integration, validation, and documentation pass

**Immediate validation priorities:** Confirm successful RAG ingestion, indexed document count, and grounded question/answer retrieval; improve failure handling and structured response validation.

The roadmap represents planned work, not implemented features.

## Learning Source & Attribution

This project is developed alongside **Sandeep | AI Solutions' Complete .NET AI Developer Course 2026** and adapted through hands-on implementation and troubleshooting.

- [Course video](https://www.youtube.com/watch?v=oGVPH-_8ygc)
- [Original author's source repository](https://github.com/sandeeppatil-newvision/Complete-DotNet-AI-API)

This repository documents the author's learning implementation. It does not claim that the tutorial's architecture or source concepts were created independently.

## Project Status

**Work in progress.** No production-readiness, performance, security-hardening, or end-to-end validation claims are made at this stage. Screenshots and low-level route inventories are intentionally deferred until the application milestone is complete.

---

**By Shrikant Swami**
---

⭐ If you found this project useful, consider giving it a star.