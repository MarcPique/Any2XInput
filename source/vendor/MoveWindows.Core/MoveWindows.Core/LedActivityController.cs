using System;

namespace MoveWindows.Core;

public sealed class LedActivityController
{
	public DateTimeOffset LastActivity { get; private set; }

	public bool IsOn { get; private set; }

	public LedActivityController(DateTimeOffset connectedAt)
	{
		LastActivity = connectedAt;
		IsOn = true;
	}

	public bool RegisterButtons(MoveButtons buttons, DateTimeOffset timestamp)
	{
		if (buttons == MoveButtons.None)
		{
			return false;
		}
		LastActivity = timestamp;
		if (IsOn)
		{
			return false;
		}
		IsOn = true;
		return true;
	}

	public bool UpdateIdle(DateTimeOffset now, bool autoOff, TimeSpan timeout)
	{
		if (!autoOff || !IsOn || now - LastActivity < timeout)
		{
			return false;
		}
		IsOn = false;
		return true;
	}

	public bool SetPower(bool isOn, DateTimeOffset timestamp)
	{
		if (isOn)
		{
			LastActivity = timestamp;
		}
		if (IsOn == isOn)
		{
			return false;
		}
		IsOn = isOn;
		return true;
	}

	public bool NeedsRefresh(DateTimeOffset now, DateTimeOffset lastOutput, TimeSpan interval)
	{
		if (IsOn)
		{
			return now - lastOutput >= interval;
		}
		return false;
	}

	public static RgbColor ApplyBrightness(RgbColor color, byte brightness)
	{
		return new RgbColor(Scale(color.R, brightness), Scale(color.G, brightness), Scale(color.B, brightness));
	}

	public static RgbColor SmoothRainbow(DateTimeOffset timestamp, TimeSpan cycle)
	{
		double num = Math.Max(1000.0, cycle.TotalMilliseconds);
		double num2 = ((double)timestamp.ToUnixTimeMilliseconds() % num + num) % num / num * 6.0;
		int num3 = (int)Math.Floor(num2);
		byte b = (byte)Math.Round((num2 - (double)num3) * 255.0);
		byte b2 = (byte)(255 - b);
		return num3 switch
		{
			0 => new RgbColor(byte.MaxValue, b, 0),
			1 => new RgbColor(b2, byte.MaxValue, 0),
			2 => new RgbColor(0, byte.MaxValue, b),
			3 => new RgbColor(0, b2, byte.MaxValue),
			4 => new RgbColor(b, 0, byte.MaxValue),
			_ => new RgbColor(byte.MaxValue, 0, b2),
		};
	}

	private static byte Scale(byte component, byte brightness)
	{
		return (byte)((component * brightness + 127) / 255);
	}
}
