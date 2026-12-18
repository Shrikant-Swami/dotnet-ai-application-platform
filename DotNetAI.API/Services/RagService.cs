using Azure;
using Azure.AI.OpenAI;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.Models;
using OpenAI;
using OpenAI.Chat;
using System.Text.RegularExpressions;

namespace DotNetAI.API.Services
{
    public class RagService
    {

        //constructor + index creation 
        // Azure clients
        private readonly AzureOpenAIClient _azureOpenAIClient;
        private readonly SearchClient _searchClient;
        private readonly SearchIndexClient _searchIndexClient;
        private readonly IConfiguration _configuration;

        private const int chunkSize = 500;

        public RagService(AzureOpenAIClient azureOpenAIClient, IConfiguration configuration)
        {
            _azureOpenAIClient = azureOpenAIClient;
            _configuration = configuration;

            // Azure AI Search configuration
            string searchServiceEndpoint = _configuration["AzureSearch:Endpoint"] ?? throw new InvalidOperationException("Azure Search endpoint is missing.");
            string searchServiceApiKey = _configuration["AzureSearch:ApiKey"] ?? throw new InvalidOperationException("Azure Search API key is missing.");
            string indexName = _configuration["AzureSearch:IndexName"] ?? throw new InvalidOperationException("Azure Search index name is missing.");

            Uri serviceEndpoint = new Uri(searchServiceEndpoint);
            AzureKeyCredential credential = new AzureKeyCredential(searchServiceApiKey);
            // Initialize Azure AI Search clients
            _searchIndexClient = new SearchIndexClient(serviceEndpoint, credential);
            _searchClient = new SearchClient(serviceEndpoint, indexName, credential);
        }

        // Part 1: Create vector index if it doesn't already exist
        public async Task EnsureIndexExistsAsync()
        {
            var indexName = _configuration["AzureSearch:IndexName"]!;
            // Check whether the index already exists
            try
            {
                await _searchIndexClient.GetIndexAsync(indexName);
                return;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                // Index doesn't exist; create it below
            }
            var fields = new SearchField[] {
                new SimpleField("id", SearchFieldDataType.String) {IsKey = true},
                new SimpleField("docName", SearchFieldDataType.String){IsFilterable = true},
                new SearchableField("content"),
                new VectorSearchField( "contentVector",1536, "my-vector-profile")};

            var algorithmConfig = new HnswAlgorithmConfiguration("my-hnsw-config");
            var vectorSearch = new VectorSearch();
            vectorSearch.Algorithms.Add(algorithmConfig);
            vectorSearch.Profiles.Add(new VectorSearchProfile("my-vector-profile","my-hnsw-config"));
            var index = new SearchIndex(indexName, fields) { VectorSearch = vectorSearch};
            await _searchIndexClient.CreateOrUpdateIndexAsync(index);
        }


        // Part 2: Chunk, embed, and store documents
        public async Task<int> IngestDocumentAsync(string docName, string content)
        {
            await EnsureIndexExistsAsync();
            var chunks = ChunkText(content, chunkSize);

            // Use Azure OpenAI embedding deployment
            var embeddingDeployment = _configuration["AzureOpenAI:EmbeddingDeployment"]?? throw new InvalidOperationException("Azure OpenAI embedding deployment is missing.");
            var embClient = _azureOpenAIClient.GetEmbeddingClient(embeddingDeployment);
            var docs = new List<SearchDocument>();
            var safeName = Regex.Replace(docName, @"[^A-Za-z0-9_\-=]", "_");
            for (int i = 0; i < chunks.Count; i++)
            {
                // Generate embeddings using Azure OpenAI
                var embedding =await embClient.GenerateEmbeddingAsync(chunks[i]);
                var vector =embedding.Value.ToFloats().ToArray();
                docs.Add(new SearchDocument
                {
                    ["id"] = $"{safeName}-chunk-{i}",
                    ["docName"] = docName,
                    ["content"] = chunks[i],
                    ["contentVector"] = vector
                });
            }
            // Upload document chunks
            await _searchClient.UploadDocumentsAsync(docs,new IndexDocumentsOptions{ThrowOnAnyError = true});
            return chunks.Count;
        }

        private static List<string> ChunkText(string text, int size)
        {
            var chunks = new List<string>();
            var words = text.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i += size - 50)
                chunks.Add(string.Join(" ", words.Skip(i).Take(size)));
            return chunks;
        }
        // Part 4: Search relevant chunks and generate an answer
        public async Task<(string Answer, string[] Sources)> AskAsync(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                throw new ArgumentException("Question cannot be empty.");
            }

            var embeddingDeployment =_configuration["AzureOpenAI:EmbeddingDeployment"]?? throw new InvalidOperationException("Azure OpenAI embedding deployment is missing.");

            // Generate query embedding using Azure OpenAI
            var embClient =_azureOpenAIClient.GetEmbeddingClient(embeddingDeployment);

            var qEmbedding =await embClient.GenerateEmbeddingAsync(question);

            var vector =
                qEmbedding.Value.ToFloats().ToArray();

            // Vector similarity search
            var vQuery = new VectorizedQuery(vector)
            {
                KNearestNeighborsCount = 3,
                Fields = { "contentVector" }
            };

            var options = new SearchOptions
            {
                Size = 3
            };

            options.VectorSearch ??= new VectorSearchOptions();

            options.VectorSearch.Queries.Add(vQuery);

            var results =
                await _searchClient.SearchAsync<SearchDocument>(
                    options);

            var chunks = new List<string>();
            var sources = new List<string>();

            await foreach (var r in results.Value.GetResultsAsync())
            {
                if (r.Document.TryGetValue("content", out var c))
                {
                    chunks.Add(c?.ToString() ?? "");

                    var sourceName =
                        r.Document.TryGetValue("docName", out var name)
                        ? name?.ToString()
                        : "Unknown document";

                    sources.Add(sourceName ?? "Unknown document");
                }
            }

            // Build grounded prompt
            var context = string.Join("\n\n", chunks);

            var prompt = $"""
                Answer using ONLY the document context below.

                If the answer is not in the context, say:
                "I don't have enough information in the provided documents."

                Do not use outside knowledge.

                Context:
                {context}

                Question:
                {question}
                """;

            // Generate answer using Azure GPT-4.1-mini
            var deploymentName =
                _configuration["AzureOpenAI:DeploymentName"]
                ?? throw new InvalidOperationException(
                    "Azure OpenAI chat deployment is missing.");

            var chatClient =
                _azureOpenAIClient.GetChatClient(
                    deploymentName);

            var result =
                await chatClient.CompleteChatAsync(
                    [new UserChatMessage(prompt)]);

            var answer =
                result.Value.Content[0].Text;

            return (
                answer,
                sources.ToArray()
            );
        }
    }
}
