using System;

namespace MoveWindows.Core;

public sealed record MoveControllerState(string StableId, long Sequence, DateTimeOffset Timestamp, MoveButtons Buttons, byte Trigger, BatteryInfo Battery, MotionRawSample Motion, MoveConnectionKind Connection, double PollingRateHz, double EstimatedLatencyMs, long DroppedPackets)
{
	public bool IsPressed(MoveButtons button)
	{
		return (Buttons & button) != 0;
	}
}
