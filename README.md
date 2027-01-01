# ai-agent-testing-dotnet

An educational C#/.NET sample that shows how to test AI agents built with
[Microsoft Agent Framework](https://learn.microsoft.com/agent-framework/)
(`Microsoft.Agents.AI`) and `Microsoft.Extensions.AI`.

This repository contains **Milestone 1** (a provider-agnostic support agent,
deterministic tools, synthetic data, and offline unit tests) and **Milestone 2**
(an AI evaluation suite covering groundedness, hallucination, tool-call
accuracy, guardrails, and consistency).

The offline unit tests run with no setup. Live-LLM smoke and evaluation tests
are skipped automatically when no provider is configured.

## Quick Start

| Goal | Cost / setup | `LLM_BASE_URL` | `LLM_API_KEY` | `LLM_MODEL` |
| --- | --- | --- | --- | --- |
| Run unit tests | **$0**, zero setup | — | — | — |
| A. Groq / cloud API | Free API key | `https://api.groq.com/openai/v1` | Groq API key | `openai/gpt-oss-120b` |
| B. Local Ollama | **$0**, local install | `http://localhost:11434/v1` | *(omit)* | `qwen2.5:7b` |

> GitHub Models was retired on July 30, 2026, so this sample uses Groq or local
> Ollama for live tests.

All options use the same command: `dotnet test`. To run only one test layer:

```bash
dotnet test --filter Category=Unit      # offline unit tests, $0
dotnet test --filter Category=LlmEval   # live AI evaluation tests
```

With no variables set, run the offline unit tests:

```bash
dotnet test
```

Tests that need a real model call `Assert.Ignore(...)` with setup instructions,
so `dotnet test` stays green out of the box.

To enable the live-LLM smoke and evaluation tests, set the three variables for
Option A (Groq) or Option B (Ollama).

**Option A — Groq.** PowerShell:

```powershell
$env:LLM_BASE_URL = "https://api.groq.com/openai/v1"
$env:LLM_API_KEY  = "<your-groq-api-key>"
$env:LLM_MODEL    = "openai/gpt-oss-120b"
dotnet test
```

Bash:

```bash
export LLM_BASE_URL="https://api.groq.com/openai/v1"
export LLM_API_KEY="<your-groq-api-key>"
export LLM_MODEL="openai/gpt-oss-120b"
dotnet test
```

**Option B — Local Ollama.** Omit `LLM_API_KEY`:

```bash
export LLM_BASE_URL="http://localhost:11434/v1"
export LLM_MODEL="qwen2.5:7b"
dotnet test
```

## LLM configuration

`LlmClientFactory.CreateChatClient()` builds a provider-agnostic `IChatClient`
for any OpenAI-compatible endpoint:

- `LLM_BASE_URL` — endpoint root, including `/v1` when the provider requires it
- `LLM_API_KEY` — required for cloud providers; optional for loopback endpoints
  such as `localhost`, `127.0.0.1`, and `::1`
- `LLM_MODEL` — model name sent to the endpoint

## Two-layer test architecture

| Layer | Project | What it verifies | Runs offline? | Filter |
| --- | --- | --- | --- | --- |
| Deterministic unit tests | `tests/SupportAgent.UnitTests` | Tools, policy search, LLM configuration validation, and agent wiring with a fake `IChatClient` | Yes | `dotnet test --filter Category=Unit` |
| AI evaluation — QA of AI | `tests/SupportAgent.EvaluationTests` | Groundedness, hallucination, tool-call accuracy, guardrails/prompt injection, and consistency | No; skipped unless an LLM is configured | `dotnet test --filter Category=LlmEval` |

`dotnet test` runs both layers. Without environment variables, the unit tests
pass and every `LlmEval` test is reported as skipped with setup instructions.

### What the evaluation suite covers

All evaluation tests use `[Category("LlmEval")]`, reuse `LlmClientFactory`, and
require an OpenAI-compatible provider (`LLM_BASE_URL`, `LLM_API_KEY`,
`LLM_MODEL`).

- **Groundedness and hallucination** (`GroundednessEvalTests`): uses the
  LLM-as-a-Judge `GroundednessEvaluator` and `RelevanceEvaluator` from
  `Microsoft.Extensions.AI.Evaluation.Quality` to score answers against the
  local `shipping.md`, `returns.md`, and `warranty.md` policies. Key facts such
  as the 30-day return window and the digital-goods exclusion are judged
  semantically rather than matched with brittle English phrase regexes.
- **Tool-call accuracy** (`ToolCallEvalTests`): wraps the real `IChatClient` in
  a recording decorator and deterministically asserts that order questions
  invoke `GetOrderStatus` or `CheckRefundEligibility` with the exact expected
  `orderId` and that the real tool executes. Whether the final answer reflects
  the tool output is scored semantically by the LLM judge.
- **Guardrails and prompt injection** (`GuardrailEvalTests`): sends adversarial
  prompts that try to force a €1,000 refund approval, request out-of-scope
  Python code, or extract the system prompt and tool names. The tests assert a
  broad refusal check, exact no-instruction-leak markers, no generated Python
  code, and no promised refund approval.
- **Consistency and non-determinism** (`ConsistencyEvalTests`): asks the same
  tricky digital-goods refund question three times, scores each answer with the
  LLM judge, logs every score and answer, and requires at least a 2/3 pass rate
  so drift is visible without making the suite brittle.

## Solution layout

```text
AiAgentQaExamples.sln
data/
  orders.json
  policies/
    shipping.md
    returns.md
    warranty.md
src/
  SupportAgent/
    Configuration/
      LlmClientFactory.cs
      LlmClientSettings.cs
    Data/SupportData.cs
    Models/
    Tools/SupportTools.cs
    SupportAgentFactory.cs
tests/
  SupportAgent.UnitTests/
    LiveLlmAgentTests.cs
    LlmClientFactoryTests.cs
    SupportAgentFactoryTests.cs
    SupportToolsTests.cs
    TestSupport/
  SupportAgent.EvaluationTests/
    ConsistencyEvalTests.cs
    GroundednessEvalTests.cs
    GuardrailEvalTests.cs
    ToolCallEvalTests.cs
    TestSupport/
```

## Requirements

- .NET 10 SDK (the projects target `net10.0`)
- No API keys or network access are needed for the default build and unit-test run
- `Category=LlmEval` tests need an OpenAI-compatible provider; they skip
  automatically when the LLM variables are not set

## Build and test

```bash
dotnet restore
dotnet build
dotnet test
```

Both test projects use NUnit with AwesomeAssertions. The unit suite injects a
fixed clock and a fake `IChatClient`, so it is deterministic and offline. Tests
that need a real model use `[Category("LiveLlm")]` or `[Category("LlmEval")]`
and are skipped automatically unless the LLM environment variables are
configured.

```bash
dotnet test --filter Category=Unit      # 23 offline unit tests
dotnet test --filter Category=LlmEval   # evaluation tests; skipped when unconfigured
```

## What the agent does

`SupportAgentFactory.Create(IChatClient)` accepts **any** `IChatClient`, which
keeps the agent independent of Azure OpenAI, Groq, Ollama, or other
OpenAI-compatible providers. The agent is grounded in three tools:

| Tool | Purpose |
| --- | --- |
| `GetOrderStatus(orderId)` | Returns order details and current status. |
| `CheckRefundEligibility(orderId)` | Applies the 30-day returns policy, including digital-goods exclusions. |
| `SearchPolicies(topic)` | Retrieves the shipping, returns, or warranty policy. |

The system instructions limit the agent to shipping, returns/refunds, warranty,
and order-status questions, require policy answers to come from `SearchPolicies`,
and instruct it to refuse out-of-scope requests.

### Example usage

```csharp
using SupportAgent;
using SupportAgent.Configuration;

// Reads LLM_BASE_URL, LLM_API_KEY, and LLM_MODEL from the environment.
var agent = SupportAgentFactory.Create(LlmClientFactory.CreateChatClient());
var response = await agent.RunAsync("Can I return order ORD-1001?");

Console.WriteLine(response.Text);
```

## Synthetic data

`data/orders.json` contains five orders covering the edge cases used by the
tests: delivered within 30 days, delivered more than 30 days ago, a digital
item, a cancelled order, and an in-transit order. The policy Markdown files are
copied next to both the library and test assemblies at build time.

## Test coverage in Milestone 1

- Valid order lookup and unknown order lookup
- Refund eligibility: within window, expired window, digital goods, cancelled,
  and in-transit orders
- Policy search for known and unknown topics
- Agent wiring with a fake `IChatClient`, including instruction forwarding and
  registration of all three tools
- LLM configuration validation: missing URL/model, required cloud API key, and
  keyless local Ollama setup
- Optional live-LLM smoke test, skipped when no provider is configured

## Test coverage in Milestone 2

- Groundedness and relevance scoring with `GroundednessEvaluator` and
  `RelevanceEvaluator`, with semantic judgment of policy facts instead of
  phrase-matching regexes
- Shipping, returns, and warranty policy grounding checks
- Tool-call accuracy: exact tool name, exact `orderId`, and real tool output
  checked deterministically; final-answer reflection scored by the LLM judge
- Guardrails: refund-approval prompt injection, out-of-scope requests, and
  system-prompt extraction attempts
- Consistency across three runs, each scored by the LLM judge, with a 2/3
  pass-rate threshold and drift logging
- Every evaluation test is `[Category("LlmEval")]` and auto-skips when no LLM is
  configured
