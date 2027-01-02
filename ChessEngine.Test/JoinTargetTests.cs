using ChessEngine.Net.Protocol.Invites;

namespace ChessEngine.Test;

public class JoinTargetTests
{
    private const string Token = "abcdefgh2345";

    [Theory]
    [InlineData("quiet-lake.abcdefgh2345")]
    [InlineData("  Quiet-Lake.ABCDEFGH2345 \r\n")]
    [InlineData("https://quiet-lake.trycloudflare.com/#abcdefgh2345")]
    [InlineData("wss://quiet-lake.trycloudflare.com/ws#abcdefgh2345")]
    public void InviteIsNormalised(string input)
    {
        var parsed = JoinTargetParser.TryParse(input, out var target, out _);

        Assert.True(parsed);
        Assert.Equal("wss://quiet-lake.trycloudflare.com/ws", target!.Endpoint.AbsoluteUri);
        Assert.Equal(Token, target.Token);
    }

    [Theory]
    [InlineData("192.168.1.20", "ws://192.168.1.20:47600/ws")]
    [InlineData("10.0.0.5:5000", "ws://10.0.0.5:5000/ws")]
    public void LanAddressNeedsNoToken(string input, string expected)
    {
        JoinTargetParser.TryParse(input, out var target, out _);

        Assert.Equal(expected, target?.Endpoint.AbsoluteUri);
        Assert.False(target!.IsInternet);
    }

    [Theory]
    [InlineData("")]
    [InlineData("evil.com")]
    [InlineData("1.2")]
    [InlineData("8.8.8.8:47600")]
    [InlineData("192.168.1.5:0")]
    [InlineData("192.168.1.5:99999")]
    [InlineData("-bad.abcdefgh2345")]
    [InlineData("a/../b.abcdefgh2345")]
    [InlineData("quiet.abcdefgh2345\nmore")]
    [InlineData("https://evil.com/#abcdefgh2345")]
    [InlineData("https://a.trycloudflare.com@evil.com/#abcdefgh2345")]
    [InlineData("https://a.trycloudflare.com.evil.com/#abcdefgh2345")]
    [InlineData("https://a.b.trycloudflare.com/#abcdefgh2345")]
    [InlineData("https://a.trycloudflare.com:8443/#abcdefgh2345")]
    [InlineData("http://a.trycloudflare.com/#abcdefgh2345")]
    [InlineData("https://a.trycloudflare.com/")]
    public void UnsafeOrMalformedInputIsRefused(string input)
    {
        var parsed = JoinTargetParser.TryParse(input, out var target, out var error);

        Assert.False(parsed);
        Assert.Null(target);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void VeryLongInputIsRefused()
        => Assert.False(JoinTargetParser.TryParse(new string('a', 500), out _, out _));
}
