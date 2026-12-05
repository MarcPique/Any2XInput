namespace MoveWindows.Core;

public sealed record MovePairingInfo(string ControllerAddress, string HostAddress)
{
	public bool IsPairedTo(string hostAddress)
	{
		return BluetoothAddress.Normalize(HostAddress) == BluetoothAddress.Normalize(hostAddress);
	}
}
