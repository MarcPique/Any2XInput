namespace MoveWindows.Core;

public readonly record struct BatteryInfo(int? Percent, MoveBatteryStatus Status, byte RawCode)
{
	public string DisplayText => Status switch
	{
		MoveBatteryStatus.Charging => "Charging",
		MoveBatteryStatus.Charged => "100%",
		MoveBatteryStatus.Discharging => RawCode switch
		{
			0 => "<20%",
			1 => "20–39%",
			2 => "40–59%",
			3 => "60–79%",
			4 => "80–99%",
			5 => "100%",
			_ => (!Percent.HasValue) ? "Unknown" : $"≈{Percent}%",
		},
		_ => "Unknown",
	};

	public bool IsBatterySaverActive => Status == MoveBatteryStatus.Discharging && RawCode <= 2;

	public byte LedBrightnessCap => (byte)(Status == MoveBatteryStatus.Discharging ? RawCode switch
	{
		0 => 64,
		1 => 112,
		2 => 160,
		_ => byte.MaxValue,
	} : byte.MaxValue);

	public byte RumbleCap => (byte)(Status == MoveBatteryStatus.Discharging ? RawCode switch
	{
		0 => 80,
		1 => 128,
		2 => 192,
		_ => byte.MaxValue,
	} : byte.MaxValue);

	public static BatteryInfo FromPsMoveCode(byte code)
	{
		return code switch
		{
			0 => new BatteryInfo(0, MoveBatteryStatus.Discharging, code),
			1 => new BatteryInfo(20, MoveBatteryStatus.Discharging, code),
			2 => new BatteryInfo(40, MoveBatteryStatus.Discharging, code),
			3 => new BatteryInfo(60, MoveBatteryStatus.Discharging, code),
			4 => new BatteryInfo(80, MoveBatteryStatus.Discharging, code),
			5 => new BatteryInfo(100, MoveBatteryStatus.Discharging, code),
			238 => new BatteryInfo(null, MoveBatteryStatus.Charging, code),
			239 => new BatteryInfo(100, MoveBatteryStatus.Charged, code),
			_ => new BatteryInfo(null, MoveBatteryStatus.Unknown, code),
		};
	}
}
