using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace SupportAgent.Configuration;

/// <summary>
/// Builds an <see cref="IChatClient"/> for any OpenAI-compatible endpoint.
/// Configure it with the environment variables below:
/// <list type="bullet">
///   <item><description><c>LLM_BASE_URL</c> — endpoint root.</description></item>
///   <item><description><c>LLM_API_KEY</c> — optional for local Ollama, required for cloud providers.</description></item>
///   <item><description><c>LLM_MODEL</c> — model name sent to the endpoint.</description></item>
/// </list>
/// </summary>
public static class LlmClientFactory
{
    public const string BaseUrlVariable = "LLM_BASE_URL";
    public const string ApiKeyVariable = "LLM_API_KEY";
    public const string ModelVariable = "LLM_MODEL";

    /// <summary>
    /// Reads the three LLM environment variables. Missing or whitespace values
    /// are normalized to <see langword="null"/>.
    /// </summary>
    public static LlmClientSettings ReadSettings() =>
        new(
            NullIfWhiteSpace(Environment.GetEnvironmentVariable(BaseUrlVariable)),
            NullIfWhiteSpace(Environment.GetEnvironmentVariable(ApiKeyVariable)),
            NullIfWhiteSpace(Environment.GetEnvironmentVariable(ModelVariable)));

    /// <summary>
    /// Creates a provider-agnostic chat client for the configured
    /// OpenAI-compatible endpoint.
    /// </summary>
    /// <param name="settings">
    /// Optional explicit settings. When omitted, <see cref="ReadSettings"/> is used.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The base URL or model is missing/invalid, or a cloud endpoint has no API key.
    /// </exception>
    public static IChatClient CreateChatClient(LlmClientSettings? settings = null)
    {
        settings ??= ReadSettings();

        var endpoint = settings.GetEndpoint();
        var model = settings.GetModel();

        if (string.IsNullOrWhiteSpace(settings.ApiKey) && !IsLocalEndpoint(endpoint))
        {
            throw new InvalidOperationException(
                $"{ApiKeyVariable} is required for non-local endpoints such as GitHub Models " +
                "and Groq. For local Ollama, omit it; for cloud providers, set it to your API key.");
        }

        // Ollama ignores the Authorization header, but the OpenAI SDK requires a
        // credential object. A placeholder keeps local, keyless endpoints working.
        var credential = new ApiKeyCredential(
            string.IsNullOrWhiteSpace(settings.ApiKey) ? "not-required" : settings.ApiKey);

        var openAiClient = new OpenAIClient(
            credential,
            new OpenAIClientOptions { Endpoint = endpoint });

        return openAiClient.GetChatClient(model).AsIChatClient();
    }

    private static bool IsLocalEndpoint(Uri endpoint) =>
        endpoint.IsLoopback ||
        string.Equals(endpoint.Host, "localhost", StringComparison.OrdinalIgnoreCase);

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
