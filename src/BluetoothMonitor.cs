using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;

namespace BAtAGlance;

internal enum BtState { Off, OnNoDevices, Connected }

internal sealed record BtSnapshot(BtState State, IReadOnlyList<string> Devices);

internal static class BluetoothMonitor
{
    public static async Task<BtSnapshot> GetSnapshotAsync()
    {
        if (!await IsRadioOnAsync())
            return new BtSnapshot(BtState.Off, Array.Empty<string>());

        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        // Classic Bluetooth (headphones, keyboards, phones...) and Bluetooth LE devices.
        string[] selectors =
        {
            BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected),
            BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected),
        };

        foreach (var selector in selectors)
        {
            try
            {
                var found = await DeviceInformation.FindAllAsync(selector);
                foreach (var d in found)
                    if (!string.IsNullOrWhiteSpace(d.Name))
                        names.Add(d.Name.Trim()); // dual-mode devices show up in both lists; the set dedupes them
            }
            catch
            {
                // Ignore a failing query and keep what the other one returned.
            }
        }

        return new BtSnapshot(names.Count > 0 ? BtState.Connected : BtState.OnNoDevices, names.ToList());
    }

    private static async Task<bool> IsRadioOnAsync()
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            var bt = radios.Where(r => r.Kind == RadioKind.Bluetooth).ToList();
            return bt.Any(r => r.State == RadioState.On);
        }
        catch
        {
            return false;
        }
    }
}
