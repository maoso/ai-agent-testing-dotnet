namespace SupportAgent.Configuration;

/// <summary>
/// Configuration for an OpenAI-compatible chat endpoint.
/// Values are typically read from environment variables by
/// <see cref="LlmClientFactory.ReadSettings"/>.
/// </summary>
/// <param name="BaseUrl">The endpoint root, for example <c>https://api.groq.com/openai/v1</c>.</param>
/// <param name="ApiKey">The API key. Optional for local endpoints such as Ollama.</param>
/// <param name="Model">The model name to send to the endpoint.</param>
public sealed record LlmClientSettings(string? BaseUrl, string? ApiKey, string? Model)
{
    /// <summary>
    /// Gets a value indicating whether the minimum required values (base URL and
    /// model) are present. The API key is optional for local endpoints.
    /// </summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(Model);

    /// <summary>
    /// Validates and returns the configured endpoint as an absolute HTTP(S) URI.
    /// </summary>
    /// <exception cref="InvalidOperationException">The base URL is missing or invalid.</exception>
    public Uri GetEndpoint()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            throw new InvalidOperationException(
                $"{LlmClientFactory.BaseUrlVariable} is not set. Set it to an " +
                "OpenAI-compatible endpoint such as https://models.inference.ai.azure.com, " +
                "https://api.groq.com/openai/v1, or http://localhost:11434/v1.");
        }

        if (!Uri.TryCreate(BaseUrl.Trim(), UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                $"{LlmClientFactory.BaseUrlVariable} must be an absolute HTTP or HTTPS URL, " +
                $"but was '{BaseUrl}'.");
        }

        return endpoint;
    }

    /// <summary>
    /// Validates and returns the configured model name.
    /// </summary>
    /// <exception cref="InvalidOperationException">The model is missing.</exception>
    public string GetModel()
    {
        if (string.IsNullOrWhiteSpace(Model))
        {
            throw new InvalidOperationException(
                $"{LlmClientFactory.ModelVariable} is not set. Set it to a model name such as " +
                "gpt-4o-mini, llama-3.3-70b-versatile, or qwen2.5:7b.");
        }

        return Model.Trim();
    }
}
