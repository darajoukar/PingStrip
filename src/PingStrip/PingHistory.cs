using System;
using System.Collections.Generic;
using System.Linq;

namespace PingStrip;

internal sealed class PingHistory
{
    public const int Capacity = 100;

    private readonly Queue<PingSample> _samples = new();

    public int Count => _samples.Count;

    public PingSample? Latest { get; private set; }

    public void Add(PingSample sample)
    {
        _samples.Enqueue(sample);
        if (_samples.Count > Capacity)
            _samples.Dequeue();
        Latest = sample;
    }

    /// <summary>The most recent samples, oldest first.</summary>
    public IReadOnlyList<PingSample> Last(int count) =>
        _samples.Skip(Math.Max(0, _samples.Count - count)).ToList();

    public PingStatistics GetStatistics()
    {
        List<long> times = _samples.Where(sample => sample.IsSuccess).Select(sample => sample.Milliseconds).ToList();
        double loss = _samples.Count == 0 ? 0 : 100.0 * (_samples.Count - times.Count) / _samples.Count;
        return times.Count == 0
            ? new PingStatistics(_samples.Count, null, null, null, loss)
            : new PingStatistics(_samples.Count, times.Min(), (long)Math.Round(times.Average()), times.Max(), loss);
    }
}

internal sealed class PingStatistics
{
    public PingStatistics(int count, long? minimum, long? average, long? maximum, double lossPercent)
    {
        Count = count;
        Minimum = minimum;
        Average = average;
        Maximum = maximum;
        LossPercent = lossPercent;
    }

    public int Count { get; }

    public long? Minimum { get; }

    public long? Average { get; }

    public long? Maximum { get; }

    public double LossPercent { get; }
}
