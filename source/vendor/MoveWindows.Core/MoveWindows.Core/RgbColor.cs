using System;
using System.Globalization;

namespace MoveWindows.Core;

public readonly record struct RgbColor(byte R, byte G, byte B)
{
	public static RgbColor Black => new RgbColor(0, 0, 0);

	public static RgbColor Blue => new RgbColor(0, 96, byte.MaxValue);

	public static RgbColor Red => new RgbColor(byte.MaxValue, 32, 32);

	public static RgbColor Green => new RgbColor(24, 220, 96);

	public string Hex => $"#{R:X2}{G:X2}{B:X2}";

	public static bool TryParse(string? value, out RgbColor color)
	{
		color = Black;
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		ReadOnlySpan<char> s = value.AsSpan().Trim();
		if (s.Length == 7 && s[0] == '#')
		{
			s = s.Slice(1, s.Length - 1);
		}
		if (s.Length != 6 || !uint.TryParse(s, NumberStyles.HexNumber, null, out var result))
		{
			return false;
		}
		color = new RgbColor((byte)(result >> 16), (byte)(result >> 8), (byte)result);
		return true;
	}
}
