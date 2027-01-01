using AwesomeAssertions;
using NUnit.Framework;
using SupportAgent.Configuration;

namespace SupportAgent.UnitTests;

/// <summary>
/// Unit tests for LLM configuration parsing and validation. These tests never
/// read or mutate process environment variables, so they are deterministic.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class LlmClientFactoryTests
{
    [Test]
    public void Settings_WithBaseUrlAndModel_AreConfigured()
    {
        var settings = new LlmClientSettings("http://localhost:11434/v1", null, "qwen2.5:7b");

        settings.IsConfigured.Should().BeTrue();
    }

    [Test]
    public void Settings_WithMissingModel_AreNotConfigured()
    {
        var settings = new LlmClientSettings("https://api.groq.com/openai/v1", "key", null);

        settings.IsConfigured.Should().BeFalse();
    }

    [Test]
    public void GetEndpoint_WithMissingBaseUrl_ThrowsClearError()
    {
        var settings = new LlmClientSettings(null, null, "openai/gpt-oss-120b");

        Action act = () => settings.GetEndpoint();

        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*LLM_BASE_URL*");
    }

    [Test]
    public void GetModel_WithMissingModel_ThrowsClearError()
    {
        var settings = new LlmClientSettings("https://api.groq.com/openai/v1", "key", null);

        Action act = () => settings.GetModel();

        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*LLM_MODEL*");
    }

    [Test]
    public void CreateChatClient_WithCloudEndpointAndNoApiKey_Throws()
    {
        var settings = new LlmClientSettings(
            "https://api.groq.com/openai/v1",
            null,
            "openai/gpt-oss-120b");

        Action act = () => LlmClientFactory.CreateChatClient(settings);

        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*LLM_API_KEY*");
    }

    [Test]
    public void CreateChatClient_WithLocalEndpointAndNoApiKey_CreatesClient()
    {
        var settings = new LlmClientSettings(
            "http://localhost:11434/v1",
            null,
            "qwen2.5:7b");

        using var client = LlmClientFactory.CreateChatClient(settings);

        client.Should().NotBeNull();
    }
}
