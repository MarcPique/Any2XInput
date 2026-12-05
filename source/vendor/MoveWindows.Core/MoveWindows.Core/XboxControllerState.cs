namespace MoveWindows.Core;

public readonly record struct XboxControllerState(XboxButtons Buttons, byte LeftTrigger, byte RightTrigger, short LeftX, short LeftY, short RightX, short RightY)
{
	public static XboxControllerState Neutral => new XboxControllerState(XboxButtons.None, 0, 0, 0, 0, 0, 0);
}
