using System;

namespace MoveWindows.Core;

[Flags]
public enum MoveButtons : uint
{
	None = 0u,
	Triangle = 0x10u,
	Circle = 0x20u,
	Cross = 0x40u,
	Square = 0x80u,
	Select = 0x100u,
	Start = 0x800u,
	Ps = 0x10000u,
	Move = 0x80000u,
	Trigger = 0x100000u
}
