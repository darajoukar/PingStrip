using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace PingStrip;

/// <summary>Asks the router for a reply, to tell a problem in the local network from one beyond it.</summary>
internal static class Router
{
    private const int TimeoutMs = 1000;

    /// <summary>Null when the computer has no router or the address is the router itself.</summary>
    public static async Task<bool?> RepliesAsync(string failedAddress)
    {
        try
        {
            List<IPAddress> routers = await Task.Run(FindRouters);
            if (routers.Count == 0 || routers.Any(router => router.ToString() == failedAddress))
                return null;

            bool[] replies = await Task.WhenAll(routers.Select(IsReplyingAsync));
            return replies.Any(isReplying => isReplying);
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }

    private static List<IPAddress> FindRouters() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up)
        .SelectMany(network => network.GetIPProperties().GatewayAddresses)
        .Select(gateway => gateway.Address)
        .Where(address => address.AddressFamily == AddressFamily.InterNetwork && !address.Equals(IPAddress.Any))
        .Distinct()
        .ToList();

    private static async Task<bool> IsReplyingAsync(IPAddress router)
    {
        try
        {
            using var ping = new Ping();
            return (await ping.SendPingAsync(router, TimeoutMs)).Status == IPStatus.Success;
        }
        catch (PingException)
        {
            return false;
        }
    }
}
