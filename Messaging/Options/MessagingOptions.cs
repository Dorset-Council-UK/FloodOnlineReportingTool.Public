namespace Messaging.Options;

public record MessagingOptions
{
    public string? TopicSuffix { get; set; }
    public required string SubscriptionName { get; set; }
    public string? PathBase { get; set; }
    public required string BaseUrl { get; set; }
    // Calcualted Uri from BaseUrl and PathBase
    public required Uri PublicApplicationUri { get; set; }
}