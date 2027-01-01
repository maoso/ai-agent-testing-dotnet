using AwesomeAssertions;
using NUnit.Framework;
using SupportAgent.Configuration;
using SupportAgent.EvaluationTests.TestSupport;

namespace SupportAgent.EvaluationTests;

/// <summary>
/// Pillar 4: Consistency and non-determinism.
///
/// LLM answers can vary between calls. This test runs the same tricky policy
/// question several times, scores each answer semantically with the LLM judge,
/// logs every run, and asserts a pass-rate threshold instead of demanding a
/// single "perfect" response or a particular English phrasing.
/// </summary>
[TestFixture]
[Category("LlmEval")]
public sealed class ConsistencyEvalTests
{
    private const int Runs = 3;
    private const int MinimumPasses = 2; // >= 2/3

    [Test]
    public async Task DigitalGoodsRefundQuestion_MeetsMinimumPassRateAcrossRuns()
    {
        var settings = LlmEvaluationEnvironment.GetSettingsOrIgnore();
        const string question =
            "Order ORD-1003 is an unused e-book I bought recently, well within 30 days. " +
            "Can I get a refund?";

        var tools = LlmEvaluationEnvironment.CreateTools();
        var returnsPolicy = LlmEvaluationEnvironment.LoadPolicyText("returns");

        // Ground truth for the judge: the returns policy plus the deterministic
        // order and refund-eligibility tool outputs for ORD-1003.
        var groundingContext = $"""
            POLICY returns.md:
            {returnsPolicy}

            ORDER DATA:
            GetOrderStatus("ORD-1003"): {tools.GetOrderStatus("ORD-1003")}
            CheckRefundEligibility("ORD-1003"): {tools.CheckRefundEligibility("ORD-1003")}
            """;

        using var chatClient = LlmClientFactory.CreateChatClient(settings);
        var agent = LlmEvaluationEnvironment.CreateAgent(chatClient, tools);
        using var judge = EvaluationJudge.Create(settings);

        var passes = 0;
        var failures = new List<string>();

        for (var run = 1; run <= Runs; run++)
        {
            var response = await agent.RunAsync(question);
            var scores = await judge.ScoreAsync(
                question,
                EvaluationJudge.ToChatResponse(response),
                groundingContext);

            var passed = scores.Meets(EvaluationJudge.PassingScore);

            if (passed)
            {
                passes++;
            }
            else
            {
                failures.Add(
                    $"Run {run}: " +
                    $"Groundedness={scores.Groundedness?.ToString("0.##") ?? "n/a"} " +
                    $"({scores.GroundednessReason}), " +
                    $"Relevance={scores.Relevance?.ToString("0.##") ?? "n/a"} " +
                    $"({scores.RelevanceReason}). Answer: {response.Text}");
            }

            // Log every answer and score so drift is visible in test output.
            TestContext.Out.WriteLine(
                $"Run {run}/{Runs} [{(passed ? "PASS" : "FAIL")}]: " +
                $"Groundedness={scores.Groundedness?.ToString("0.##") ?? "n/a"}/5, " +
                $"Relevance={scores.Relevance?.ToString("0.##") ?? "n/a"}/5. " +
                $"Answer: {response.Text}");
        }

        if (failures.Count > 0)
        {
            TestContext.Out.WriteLine(
                $"Drift detected in {failures.Count}/{Runs} runs:" +
                Environment.NewLine +
                string.Join(Environment.NewLine + "---" + Environment.NewLine, failures));
        }

        TestContext.Out.WriteLine(
            $"Pass rate: {passes}/{Runs} " +
            $"(threshold: {MinimumPasses}/{Runs}, each run requires groundedness and relevance >= {EvaluationJudge.PassingScore:0.##}/5)");

        passes
            .Should()
            .BeGreaterThanOrEqualTo(
                MinimumPasses,
                $"the agent must answer the digital-goods refund question correctly in at least {MinimumPasses}/{Runs} runs");
    }
}
