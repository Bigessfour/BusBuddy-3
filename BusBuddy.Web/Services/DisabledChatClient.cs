using Microsoft.Extensions.AI;

namespace BusBuddy.Web.Services;

/// <summary>AI is off by default for Phase 1; requests fail closed.</summary>
public sealed class DisabledChatClient : IChatClient
{
    public ChatClientMetadata Metadata { get; } = new("busbuddy-disabled");

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The BusBuddy AI assistant is disabled.");

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The BusBuddy AI assistant is disabled.");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}