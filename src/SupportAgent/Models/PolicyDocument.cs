namespace SupportAgent.Models;

/// <summary>
/// A policy document loaded from the <c>data/policies</c> folder.
/// </summary>
/// <param name="Key">File name without extension, such as <c>shipping</c>.</param>
/// <param name="Title">Human-readable title taken from the first Markdown heading.</param>
/// <param name="Content">Full Markdown content of the policy.</param>
public sealed record PolicyDocument(string Key, string Title, string Content);
