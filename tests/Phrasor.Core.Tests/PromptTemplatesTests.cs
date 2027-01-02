using Phrasor.Core.Optimization;

namespace Phrasor.Core.Tests;

public class PromptTemplatesTests
{
    [Fact]
    public void Each_template_has_its_own_name_and_blanks_to_fill()
    {
        Assert.Equal(PromptTemplates.All.Count, PromptTemplates.All.Select(t => t.Name).Distinct().Count());
        Assert.All(PromptTemplates.All, t => Assert.Contains(": \n", t.Text));
    }
}
