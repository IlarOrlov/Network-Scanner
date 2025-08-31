using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetworkScanner
{
    public partial class Form1 : Form
    {
        private string localIPAddress;
        private string subnetMask;
        private string routerIPAddress;
        private Dictionary<string, DateTime> firstConnectionTimes;

        public Form1()
        {
            InitializeComponent();
            localIPAddress = GetLocalIPAddress();
            subnetMask = GetSubnetMask();
            routerIPAddress = GetRouterIPAddress();
            firstConnectionTimes = new Dictionary<string, DateTime>();
        }

        private void BackgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker worker = sender as BackgroundWorker;
            IPAddress subnetAddress = IPAddress.Parse(subnetMask);
            IPAddress networkAddress = GetNetworkAddress(localIPAddress, subnetAddress);
            IPAddress broadcastAddress = GetBroadcastAddress(localIPAddress, subnetAddress);

            IPAddress currentIPAddress = networkAddress;

            while (IsLessThanOrEqual(currentIPAddress, broadcastAddress))
            {
                if (worker.CancellationPending)
                {
                    e.Cancel = true;
                    return;
                }

                string ipAddress = currentIPAddress.ToString();

                using (Ping ping = new Ping())
                {
                    try
                    {
                        PingReply pingReply = ping.Send(ipAddress);

                        if (pingReply.Status == IPStatus.Success)
                        {
                            try
                            {
                                IPAddress addr = IPAddress.Parse(ipAddress);
                                IPHostEntry host = Dns.GetHostEntry(addr);

                                string name = host.HostName;
                                string deviceType = GetDeviceType(ipAddress);

                                if (deviceType == "Phone")
                                {
                                    string phoneNumber = GetPhoneNumber(ipAddress);
                                    AddDeviceToList(ipAddress, phoneNumber, "Active");
                                }
                                else if (deviceType == "Unknown")
                                {
                                    string deviceTypeFromDatabase = GetDeviceTypeFromDatabase(ipAddress);
                                    if (deviceTypeFromDatabase == "Phone")
                                    {
                                        string phoneNumber = GetPhoneNumberFromDatabase(ipAddress);
                                        AddDeviceToList(ipAddress, phoneNumber, "Active");
                                    }
                                    else
                                    {
                                        AddDeviceToList(ipAddress, deviceTypeFromDatabase, "Active");
                                    }
                                }
                                else
                                {
                                    AddDeviceToList(ipAddress, name, "Active");
                                }
                            }
                            catch (Exception)
                            {
                                AddDeviceToList(ipAddress, "Unknown", "Active");
                            }
                        }
                        else if (ipAddress == localIPAddress)
                        {
                            AddDeviceToList(ipAddress, "Local Host", "Active");
                        }
                    }
                    catch (PingException)
                    {
                        if (ipAddress == localIPAddress)
                        {
                            AddDeviceToList(ipAddress, "Local Host", "Error");
                        }
                        else
                        {
                            AddDeviceToList(ipAddress, "Unknown", "Error");
                        }
                    }
                }

                currentIPAddress = IncrementIPAddress(currentIPAddress);
            }
        }

        private void AddDeviceToList(string ipAddress, string name, string status)
        {
            DateTime currentTime = DateTime.Now;
            string firstConnectionTime = firstConnectionTimes.ContainsKey(ipAddress)
                ? firstConnectionTimes[ipAddress].ToString()
                : "N/A";

            devicesTable.Invoke((MethodInvoker)delegate
            {
                devicesTable.Rows.Add(ipAddress, name, status, firstConnectionTime);
            });

            if (!firstConnectionTimes.ContainsKey(ipAddress))
            {
                firstConnectionTimes[ipAddress] = currentTime;
            }
        }

        private string GetDeviceType(string ipAddress)
        {
            // Perform device type identification based on IP address
            // You can use additional techniques such as network scanning or device fingerprinting

            // Example: Check if the IP address belongs to a phone
            if (IsPhone(ipAddress))
            {
                return "Phone";
            }

            // If the device type cannot be determined, return "Unknown"
            return "Unknown";
        }

        private string GetDeviceTypeFromDatabase(string ipAddress)
        {
            // Retrieve the device type from a database based on the IP address
            // Example: Dummy implementation returning a hardcoded device type
            if (ipAddress == "10.100.102.100")
            {
                return "Phone";
            }

            return "Unknown";
        }

        private string GetPhoneNumber(string ipAddress)
        {
            // Retrieve the phone number associated with the IP address
            // You can use additional techniques such as querying a database or performing a network lookup

            // Example: Retrieve the phone number from a database based on the IP address
            string phoneNumber = GetPhoneNumberFromDatabase(ipAddress);

            return phoneNumber;
        }

        private string GetPhoneNumberFromDatabase(string ipAddress)
        {
            // Retrieve the phone number from a database based on the IP address
            // Example: Dummy implementation returning a hardcoded phone number
            if (ipAddress == "10.100.102.100")
            {
                return "+123456789";
            }

            return "Unknown";
        }

        private bool IsPhone(string ipAddress)
        {
            // Perform checks to determine if the device with the given IP address is a phone
            // Example: Dummy implementation considering IP addresses ending with ".100" as phones
            if (ipAddress.EndsWith(".100"))
            {
                return true;
            }

            return false;
        }

        // The remaining methods (GetLocalIPAddress, GetSubnetMask, GetRouterIPAddress, GetNetworkAddress, GetBroadcastAddress, IsLessThanOrEqual, IncrementIPAddress) remain unchanged from the previous code.

        private string GetLocalIPAddress()
        {
            IPAddress[] addresses = Dns.GetHostEntry(Dns.GetHostName()).AddressList;

            foreach (IPAddress address in addresses)
            {
                if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return address.ToString();
                }
            }

            return null;
        }

        private string GetSubnetMask()
        {
            string subnetMask = null;

            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                foreach (UnicastIPAddressInformation unicastIPAddressInformation in adapter.GetIPProperties().UnicastAddresses)
                {
                    if (unicastIPAddressInformation.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        subnetMask = unicastIPAddressInformation.IPv4Mask.ToString();
                        if (subnetMask != "0.0.0.0")
                        {
                            return subnetMask;
                        }
                    }
                }
            }

            return subnetMask;
        }

        private string GetRouterIPAddress()
        {
            string routerIPAddress = null;

            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                foreach (GatewayIPAddressInformation gatewayIPAddressInformation in adapter.GetIPProperties().GatewayAddresses)
                {
                    if (gatewayIPAddressInformation.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        routerIPAddress = gatewayIPAddressInformation.Address.ToString();
                    }
                }
            }

            return routerIPAddress;
        }

        private IPAddress GetNetworkAddress(string ipAddress, IPAddress subnetMask)
        {
            byte[] ipBytes = ipAddress.Split('.').Select(byte.Parse).ToArray();
            byte[] maskBytes = subnetMask.GetAddressBytes();
            byte[] networkBytes = new byte[4];

            for (int i = 0; i < 4; i++)
            {
                networkBytes[i] = (byte)(ipBytes[i] & maskBytes[i]);
            }

            return new IPAddress(networkBytes);
        }

        private IPAddress GetBroadcastAddress(string ipAddress, IPAddress subnetMask)
        {
            byte[] ipBytes = ipAddress.Split('.').Select(byte.Parse).ToArray();
            byte[] maskBytes = subnetMask.GetAddressBytes();
            byte[] broadcastBytes = new byte[4];

            for (int i = 0; i < 4; i++)
            {
                broadcastBytes[i] = (byte)(ipBytes[i] | ~maskBytes[i]);
            }

            return new IPAddress(broadcastBytes);
        }

        private bool IsLessThanOrEqual(IPAddress ipAddress1, IPAddress ipAddress2)
        {
            byte[] bytes1 = ipAddress1.GetAddressBytes();
            byte[] bytes2 = ipAddress2.GetAddressBytes();

            for (int i = 0; i < 4; i++)
            {
                if (bytes1[i] > bytes2[i])
                {
                    return false;
                }
                else if (bytes1[i] < bytes2[i])
                {
                    return true;
                }
            }

            return true;
        }

        private IPAddress IncrementIPAddress(IPAddress ipAddress)
        {
            byte[] bytes = ipAddress.GetAddressBytes();

            for (int i = 3; i >= 0; i--)
            {
                if (bytes[i] < 255)
                {
                    bytes[i]++;
                    break;
                }
                else
                {
                    bytes[i] = 0;
                }
            }

            return new IPAddress(bytes);
        }

        private void ScanBtn_Click(object sender, EventArgs e)
        {
            scanBtn.Enabled = false;
            devicesTable.Rows.Clear();
            backgroundWorker1.RunWorkerAsync();
        }

        private void CancelBtn_Click(object sender, EventArgs e)
        {
            if (backgroundWorker1.IsBusy)
            {
                backgroundWorker1.CancelAsync();
            }
        }
    }
}