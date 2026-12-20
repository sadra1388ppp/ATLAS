namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class InboxMessage
{
    public string ConsumerName { get; set; } = string.Empty;
    public string MessageId { get; set; } = string.Empty;
    public DateTime ProcessedAtUtc { get; set; }
}
