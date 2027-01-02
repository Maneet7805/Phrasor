namespace Phrasor.Core.Optimization;

public sealed record PromptTemplate(string Name, string Text);

/// <summary>Outlines the user copies and fills in by hand. No model call, so they work with no key and after a daily limit.</summary>
public static class PromptTemplates
{
    public static IReadOnlyList<PromptTemplate> All { get; } =
    [
        new("Bug report", "Fix this bug.\n\nWhat goes wrong (paste the error): \nWhat should happen instead: \nWhat I do right before it goes wrong: \nWhere (file, page or command): \nLanguage, version and system: \nWhat I already tried: \n"),
        new("Code review", "Review this code.\n\nWhat it should do: \nWhat worries me: \nWhat to leave alone: \n\nCode:\n"),
        new("Feature request", "Add this feature.\n\nWhat it should do: \nWhere it goes: \nDone when: \nWhat must not change: \n"),
    ];
}
