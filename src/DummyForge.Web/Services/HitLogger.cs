using System.Threading.Channels;
using DummyForge.Web.Data.Entities;

namespace DummyForge.Web.Services;

public interface IHitLogger
{
    void Log(HitLog entry);
    ChannelReader<HitLog> Reader { get; }
    long DroppedCount { get; }
}

public class HitLogger : IHitLogger
{
    private readonly Channel<HitLog> _channel = Channel.CreateBounded<HitLog>(new BoundedChannelOptions(10_000)
    {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true,
        SingleWriter = false
    });

    private long _dropped;

    public ChannelReader<HitLog> Reader => _channel.Reader;
    public long DroppedCount => Interlocked.Read(ref _dropped);

    public void Log(HitLog entry)
    {
        if (!_channel.Writer.TryWrite(entry))
            Interlocked.Increment(ref _dropped);
    }
}
