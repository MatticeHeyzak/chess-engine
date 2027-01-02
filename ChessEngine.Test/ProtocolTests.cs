using ChessEngine.Core.BoardState;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;

namespace ChessEngine.Test;

public class ProtocolTests
{
    private const int Limit = ProtocolLimits.MaxHostMessageBytes;

    public static TheoryData<IMessage> Samples
    {
        get
        {
            var match = TestMatch.Start();
            match.Play("e2e4");
            var record = match.ToRecord();
            var clocks = new ClockTimes(1000, 2000);

            return new TheoryData<IMessage>
            {
                new Hello("Ann", "id", "token", null, null, 0),
                new Welcome("resume", true, 3),
                new Reject(RejectReason.GameFull, ProtocolLimits.Version),
                new LobbyUpdate([new LobbyPlayer("Ann", Seat.White, false, true)], null, Fen.StartPosition),
                new LobbyReady(true),
                new GameStart(record, Seat.Black),
                new MoveSubmit(1, "e7e8q"),
                new MoveApplied(1, "e2e4", ulong.MaxValue, clocks, Seat.Black, 10, 20),
                new MoveRejected(1, "e2e4", MoveRejection.WrongPly),
                new ClockSync(clocks, Seat.White, true, 5),
                new GameEnded(new GameResult(GameOutcome.Draw, GameEndReason.Agreement, 1), clocks),
                new Offer(OfferKind.Takeback, OfferAction.Accept, Seat.White),
                new Resign(),
                new SnapshotRequest(),
                new Snapshot(record, Seat.White, null, Seat.Black, false),
                new Presence(Seat.Black, PresenceState.Reconnecting, 42_000),
                new Ping(1, null),
                new Pong(1)
            };
        }
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void MessageSurvivesARoundTrip(IMessage message)
    {
        var frame = MessageCodec.Encode(message, 1, 0);

        var decoded = MessageCodec.Decode(frame, Limit);

        Assert.True(decoded.IsSuccess);
        Assert.Equal(frame, MessageCodec.Encode(decoded.Message!, decoded.Seq, decoded.Ack));
    }

    [Theory]
    [InlineData("not json", DecodeError.Malformed)]
    [InlineData("{}", DecodeError.Malformed)]
    [InlineData("""{"v":1,"type":"nope","seq":0,"ack":0,"payload":{}}""", DecodeError.UnknownType)]
    [InlineData("""{"v":99,"type":"ping","seq":0,"ack":0,"payload":{}}""", DecodeError.UnsupportedVersion)]
    [InlineData("""{"v":1,"type":"resign","seq":-1,"ack":0,"payload":{}}""", DecodeError.Invalid)]
    [InlineData("""{"v":1,"type":"move.submit","seq":1,"ack":0,"payload":null}""", DecodeError.Malformed)]
    public void BadFrameIsRefused(string frame, DecodeError expected)
        => Assert.Equal(expected, MessageCodec.Decode(frame, Limit).Error);

    [Theory]
    [InlineData(0, "e2e4")]
    [InlineData(1, "e2e9")]
    [InlineData(1, "e2e4; drop")]
    public void ImplausibleMoveIsInvalid(int ply, string uci)
    {
        var frame = MessageCodec.Encode(new MoveSubmit(ply, uci), 1, 0);

        Assert.Equal(DecodeError.Invalid, MessageCodec.Decode(frame, Limit).Error);
    }

    [Fact]
    public void OversizedFrameIsRefused()
    {
        var frame = new string('x', ProtocolLimits.MaxClientMessageBytes + 1);

        var decoded = MessageCodec.Decode(frame, ProtocolLimits.MaxClientMessageBytes);

        Assert.Equal(DecodeError.TooLarge, decoded.Error);
    }

    [Fact]
    public void ResentFrameIsRecognisedAsDuplicate()
    {
        var sender = new MessageSession(Limit);
        var receiver = new MessageSession(Limit);
        var frame = sender.Write(new LobbyReady(true));

        receiver.Read(frame);

        Assert.Equal(DecodeError.Duplicate, receiver.Read(sender.PendingFrames()[0]).Error);
    }

    [Fact]
    public void AcknowledgedMessageIsNotResent()
    {
        var sender = new MessageSession(Limit);
        var receiver = new MessageSession(Limit);
        receiver.Read(sender.Write(new LobbyReady(true)));

        sender.Read(receiver.Write(new LobbyReady(false)));

        Assert.Empty(sender.PendingFrames());
    }

    [Fact]
    public void RateLimiterResetsEverySecond()
    {
        var time = new ManualTimeProvider();
        var limiter = new MessageRateLimiter(time, maxPerSecond: 1);

        Assert.True(limiter.TryAcquire());
        Assert.False(limiter.TryAcquire());
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(limiter.TryAcquire());
    }
}
