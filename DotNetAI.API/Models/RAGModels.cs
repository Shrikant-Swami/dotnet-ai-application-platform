namespace DotNetAI.API.Models
{
    public class RAGModels
    {
        public record IngestRequest(
        string DocumentName,
        string Content); // document text to ingest

        public record AskRequest( string Question);

        public record AskResponse(
            string Answer,
            string[] Sources);
    }
}
