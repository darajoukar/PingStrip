using System;
using System.Collections.Generic;

namespace PingStrip;

internal sealed class Outage
{
    public Outage(DateTime startUtc, PingOutcome outcome)
    {
        StartUtc = startUtc;
        Outcome = outcome;
    }

    /// <summary>When the first failed ping was sent.</summary>
    public DateTime StartUtc { get; }

    /// <summary>Null while it lasts, and when pinging stopped before the address was back.</summary>
    public DateTime? EndUtc { get; set; }

    /// <summary>The result of the first failed ping.</summary>
    public PingOutcome Outcome { get; }

    /// <summary>Whether the router replied during the outage; null when that is not known.</summary>
    public bool? RouterReplied { get; set; }

    public TimeSpan GetDuration(DateTime utcNow) => (EndUtc ?? utcNow) - StartUtc;
}

/// <summary>Turns single results into outages: a number of failures in a row, until the next reply.</summary>
internal sealed class OutageTracker
{
    private const int MaxRecent = 100;

    private readonly List<Outage> _recent = new();
    private int _failures;
    private Outage? _candidate;

    /// <summary>The outage going on now.</summary>
    public Outage? Current { get; private set; }

    /// <summary>Ended outages, oldest first.</summary>
    public IReadOnlyList<Outage> Recent => _recent;

    /// <summary>First reply since the start, the last outage or the last pause.</summary>
    public DateTime? UpSinceUtc { get; private set; }

    /// <summary>Returns the outage that this result confirmed or ended, if any.</summary>
    public Outage? Add(PingSample sample, int threshold, DateTime sentUtc)
    {
        if (sample.IsSuccess)
        {
            Outage? ended = Current;
            _failures = 0;
            Current = _candidate = null;
            if (ended != null)
            {
                ended.EndUtc = sentUtc;
                UpSinceUtc = null;
                Remember(ended);
            }
            UpSinceUtc ??= sentUtc;
            return ended;
        }

        if (_failures++ == 0)
            _candidate = new Outage(sentUtc, sample.Outcome);
        if (Current != null || _failures < threshold)
            return null;
        return Current = _candidate;
    }

    /// <summary>Forgets the present state, because nobody knows what happens while pinging is stopped. Returns the outage this cut short.</summary>
    public Outage? Interrupt()
    {
        Outage? interrupted = Current;
        _failures = 0;
        Current = _candidate = null;
        UpSinceUtc = null;
        return interrupted;
    }

    private void Remember(Outage outage)
    {
        _recent.Add(outage);
        if (_recent.Count > MaxRecent)
            _recent.RemoveAt(0);
    }
}
