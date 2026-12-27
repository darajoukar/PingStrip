using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace PingStrip;

/// <summary>Pings one target in a loop and records the results. All callbacks arrive on the UI thread.</summary>
internal sealed class PingMonitor
{
    private static int s_waitingCount;

    private bool _isStopped;

    /// <param name="target">What to ping.</param>
    /// <param name="previous">A stopped monitor of the same address whose results are continued.</param>
    public PingMonitor(PingTarget target, PingMonitor? previous = null)
    {
        Target = target;
        History = previous?.History ?? new PingHistory();
        Outages = previous?.Outages ?? new OutageTracker();
    }

    /// <summary>Whether a ping of any monitor, also of a stopped one, still waits for its reply.</summary>
    public static bool IsAnyWaiting => s_waitingCount > 0;

    public PingTarget Target { get; }

    public PingHistory History { get; }

    public OutageTracker Outages { get; }

    public async void Start(AppSettings settings, Action onUpdated, Action<PingMonitor, Outage> onOutage)
    {
        using var ping = new Ping();
        while (!_isStopped)
        {
            var elapsed = Stopwatch.StartNew();
            DateTime sentUtc = DateTime.UtcNow;
            PingSample sample = await PingOnceAsync(ping, settings.TimeoutMs);
            if (_isStopped)
                return;

            History.Add(sample, sentUtc);
            Outage? changed = Outages.Add(sample, settings.OutageThreshold, sentUtc);
            onUpdated();
            if (changed != null)
                onOutage(this, changed);
            await Task.Delay((int)Math.Max(0, settings.IntervalMs - elapsed.ElapsedMilliseconds));
        }
    }

    public void Stop() => _isStopped = true;

    private async Task<PingSample> PingOnceAsync(Ping ping, int timeoutMs)
    {
        s_waitingCount++;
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
        finally
        {
            s_waitingCount--;
        }
    }
}
