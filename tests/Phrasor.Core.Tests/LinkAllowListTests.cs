using Phrasor.Core.Bridge;

namespace Phrasor.Core.Tests;

public class LinkAllowListTests
{
    public static IEnumerable<object[]> ListedLinks() => LinkAllowList.Ids.Select(id => new object[] { id });

    private static Uri Listed(string id)
    {
        Assert.True(LinkAllowList.TryGet(id, out var url));
        return url;
    }

    [Theory]
    [MemberData(nameof(ListedLinks))]
    public void Plain_http_version_of_a_listed_link_is_rejected(string id)
    {
        var http = new UriBuilder(Listed(id)) { Scheme = Uri.UriSchemeHttp, Port = -1 }.Uri;
        Assert.False(LinkAllowList.IsAllowed(http));
    }

    [Theory]
    [MemberData(nameof(ListedLinks))]
    public void Listed_link_with_a_different_path_is_rejected(string id)
    {
        var other = new UriBuilder(Listed(id)) { Path = "/somewhere-else" }.Uri;
        Assert.False(LinkAllowList.IsAllowed(other));
    }

    [Theory]
    [MemberData(nameof(ListedLinks))]
    public void Listed_link_with_a_query_added_is_rejected(string id)
    {
        var withQuery = new UriBuilder(Listed(id)) { Query = "next=https://example.com" }.Uri;
        Assert.False(LinkAllowList.IsAllowed(withQuery));
    }

    [Theory]
    [InlineData("https://console.groq.com.example.com/keys")]
    [InlineData("https://example.com/console.groq.com/keys")]
    [InlineData("https://notconsole.groq.com/keys")]
    [InlineData("https://aistudio.google.com.example.com/apikey")]
    public void Look_alike_hosts_are_rejected(string address) =>
        Assert.False(LinkAllowList.IsAllowed(new Uri(address)));

    [Fact]
    public void Unknown_id_is_not_found()
    {
        Assert.False(LinkAllowList.TryGet("not-a-link", out _));
        Assert.False(LinkAllowList.TryGet("GROQ-KEYS", out _));
    }
}
