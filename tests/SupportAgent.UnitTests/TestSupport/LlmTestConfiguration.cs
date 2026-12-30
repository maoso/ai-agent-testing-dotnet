using NUnit.Framework;
using SupportAgent.Configuration;

namespace SupportAgent.UnitTests.TestSupport;

/// <summary>
/// Helpers for tests that need a real LLM. When the LLM environment variables are
/// missing, the test is marked as ignored with setup instructions instead of
/// failing, so the default test run stays green for a fresh clone.
/// </summary>
internal static class LlmTestConfiguration
{
    /// <summary>
    /// Returns the configured LLM settings, or calls <see cref="Assert.Ignore(string)"/>
    /// with setup instructions when <c>LLM_BASE_URL</c> or <c>LLM_MODEL</c> is missing.
    /// </summary>
    public static LlmClientSettings GetSettingsOrIgnore()
    {
        var settings = LlmClientFactory.ReadSettings();

        if (!settings.IsConfigured)
        {
            Assert.Ignore(
                """
                Live LLM test skipped because LLM_BASE_URL and/or LLM_MODEL are not set.

                To run live LLM tests, configure an OpenAI-compatible endpoint:
                  LLM_BASE_URL   GitHub Models: https://models.inference.ai.azure.com
                                 Groq:          https://api.groq.com/openai/v1
                                 Ollama:        http://localhost:11434/v1
                  LLM_API_KEY    Required for GitHub Models and Groq; omit for local Ollama.
                  LLM_MODEL      gpt-4o-mini, llama-3.3-70b-versatile, or qwen2.5:7b

                See README.md > Quick Start for full setup instructions.
                """);
        }

        return settings;
    }
}
