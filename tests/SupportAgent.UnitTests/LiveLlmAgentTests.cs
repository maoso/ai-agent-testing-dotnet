using AwesomeAssertions;
using NUnit.Framework;
using SupportAgent.Configuration;
using SupportAgent.Data;
using SupportAgent.Tools;
using SupportAgent.UnitTests.TestSupport;

namespace SupportAgent.UnitTests;

/// <summary>
/// Optional smoke tests that call a real OpenAI-compatible endpoint. When no LLM
/// is configured, every test here is ignored with setup instructions, so a fresh
/// clone can run <c>dotnet test</c> without keys or network access.
/// </summary>
[TestFixture]
[Category("LiveLlm")]
public sealed class LiveLlmAgentTests
{
    [Test]
    public async Task SupportAgent_AnswersShippingQuestion_WithConfiguredLlm()
    {
        var settings = LlmTestConfiguration.GetSettingsOrIgnore();

        using var chatClient = LlmClientFactory.CreateChatClient(settings);
        var agent = SupportAgentFactory.Create(
            chatClient,
            new SupportTools(
                SupportData.Load(),
                new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero))));

        var response = await agent.RunAsync("How long does standard shipping take?");

        response.Text.Should().NotBeNullOrWhiteSpace();
    }
}
