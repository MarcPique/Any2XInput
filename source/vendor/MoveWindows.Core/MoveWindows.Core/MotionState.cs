using System.Numerics;

namespace MoveWindows.Core;

public readonly record struct MotionState(Quaternion Orientation, float PitchDegrees, float YawDegrees, float RollDegrees, Vector3 AccelerationG, Vector3 AngularVelocityDegrees, bool IsCalibrated)
{
	public static MotionState Identity => new MotionState(Quaternion.Identity, 0f, 0f, 0f, Vector3.Zero, Vector3.Zero, IsCalibrated: false);
}
