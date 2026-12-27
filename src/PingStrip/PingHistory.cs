using System;
using System.Collections.Generic;
using System.Linq;

namespace PingStrip;

/// <summary>A result with the time its ping was sent.</summary>
internal readonly struct TimedSample
{
    public TimedSample(DateTime sentUtc, PingSample sample)
    {
        SentUtc = sentUtc;
        Sample = sample;
    }

    public DateTime SentUtc { get; }

    public PingSample Sample { get; }
}

/// <summary>The results of the last hour, in memory only.</summary>
internal sealed class PingHistory
{
    public const int StatisticsCount = 100;
    // Old samples are removed in groups, because removing from the front of a list moves all others.
    private const int TrimCount = 256;

    public static readonly TimeSpan Span = TimeSpan.FromHours(1);

    private readonly List<TimedSample> _samples = new();

    public PingSample? Latest { get; private set; }

    /// <summary>Time between the oldest and the newest sample.</summary>
    public TimeSpan Age => _samples.Count == 0 ? TimeSpan.Zero : _samples[_samples.Count - 1].SentUtc - _samples[0].SentUtc;

    public void Add(PingSample sample, DateTime? sentUtc = null)
    {
        DateTime time = sentUtc ?? DateTime.UtcNow;
        _samples.Add(new TimedSample(time, sample));
        Latest = sample;
        // At least the samples for the statistics stay, however far apart they are.
        if (_samples.Count > StatisticsCount + TrimCount && _samples[TrimCount - 1].SentUtc < time - Span)
            _samples.RemoveRange(0, TrimCount);
    }

    /// <summary>The most recent samples, oldest first.</summary>
    public IReadOnlyList<PingSample> Last(int count)
    {
        int first = Math.Max(0, _samples.Count - count);
        return _samples.GetRange(first, _samples.Count - first).ConvertAll(sample => sample.Sample);
    }

    /// <summary>The samples of the given time before the newest one, oldest first.</summary>
    public IReadOnlyList<TimedSample> Recent(TimeSpan span)
    {
        if (_samples.Count == 0)
            return _samples;

        DateTime from = _samples[_samples.Count - 1].SentUtc - span;
        int first = _samples.Count;
        while (first > 0 && _samples[first - 1].SentUtc > from)
            first--;
        return _samples.GetRange(first, _samples.Count - first);
    }

    public PingStatistics GetStatistics() => new(Last(StatisticsCount));

    public PingStatistics GetStatistics(TimeSpan span) => new(Recent(span).Select(sample => sample.Sample).ToList());
}

internal sealed class PingStatistics
{
    public PingStatistics(IReadOnlyList<PingSample> samples)
    {
        Count = samples.Count;
        List<long> times = samples.Where(sample => sample.IsSuccess).Select(sample => sample.Milliseconds).ToList();
        LossPercent = Count == 0 ? 0 : 100.0 * (Count - times.Count) / Count;
        if (times.Count == 0)
            return;

        Minimum = times.Min();
        Average = (long)Math.Round(times.Average());
        Maximum = times.Max();
        if (times.Count > 1)
            Jitter = (long)Math.Round(times.Zip(times.Skip(1), (first, second) => Math.Abs(second - first)).Average());
    }

    public int Count { get; }

    public long? Minimum { get; }

    public long? Average { get; }

    public long? Maximum { get; }

    /// <summary>Average difference between one reply time and the next.</summary>
    public long? Jitter { get; }

    public double LossPercent { get; }
}
