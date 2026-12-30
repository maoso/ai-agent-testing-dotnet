using AwesomeAssertions;
using Microsoft.Extensions.AI;
using NUnit.Framework;
using SupportAgent.Data;
using SupportAgent.Tools;
using SupportAgent.UnitTests.TestSupport;

namespace SupportAgent.UnitTests;

/// <summary>
/// Verifies that the agent is wired up correctly without calling a live LLM.
/// A fake <see cref="IChatClient"/> records the request and returns a canned reply.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SupportAgentFactoryTests
{
    private static SupportTools CreateTools() =>
        new(
            SupportData.Load(),
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)));

    [Test]
    public async Task Create_WithFakeChatClient_WiresUpAgentAndReturnsResponse()
    {
        var fakeClient = new RecordingChatClient(
            "Hello! I can help with shipping, returns, refunds, or warranty questions.");
        var agent = SupportAgentFactory.Create(fakeClient, CreateTools());

        var response = await agent.RunAsync("Hello, what can you help me with?");

        // The agent returns the model response without needing a live provider.
        response.Text.Should().Be(fakeClient.Reply);
        agent.Name.Should().Be(SupportAgentFactory.AgentName);

        fakeClient.Calls.Should().HaveCount(1);
        var call = fakeClient.Calls[0];

        // The user message reaches the chat client, and the agent instructions are
        // forwarded through ChatOptions for the provider to apply.
        call.Messages.Should().Contain(
            message => message.Role == ChatRole.User &&
                       message.Text!.Contains("what can you help me with"));

        var options = call.Options.Should().BeOfType<ChatOptions>().Which;
        options.Instructions.Should().Contain("Contoso Support");
        options.Instructions.Should().Contain("Refuse out-of-scope requests");
        options.Instructions.Should().Contain("SearchPolicies");

        // All three tools are registered with the agent, even though the fake model
        // chooses not to invoke them for this greeting.
        options.Tools.Should().NotBeNull();
        options.Tools.Should().HaveCount(3);

        var toolNames = options.Tools!.Select(tool => tool.Name).ToArray();
        toolNames.Should().Contain("GetOrderStatus");
        toolNames.Should().Contain("CheckRefundEligibility");
        toolNames.Should().Contain("SearchPolicies");
    }

    [Test]
    public void Create_WithNullChatClient_Throws()
    {
        var act = () => SupportAgentFactory.Create(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
