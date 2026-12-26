using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace PcDeck
{
    public static class NetInfo
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetHandleInformation(IntPtr hObject, int dwMask, int dwFlags);

        // .NET Framework sockets are inheritable; child processes launched by the server would otherwise keep listeners open.
        public static void MakeNonInheritable(Socket s)
        {
            try
            {
                if (s != null) SetHandleInformation(s.Handle, 1, 0);
            }
            catch
            {
            }
        }

        public static List<string> GetLocalIPv4()
        {
            List<string> primary = new List<string>();
            List<string> preferred = new List<string>();
            List<string> other = new List<string>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                foreach (NetworkInterface nic in nics)
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    string desc = (nic.Name + " " + nic.Description).ToLowerInvariant();
                    bool virtualNic = desc.Contains("vethernet") || desc.Contains("virtual") || desc.Contains("vmware")
                        || desc.Contains("vbox") || desc.Contains("hyper-v") || desc.Contains("wsl")
                        || desc.Contains("loopback") || desc.Contains("tailscale") || desc.Contains("zerotier")
                        || desc.Contains("hamachi") || desc.Contains("radmin") || desc.Contains("docker")
                        || desc.Contains("fixnet");

                    foreach (UnicastIPAddressInformation ua in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("127.") || ip.StartsWith("169.254.")) continue;
                        if (ip.StartsWith("192.168.") && !virtualNic) primary.Add(ip);
                        else if (IsPrivateLan(ip) && !virtualNic) preferred.Add(ip);
                        else other.Add(ip);
                    }
                }
            }
            catch
            {
            }

            List<string> result = new List<string>();
            foreach (string ip in primary) if (!result.Contains(ip)) result.Add(ip);
            foreach (string ip in preferred) if (!result.Contains(ip)) result.Add(ip);
            foreach (string ip in other) if (!result.Contains(ip)) result.Add(ip);
            return result;
        }

        private static bool IsPrivateLan(string ip)
        {
            if (ip.StartsWith("192.168.")) return true;
            if (ip.StartsWith("10.")) return true;
            if (ip.StartsWith("172."))
            {
                string[] parts = ip.Split('.');
                int second;
                if (parts.Length == 4 && int.TryParse(parts[1], out second) && second >= 16 && second <= 31) return true;
            }
            return false;
        }
    }
}
