using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;

namespace TempControl
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static readonly HashSet<string> AllowedMacAddresses =
        [
            "D03957525577",
            "1CBFC0E21635"

        ];

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (!IsAuthorizedMachine())
            {
                Shutdown();
                return;
            }

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        private static bool IsAuthorizedMachine()
        {
            return GetCurrentMacAddresses().Any(AllowedMacAddresses.Contains);
        }

        private static IEnumerable<string> GetCurrentMacAddresses()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(IsCandidateAdapter)
                .Select(nic => NormalizeMacAddress(nic.GetPhysicalAddress().ToString()))
                .Where(mac => !string.IsNullOrWhiteSpace(mac));
        }

        private static bool IsCandidateAdapter(NetworkInterface nic)
        {
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel or NetworkInterfaceType.Unknown)
            {
                return false;
            }

            var description = $"{nic.Name} {nic.Description}".ToUpperInvariant();

            return !description.Contains("VIRTUAL")
                && !description.Contains("VMWARE")
                && !description.Contains("HYPER-V")
                && !description.Contains("VPN")
                && !description.Contains("BLUETOOTH");
        }

        private static string NormalizeMacAddress(string macAddress)
        {
            return new string(macAddress
                .Where(char.IsLetterOrDigit)
                .Select(char.ToUpperInvariant)
                .ToArray());
        }
    }

}
