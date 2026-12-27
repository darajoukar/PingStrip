using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace PingStrip;

/// <summary>Appends outages to a CSV file. Rows wait in memory while another program, such as Excel, has it open.</summary>
internal sealed class OutageLog
{
    private const string Header = "Start,End,Seconds,Address,Label,Result,Router";

    private readonly List<string> _waiting = new();

    public OutageLog(string path) => Path = path;

    public string Path { get; }

    public void Add(PingTarget target, Outage outage, DateTime utcNow)
    {
        _waiting.Add(Format(target, outage, utcNow));
        Flush();
    }

    public void Flush()
    {
        if (_waiting.Count == 0)
            return;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            bool isNew = !File.Exists(Path);
            // The byte order mark that a new file gets makes Excel read Persian labels correctly.
            using (var writer = new StreamWriter(Path, true, new UTF8Encoding(true)))
            {
                if (isNew)
                    writer.WriteLine(Header);
                foreach (string row in _waiting)
                    writer.WriteLine(row);
            }
            _waiting.Clear();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The rows stay in the list for the next outage or the exit of the program.
        }
    }

    public static string Format(PingTarget target, Outage outage, DateTime utcNow) => string.Join(",", new[]
    {
        FormatTime(outage.StartUtc),
        outage.EndUtc is DateTime end ? FormatTime(end) : "",
        ((long)outage.GetDuration(utcNow).TotalSeconds).ToString(CultureInfo.InvariantCulture),
        target.Address,
        target.Label,
        outage.Outcome.ToString(),
        outage.RouterReplied switch { true => "replied", false => "no reply", null => "" }
    }.Select(Quote));

    private static string FormatTime(DateTime utc) =>
        utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string Quote(string value)
    {
        // A label such as "=1+1" would otherwise run as a formula in Excel.
        if (value.Length > 0 && "=+-@".IndexOf(value[0]) >= 0)
            value = "'" + value;
        return value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
