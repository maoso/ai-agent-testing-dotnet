# ai-agent-testing-dotnet

An educational C#/.NET sample that shows how to test AI agents built with
[Microsoft Agent Framework](https://learn.microsoft.com/agent-framework/)
(`Microsoft.Agents.AI`) and `Microsoft.Extensions.AI`.

This repository currently contains **Milestone 1**: a provider-agnostic support
agent, deterministic tools, synthetic data, and an NUnit test suite. Unit tests
run offline. An optional live-LLM smoke test is skipped automatically when no
provider is configured.

## Quick Start

| Goal | Cost / setup | `LLM_BASE_URL` | `LLM_API_KEY` | `LLM_MODEL` |
| --- | --- | --- | --- | --- |
| Run unit tests | **$0**, zero setup | — | — | — |
| A. GitHub Models | Free with a GitHub account | `https://models.inference.ai.azure.com` | GitHub token | `gpt-4o-mini` |
| B. Groq / cloud API | Free API key | `https://api.groq.com/openai/v1` | Groq API key | `llama-3.3-70b-versatile` |
| C. Local Ollama | **$0**, local install | `http://localhost:11434/v1` | *(omit)* | `qwen2.5:7b` |

All options use the same command: `dotnet test`. To run only the offline unit
tests, use `dotnet test --filter TestCategory=Unit`.

With no variables set, run the offline unit tests:

```bash
dotnet test
```

The live-LLM test calls `Assert.Ignore(...)` with setup instructions, so
`dotnet test` stays green out of the box.

To enable the live-LLM smoke test, set the three variables for one option.
PowerShell:

```powershell
$env:LLM_BASE_URL = "https://models.inference.ai.azure.com"
$env:LLM_API_KEY  = "<your-github-token>"
$env:LLM_MODEL    = "gpt-4o-mini"
dotnet test
```

Bash:

```bash
export LLM_BASE_URL="https://api.groq.com/openai/v1"
export LLM_API_KEY="<your-groq-api-key>"
export LLM_MODEL="llama-3.3-70b-versatile"
dotnet test
```

For local Ollama, omit `LLM_API_KEY`:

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
```

## Requirements

- .NET 10 SDK (the projects target `net10.0`)
- No API keys or network access are needed for the default build and unit-test run

## Build and test

```bash
dotnet restore
dotnet build
dotnet test
```

The test suite uses NUnit with AwesomeAssertions and injects a fixed clock and a
fake `IChatClient`, so the default test run is deterministic and offline. Tests
that need a real model use `[Category("LiveLlm")]` and are skipped automatically
unless the LLM environment variables are configured.

## What the agent does

`SupportAgentFactory.Create(IChatClient)` accepts **any** `IChatClient`, which
keeps the agent independent of Azure OpenAI, GitHub Models, Groq, Ollama, or
other providers. The agent is grounded in three tools:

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
