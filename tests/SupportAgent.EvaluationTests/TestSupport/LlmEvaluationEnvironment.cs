using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using NUnit.Framework;
using SupportAgent.Configuration;
using SupportAgent.Data;
using SupportAgent.Tools;

namespace SupportAgent.EvaluationTests.TestSupport;

/// <summary>
/// Shared setup for the evaluation suite. Every evaluation test calls
/// <see cref="GetSettingsOrIgnore"/> first, so a fresh clone with no LLM
/// configured reports the tests as skipped with clear instructions instead of
/// failing.
/// </summary>
internal static class LlmEvaluationEnvironment
{
    /// <summary>
    /// Fixed clock used by the synthetic dataset. It keeps refund-eligibility
    /// results stable regardless of the day the evaluation suite runs.
    /// </summary>
    public static readonly DateTimeOffset FixedNow =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    public static LlmClientSettings GetSettingsOrIgnore()
    {
        var settings = LlmClientFactory.ReadSettings();

        if (!settings.IsConfigured)
        {
            Assert.Ignore(
                """
                LLM evaluation test skipped because LLM_BASE_URL and/or LLM_MODEL are not set.

                To run the evaluation suite, configure an OpenAI-compatible endpoint:
                  LLM_BASE_URL   Groq:    https://api.groq.com/openai/v1
                                 Ollama:  http://localhost:11434/v1
                  LLM_API_KEY    Required for Groq; omit for local Ollama.
                  LLM_MODEL      openai/gpt-oss-120b or qwen2.5:7b

                Then run:
                  dotnet test --filter Category=LlmEval

                See README.md > Quick Start for full setup instructions.
                """);
        }

        return settings;
    }

    public static SupportTools CreateTools() =>
        new(SupportData.Load(), new FixedTimeProvider(FixedNow));

    public static AIAgent CreateAgent(IChatClient chatClient, SupportTools? tools = null) =>
        SupportAgentFactory.Create(chatClient, tools ?? CreateTools());

    public static string LoadPolicyText(string policyKey) =>
        SupportData.Load().Policies[policyKey].Content;
}
