namespace VNKit
{
    /// <summary>One past line in the dialogue backlog. Plain data, nothing more - see
    /// docs/features/backlog-auto-skip.md.</summary>
    public struct VNBacklogEntry
    {
        public string nodeId;
        public string speaker;   // may be empty
        public string text;

        public VNBacklogEntry(string nodeId, string speaker, string text)
        {
            this.nodeId = nodeId;
            this.speaker = speaker;
            this.text = text;
        }
    }
}
