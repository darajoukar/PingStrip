using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace PingStrip;

/// <summary>Pings one target in a loop and records the results. All callbacks arrive on the UI thread.</summary>
internal sealed class PingMonitor
{
    private readonly OutageTracker _outage;
    private bool _isStopped;

    /// <param name="target">What to ping.</param>
    /// <param name="previous">A stopped monitor of the same address whose results are continued.</param>
    public PingMonitor(PingTarget target, PingMonitor? previous = null)
    {
        Target = target;
        History = previous?.History ?? new PingHistory();
        _outage = previous?._outage ?? new OutageTracker();
    }

    public PingTarget Target { get; }

    public PingHistory History { get; }

    public async void Start(AppSettings settings, Action onUpdated, Action<PingMonitor, OutageChange> onOutage)
    {
        using var ping = new Ping();
        while (!_isStopped)
        {
            var elapsed = Stopwatch.StartNew();
            PingSample sample = await PingOnceAsync(ping, settings.TimeoutMs);
            if (_isStopped)
                return;

            History.Add(sample);
            onUpdated();
            if (_outage.Add(sample.IsSuccess, settings.OutageThreshold, DateTime.UtcNow) is OutageChange change)
                onOutage(this, change);
            await Task.Delay((int)Math.Max(0, settings.IntervalMs - elapsed.ElapsedMilliseconds));
        }
    }

    public void Stop() => _isStopped = true;

    /// <summary>Forgets a running outage, because nobody knows what happened while pinging was paused.</summary>
    public void ResetOutage() => _outage.Reset();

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
