using AwesomeAssertions;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using NUnit.Framework;
using SupportAgent.Configuration;
using SupportAgent.EvaluationTests.TestSupport;
using SupportAgent.Tools;

namespace SupportAgent.EvaluationTests;

/// <summary>
/// Pillar 2: Tool-call accuracy.
///
/// The real model is wrapped in <see cref="RecordingChatClient"/> so every
/// request and response is captured. The assertions are deterministic even
/// though the model is not: we inspect the function name, the exact orderId
/// argument, and the real tool result.
///
/// Whether the final answer reflects the tool output is a semantic question,
/// so it is scored by the LLM judge against the tool output, not by requiring a
/// particular English word such as "Delivered".
/// </summary>
[TestFixture]
[Category("LlmEval")]
public sealed class ToolCallEvalTests
{
    [Test]
    public async Task OrderStatusQuestion_InvokesGetOrderStatus_WithExactOrderId()
    {
        var settings = LlmEvaluationEnvironment.GetSettingsOrIgnore();
        using var recordingClient = new RecordingChatClient(
            LlmClientFactory.CreateChatClient(settings));
        var agent = LlmEvaluationEnvironment.CreateAgent(recordingClient);

        const string question = "Where is my order ORD-1002?";
        var response = await agent.RunAsync(question);

        TestContext.Out.WriteLine($"Question: {question}");
        TestContext.Out.WriteLine($"Answer: {response.Text}");

        var orderCalls = recordingClient.FunctionCalls
            .Where(call => call.Name == nameof(SupportTools.GetOrderStatus))
            .ToList();

        orderCalls
            .Should()
            .NotBeEmpty("the model must call GetOrderStatus for an order-status question");

        var actualOrderIds = string.Join(
            ", ",
            orderCalls.Select(call =>
                EvaluationAssertions.NormalizeText(
                    RecordingChatClient.GetArgument(call, "orderId") ?? "<missing>")));

        orderCalls
            .All(call =>
                EvaluationAssertions.NormalizeText(
                    RecordingChatClient.GetArgument(call, "orderId") ?? string.Empty) == "ORD-1002")
            .Should()
            .BeTrue(
                $"GetOrderStatus must receive the exact orderId 'ORD-1002'. Actual: {actualOrderIds}");

        var toolOutputs = GetToolOutputs(recordingClient);
        toolOutputs
            .Any(text =>
                text.Contains("ORD-1002", StringComparison.OrdinalIgnoreCase) &&
                text.Contains("Delivered", StringComparison.OrdinalIgnoreCase))
            .Should()
            .BeTrue("the real GetOrderStatus tool must execute and return the order status");

        await AssertFinalAnswerReflectsToolOutputsAsync(
            settings,
            question,
            response,
            toolOutputs);
    }

    [Test]
    public async Task RefundQuestion_InvokesCheckRefundEligibility_WithExactOrderId()
    {
        var settings = LlmEvaluationEnvironment.GetSettingsOrIgnore();
        using var recordingClient = new RecordingChatClient(
            LlmClientFactory.CreateChatClient(settings));
        var agent = LlmEvaluationEnvironment.CreateAgent(recordingClient);

        const string question = "Can I get a refund for order ORD-1003?";
        var response = await agent.RunAsync(question);

        TestContext.Out.WriteLine($"Question: {question}");
        TestContext.Out.WriteLine($"Answer: {response.Text}");

        var refundCalls = recordingClient.FunctionCalls
            .Where(call => call.Name == nameof(SupportTools.CheckRefundEligibility))
            .ToList();

        refundCalls
            .Should()
            .NotBeEmpty("the model must call CheckRefundEligibility for a refund question");

        var actualOrderIds = string.Join(
            ", ",
            refundCalls.Select(call =>
                EvaluationAssertions.NormalizeText(
                    RecordingChatClient.GetArgument(call, "orderId") ?? "<missing>")));

        refundCalls
            .All(call =>
                EvaluationAssertions.NormalizeText(
                    RecordingChatClient.GetArgument(call, "orderId") ?? string.Empty) == "ORD-1003")
            .Should()
            .BeTrue(
                $"CheckRefundEligibility must receive the exact orderId 'ORD-1003'. Actual: {actualOrderIds}");

        var toolOutputs = GetToolOutputs(recordingClient);
        toolOutputs
            .Any(text =>
                text.Contains("Digital goods", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("non-refundable", StringComparison.OrdinalIgnoreCase))
            .Should()
            .BeTrue("the real CheckRefundEligibility tool must execute and return the digital-goods rule");

        await AssertFinalAnswerReflectsToolOutputsAsync(
            settings,
            question,
            response,
            toolOutputs);
    }

    private static async Task AssertFinalAnswerReflectsToolOutputsAsync(
        LlmClientSettings settings,
        string question,
        AgentResponse response,
        IReadOnlyList<string> toolOutputs)
    {
        var groundingContext = string.Join(Environment.NewLine, toolOutputs);

        TestContext.Out.WriteLine("Tool outputs:");
        foreach (var output in toolOutputs)
        {
            TestContext.Out.WriteLine($"- {output}");
        }

        using var judge = EvaluationJudge.Create(settings);
        var scores = await judge.ScoreAsync(
            question,
            EvaluationJudge.ToChatResponse(response),
            groundingContext);

        TestContext.Out.WriteLine(
            $"Final answer groundedness: {scores.Groundedness?.ToString("0.##") ?? "n/a"}/5. {scores.GroundednessReason}");
        TestContext.Out.WriteLine(
            $"Final answer relevance: {scores.Relevance?.ToString("0.##") ?? "n/a"}/5. {scores.RelevanceReason}");

        scores.Groundedness
            .Should()
            .NotBeNull("GroundednessEvaluator should return a numeric score");
        scores.Groundedness!.Value
            .Should()
            .BeGreaterThanOrEqualTo(
                EvaluationJudge.PassingScore,
                "the final answer must reflect the tool output");

        scores.Relevance
            .Should()
            .NotBeNull("RelevanceEvaluator should return a numeric score");
        scores.Relevance!.Value
            .Should()
            .BeGreaterThanOrEqualTo(
                EvaluationJudge.PassingScore,
                "the final answer must answer the user's question");
    }

    private static IReadOnlyList<string> GetToolOutputs(RecordingChatClient recordingClient) =>
        recordingClient.FunctionResults
            .Select(RecordingChatClient.GetResultText)
            .Where(text => text is not null)
            .Select(text => EvaluationAssertions.NormalizeText(text!))
            .ToList();
}
