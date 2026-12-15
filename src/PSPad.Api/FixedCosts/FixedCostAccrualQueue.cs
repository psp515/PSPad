using System.Threading.Channels;

namespace PSPad.Api.FixedCosts;

public sealed class FixedCostAccrualQueue
{
    readonly Channel<FixedCostAccrualRequest> _channel =
        Channel.CreateUnbounded<FixedCostAccrualRequest>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<FixedCostAccrualRequest> Reader => _channel.Reader;

    public void Enqueue(FixedCostAccrualRequest request) => _channel.Writer.TryWrite(request);
}
