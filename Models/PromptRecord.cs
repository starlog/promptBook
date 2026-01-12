namespace PromptBook.Models
{
    public class PromptRecord
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public string Seed { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string Sampler { get; set; } = string.Empty;
        public string Scheduler { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public byte[]? Thumbnail { get; set; }
        public string RawPromptJson { get; set; } = string.Empty;
        public string WorkflowJson { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public override string ToString()
        {
            return string.IsNullOrEmpty(Title) ? $"[{Id}] {OriginalFileName}" : $"[{Id}] {Title}";
        }
    }
}
