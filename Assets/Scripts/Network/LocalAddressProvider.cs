using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace CoreBrawl
{
    // Lists only addresses another LAN player can reach, leaving out VPN and virtual adapters.
    public static class LocalAddressProvider
    {
        public static IReadOnlyList<string> GetAddresses()
        {
            var addresses = new List<string>();
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (!IsLanInterface(adapter.OperationalStatus, adapter.NetworkInterfaceType)) continue;
                    var properties = adapter.GetIPProperties();
                    if (!properties.GatewayAddresses.Any(gateway => IsUsableIPv4(gateway.Address))) continue;
                    addresses.AddRange(properties.UnicastAddresses
                        .Where(unicast => IsUsableIPv4(unicast.Address))
                        .Select(unicast => unicast.Address.ToString()));
                }
            }
            catch (NetworkInformationException e)
            {
                Debug.LogWarning("Could not read network adapters: " + e.Message);
            }
            return addresses;
        }

        public static bool IsLanInterface(OperationalStatus status, NetworkInterfaceType type)
        {
            if (status != OperationalStatus.Up) return false;
            switch (type)
            {
                case NetworkInterfaceType.Ethernet:
                case NetworkInterfaceType.Ethernet3Megabit:
                case NetworkInterfaceType.FastEthernetT:
                case NetworkInterfaceType.FastEthernetFx:
                case NetworkInterfaceType.GigabitEthernet:
                case NetworkInterfaceType.Wireless80211:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsUsableIPv4(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork) return false;
            if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any)) return false;
            var bytes = address.GetAddressBytes();
            return !(bytes[0] == 169 && bytes[1] == 254);
        }
    }
}
