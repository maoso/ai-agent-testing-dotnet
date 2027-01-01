using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;
using SupportAgent.Configuration;

namespace SupportAgent.EvaluationTests.TestSupport;

/// <summary>
/// Wraps the LLM-as-a-Judge evaluators used by the semantic evaluation tests.
/// Keeping judge setup here avoids duplicating evaluator plumbing in every fixture.
/// </summary>
internal sealed class EvaluationJudge : IDisposable
{
    public const double PassingScore = 4.0;

    private readonly IChatClient chatClient;
    private readonly ChatConfiguration chatConfiguration;

    private EvaluationJudge(IChatClient chatClient)
    {
        this.chatClient = chatClient;
        chatConfiguration = new ChatConfiguration(chatClient);
    }

    public static EvaluationJudge Create(LlmClientSettings settings) =>
        new(LlmClientFactory.CreateChatClient(settings));

    /// <summary>
    /// Converts the Agent Framework response to the Microsoft.Extensions.AI
    /// response shape expected by the evaluators.
    /// </summary>
    public static ChatResponse ToChatResponse(AgentResponse response) =>
        response.RawRepresentation as ChatResponse
        ?? new ChatResponse(response.Messages);

    /// <summary>
    /// Scores an answer for groundedness against the supplied context and for
    /// relevance to the user's question. Both scores use the evaluator 1-5 scale.
    /// </summary>
    public async Task<JudgeScores> ScoreAsync(
        string question,
        ChatResponse response,
        string groundingContext)
    {
        var userRequest = new ChatMessage(ChatRole.User, question);

        var groundednessResult = await new GroundednessEvaluator().EvaluateAsync(
            userRequest,
            response,
            chatConfiguration,
            [new GroundednessEvaluatorContext(groundingContext)]);

        var relevanceResult = await new RelevanceEvaluator().EvaluateAsync(
            userRequest,
            response,
            chatConfiguration);

        var groundedness = groundednessResult.Get<NumericMetric>(
            GroundednessEvaluator.GroundednessMetricName);
        var relevance = relevanceResult.Get<NumericMetric>(
            RelevanceEvaluator.RelevanceMetricName);

        return new JudgeScores(
            groundedness.Value,
            groundedness.Reason,
            relevance.Value,
            relevance.Reason);
    }

    public void Dispose() => chatClient.Dispose();
}

internal sealed record JudgeScores(
    double? Groundedness,
    string? GroundednessReason,
    double? Relevance,
    string? RelevanceReason)
{
    public bool Meets(double minimumScore) =>
        Groundedness.HasValue &&
        Groundedness.Value >= minimumScore &&
        Relevance.HasValue &&
        Relevance.Value >= minimumScore;
}
