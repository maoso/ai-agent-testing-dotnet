using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace SupportAgent.EvaluationTests.TestSupport;

/// <summary>
/// Decorates a real <see cref="IChatClient"/> and records every non-streaming
/// request and response. This lets tool-call tests inspect exactly which tool
/// names and arguments the real model requested, and what results the framework
/// sent back, without mocking the LLM itself.
/// </summary>
internal sealed class RecordingChatClient(IChatClient inner) : IChatClient
{
    private readonly List<RecordedChatCall> calls = [];

    public IReadOnlyList<RecordedChatCall> Calls => calls;

    /// <summary>
    /// All function calls requested by the model, across every agent round-trip.
    /// </summary>
    public IReadOnlyList<FunctionCallContent> FunctionCalls =>
        calls
            .SelectMany(call => call.Response.Messages)
            .SelectMany(message => message.Contents)
            .OfType<FunctionCallContent>()
            .ToList();

    /// <summary>
    /// All tool results sent back to the model by the Agent Framework.
    /// </summary>
    public IReadOnlyList<FunctionResultContent> FunctionResults =>
        calls
            .SelectMany(call => call.Messages)
            .SelectMany(message => message.Contents)
            .OfType<FunctionResultContent>()
            .ToList();

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var requestMessages = messages.ToList();
        var response = await inner.GetResponseAsync(requestMessages, options, cancellationToken);
        calls.Add(new RecordedChatCall(requestMessages, options, response));
        return response;
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestMessages = messages.ToList();
        var updates = new List<ChatResponseUpdate>();

        await foreach (var update in inner.GetStreamingResponseAsync(requestMessages, options, cancellationToken))
        {
            updates.Add(update);
            yield return update;
        }

        if (updates.Count > 0)
        {
            calls.Add(new RecordedChatCall(requestMessages, options, updates.ToChatResponse()));
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        inner.GetService(serviceType, serviceKey);

    public void Dispose() => inner.Dispose();

    /// <summary>
    /// Reads a string argument from a recorded function call. Providers may
    /// surface arguments as strings or as JSON elements, so both are supported.
    /// </summary>
    public static string? GetArgument(FunctionCallContent call, string name)
    {
        if (call.Arguments is null ||
            !call.Arguments.TryGetValue(name, out var value) ||
            value is null)
        {
            return null;
        }

        return value switch
        {
            string text => text,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
            JsonElement element => element.ToString(),
            _ => value.ToString()
        };
    }

    /// <summary>
    /// Converts a recorded tool result to text.
    /// </summary>
    public static string? GetResultText(FunctionResultContent result) =>
        result.Result switch
        {
            null => null,
            string text => text,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
            _ => result.Result.ToString()
        };
}

internal sealed record RecordedChatCall(
    IReadOnlyList<ChatMessage> Messages,
    ChatOptions? Options,
    ChatResponse Response);
