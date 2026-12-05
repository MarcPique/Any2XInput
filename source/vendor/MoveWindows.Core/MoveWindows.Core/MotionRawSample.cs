using System;
using System.Numerics;

namespace MoveWindows.Core;

public readonly record struct MotionRawSample(Vector3 Accelerometer, Vector3 Gyroscope, Vector3? Magnetometer, ushort DeviceTimestamp, DateTimeOffset HostTimestamp);
