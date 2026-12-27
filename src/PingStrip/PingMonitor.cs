using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace PingStrip;

/// <summary>Pings one target in a loop and records the results. All callbacks arrive on the UI thread.</summary>
internal sealed class PingMonitor
{
    private bool _isStopped;

    public PingMonitor(PingTarget target, PingHistory? history = null)
    {
        Target = target;
        History = history ?? new PingHistory();
    }

    public PingTarget Target { get; }

    public PingHistory History { get; }

    public async void Start(int intervalMs, int timeoutMs, Action onUpdated)
    {
        using var ping = new Ping();
        while (!_isStopped)
        {
            var elapsed = Stopwatch.StartNew();
            PingSample sample = await PingOnceAsync(ping, timeoutMs);
            if (_isStopped)
                return;

            History.Add(sample);
            onUpdated();
            await Task.Delay((int)Math.Max(0, intervalMs - elapsed.ElapsedMilliseconds));
        }
    }

    public void Stop() => _isStopped = true;

    private async Task<PingSample> PingOnceAsync(Ping ping, int timeoutMs)
    {
        try
        {
            PingReply reply = await ping.SendPingAsync(Target.Address, timeoutMs);
            return PingSample.FromReply(reply.Status, reply.RoundtripTime);
        }
        catch (PingException exception)
        {
            return PingSample.FromException(exception, NetworkInterface.GetIsNetworkAvailable());
        }
        catch (ArgumentException)
        {
            // Unpingable addresses such as 0.0.0.0.
            return new PingSample(PingOutcome.Error);
        }
    }
}
