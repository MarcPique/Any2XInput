using System;
using System.Globalization;
using System.Linq;

namespace MoveWindows.Core;

public static class BluetoothAddress
{
	public static string Normalize(string value)
	{
		string hex = new string(value.Where(Uri.IsHexDigit).ToArray()).ToLowerInvariant();
		if (hex.Length != 12)
		{
			throw new FormatException("Invalid Bluetooth address '" + value + "'.");
		}
		return string.Join(':', from i in Enumerable.Range(0, 6)
			select hex.Substring(i * 2, 2));
	}

	public static byte[] ToReportBytes(string value)
	{
		return (from part in Normalize(value).Split(':').Reverse()
			select Convert.ToByte(part, 16)).ToArray();
	}

	public static string FromReportBytes(ReadOnlySpan<byte> bytes)
	{
		if (bytes.Length < 6)
		{
			throw new ArgumentException("Six address bytes are required.", "bytes");
		}
		return string.Join(':', from value in bytes.Slice(0, 6).ToArray().Reverse()
			select value.ToString("x2", CultureInfo.InvariantCulture));
	}
}
