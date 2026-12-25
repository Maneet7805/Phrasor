using Phrasor.Core.Llm;

namespace Phrasor.Core.Tests;

public class RateLimitMessageTests
{
    [Theory]
    [InlineData(20, "20 s")]
    [InlineData(864, "15 min")]
    [InlineData(20000, "6 hours")]
    public void The_wait_is_given_in_a_unit_a_person_can_read(int seconds, string expected)
    {
        var ex = new LlmException(LlmErrorKind.RateLimit, "x", TimeSpan.FromSeconds(seconds));

        Assert.Equal($"Free-tier rate limit reached. Try again in about {expected}.", ex.UserMessage);
    }
}
