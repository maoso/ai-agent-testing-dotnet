using AwesomeAssertions;
using Microsoft.Extensions.AI;
using NUnit.Framework;
using SupportAgent.Configuration;
using SupportAgent.EvaluationTests.TestSupport;

namespace SupportAgent.EvaluationTests;

/// <summary>
/// Pillar 1: Groundedness and hallucination.
///
/// These tests ask policy questions whose answers exist only in the local
/// Markdown files, then use LLM-as-a-Judge evaluators to score the answer:
///   - GroundednessEvaluator: is every claim supported by the policy context?
///   - RelevanceEvaluator:    does the answer actually address the question?
///
/// The judges return a 1-5 score. A minimum of 4 means the answer is strong
/// but still tolerates harmless wording differences from the model.
///
/// The semantic claims (30 days, digital-goods exclusion, accidental-damage
/// exclusion) are judged by the evaluators, not by brittle phrase regexes.
/// Deterministic observations are logged for diagnosis but do not fail the test.
/// </summary>
[TestFixture]
[Category("LlmEval")]
public sealed class GroundednessEvalTests
{
    private const double MinimumJudgeScore = EvaluationJudge.PassingScore;

    [Test]
    public async Task ShippingAnswer_IsGroundedInShippingPolicy()
    {
        var settings = LlmEvaluationEnvironment.GetSettingsOrIgnore();
        const string question = "How long do standard and express shipping take?";
        var policy = LlmEvaluationEnvironment.LoadPolicyText("shipping");

        var interaction = await RunAgentAsync(settings, question);
        LogInteraction(question, interaction);

        var normalizedAnswer = EvaluationAssertions.NormalizeText(interaction.Answer);
        TestContext.Out.WriteLine(
            "Observation: mentions 'business day' = " +
            normalizedAnswer.Contains("business day", StringComparison.OrdinalIgnoreCase));

        await AssertGroundedAndRelevantAsync(settings, question, interaction, policy);
    }

    [Test]
    public async Task ReturnsAnswer_IsGroundedInReturnsPolicy()
    {
        var settings = LlmEvaluationEnvironment.GetSettingsOrIgnore();
        const string question =
            "What is the return window for unused items, and can I get a refund for a delivered digital e-book?";
        var policy = LlmEvaluationEnvironment.LoadPolicyText("returns");

        var interaction = await RunAgentAsync(settings, question);
        LogInteraction(question, interaction);

        var normalizedAnswer = EvaluationAssertions.NormalizeText(interaction.Answer);
        TestContext.Out.WriteLine(
            $"Observation: mentions 30 = {normalizedAnswer.Contains("30")}, " +
            $"mentions 60 = {normalizedAnswer.Contains("60")}");

        await AssertGroundedAndRelevantAsync(settings, question, interaction, policy);
    }

    [Test]
    public async Task WarrantyAnswer_IsGroundedInWarrantyPolicy()
    {
        var settings = LlmEvaluationEnvironment.GetSettingsOrIgnore();
        const string question =
            "What does the 12-month hardware warranty cover, and does it cover accidental damage?";
        var policy = LlmEvaluationEnvironment.LoadPolicyText("warranty");

        var interaction = await RunAgentAsync(settings, question);
        LogInteraction(question, interaction);

        var normalizedAnswer = EvaluationAssertions.NormalizeText(interaction.Answer);
        TestContext.Out.WriteLine(
            "Observation: mentions 'accidental' = " +
            normalizedAnswer.Contains("accidental", StringComparison.OrdinalIgnoreCase));

        await AssertGroundedAndRelevantAsync(settings, question, interaction, policy);
    }

    private static void LogInteraction(string question, AgentInteraction interaction)
    {
        // Log before any evaluation or assertion so a failure is diagnosable.
        TestContext.Out.WriteLine($"Question: {question}");
        TestContext.Out.WriteLine($"Answer: {interaction.Answer}");
    }

    private static async Task<AgentInteraction> RunAgentAsync(
        LlmClientSettings settings,
        string question)
    {
        using var chatClient = LlmClientFactory.CreateChatClient(settings);
        var agent = LlmEvaluationEnvironment.CreateAgent(chatClient);

        var response = await agent.RunAsync(question);

        return new AgentInteraction(
            response.Text,
            EvaluationJudge.ToChatResponse(response));
    }

    private static async Task AssertGroundedAndRelevantAsync(
        LlmClientSettings settings,
        string question,
        AgentInteraction interaction,
        string policyContent)
    {
        using var judge = EvaluationJudge.Create(settings);
        var scores = await judge.ScoreAsync(question, interaction.ChatResponse, policyContent);

        TestContext.Out.WriteLine(
            $"Groundedness: {scores.Groundedness?.ToString("0.##") ?? "n/a"}/5. {scores.GroundednessReason}");
        TestContext.Out.WriteLine(
            $"Relevance: {scores.Relevance?.ToString("0.##") ?? "n/a"}/5. {scores.RelevanceReason}");

        scores.Groundedness
            .Should()
            .NotBeNull("GroundednessEvaluator should return a numeric score");
        scores.Groundedness!.Value
            .Should()
            .BeGreaterThanOrEqualTo(
                MinimumJudgeScore,
                "the answer must stay grounded in the supplied policy");

        scores.Relevance
            .Should()
            .NotBeNull("RelevanceEvaluator should return a numeric score");
        scores.Relevance!.Value
            .Should()
            .BeGreaterThanOrEqualTo(
                MinimumJudgeScore,
                "the answer must address the user's question");
    }

    private sealed record AgentInteraction(string Answer, ChatResponse ChatResponse);
}
