namespace MoveWindows.Core;

public readonly record struct MoveOutputState(RgbColor Led, byte Rumble)
{
	public static MoveOutputState Off => new MoveOutputState(RgbColor.Black, 0);
}
