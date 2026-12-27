using System;

namespace PingStrip;

internal sealed class OutageChange
{
    public OutageChange(bool isStart, TimeSpan duration)
    {
        IsStart = isStart;
        Duration = duration;
    }

    /// <summary>True when the outage was just confirmed, false when replies came back.</summary>
    public bool IsStart { get; }

    /// <summary>Time since the first failed ping.</summary>
    public TimeSpan Duration { get; }
}

/// <summary>Turns single results into outages: a number of failures in a row, until the next reply.</summary>
internal sealed class OutageTracker
{
    private int _failures;
    private DateTime _firstFailure;
    private bool _isOutage;

    public OutageChange? Add(bool isSuccess, int threshold, DateTime utcNow)
    {
        if (isSuccess)
        {
            OutageChange? end = _isOutage ? new OutageChange(false, utcNow - _firstFailure) : null;
            Reset();
            return end;
        }

        if (_failures++ == 0)
            _firstFailure = utcNow;
        if (_isOutage || _failures < threshold)
            return null;

        _isOutage = true;
        return new OutageChange(true, utcNow - _firstFailure);
    }

    public void Reset()
    {
        _failures = 0;
        _isOutage = false;
    }
}
