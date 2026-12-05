using System.Numerics;
using MoveWindows.Core;

namespace MoveWindows.Hid;

public readonly record struct DecodedMoveReport(MoveButtons Buttons, byte Trigger, BatteryInfo Battery, Vector3 Accelerometer, Vector3 Gyroscope, Vector3? Magnetometer, ushort DeviceTimestamp, byte PacketSequence);
