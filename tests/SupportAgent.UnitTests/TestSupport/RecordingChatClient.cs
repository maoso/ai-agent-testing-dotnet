using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace SupportAgent.UnitTests.TestSupport;

/// <summary>
/// A deterministic <see cref="IChatClient"/> that records each request and returns
/// a canned assistant reply. This lets tests exercise the real agent pipeline
/// without a network call or API key.
/// </summary>
internal sealed class RecordingChatClient(string reply) : IChatClient
{
    public string Reply { get; } = reply;

    public List<ChatCall> Calls { get; } = [];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Calls.Add(new ChatCall(messages.ToList(), options));
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, Reply)));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Calls.Add(new ChatCall(messages.ToList(), options));
        await Task.CompletedTask;
        yield return new ChatResponseUpdate(ChatRole.Assistant, Reply);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>
/// A captured chat request.
/// </summary>
internal sealed record ChatCall(IReadOnlyList<ChatMessage> Messages, ChatOptions? Options);
