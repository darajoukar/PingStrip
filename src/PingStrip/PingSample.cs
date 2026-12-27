using System.ComponentModel;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PingStrip;

internal enum PingOutcome
{
    Success,
    Timeout,
    NetworkDown,
    NameNotResolved,
    Error
}

internal readonly struct PingSample
{
    // What Windows reports while disconnected ("General failure"); IPStatus has no name for it.
    private const int IpGeneralFailure = 11050;
    private const int ErrorNetworkUnreachable = 1231;
    private const int ErrorHostUnreachable = 1232;

    public PingSample(PingOutcome outcome, long milliseconds = 0)
    {
        Outcome = outcome;
        Milliseconds = milliseconds;
    }

    public PingOutcome Outcome { get; }

    public long Milliseconds { get; }

    public bool IsSuccess => Outcome == PingOutcome.Success;

    public string Text => Outcome switch
    {
        PingOutcome.Success => Milliseconds.ToString(CultureInfo.InvariantCulture),
        PingOutcome.Timeout => "TO",
        PingOutcome.NetworkDown => "NET",
        PingOutcome.NameNotResolved => "DNS",
        _ => "ERR"
    };

    public static PingSample FromReply(IPStatus status, long milliseconds) => status switch
    {
        IPStatus.Success => new PingSample(PingOutcome.Success, milliseconds),
        IPStatus.TimedOut => new PingSample(PingOutcome.Timeout),
        IPStatus.DestinationNetworkUnreachable
            or IPStatus.DestinationHostUnreachable
            or IPStatus.DestinationUnreachable
            or (IPStatus)IpGeneralFailure => new PingSample(PingOutcome.NetworkDown),
        _ => new PingSample(PingOutcome.Error)
    };

    public static PingSample FromException(PingException exception, bool isNetworkAvailable)
    {
        if (!isNetworkAvailable)
            return new PingSample(PingOutcome.NetworkDown);

        return exception.InnerException switch
        {
            // SocketException derives from Win32Exception, so it has to come first.
            SocketException => new PingSample(PingOutcome.NameNotResolved),
            Win32Exception { NativeErrorCode: ErrorNetworkUnreachable or ErrorHostUnreachable } => new PingSample(PingOutcome.NetworkDown),
            _ => new PingSample(PingOutcome.Error)
        };
    }
}
