using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MoveWindows.Hid;

internal static class HidInterfaceEnumerator
{
	private static readonly nint InvalidHandleValue = new IntPtr(-1);

	internal static IReadOnlyList<HidInterfaceRecord> EnumeratePresent()
	{
		NativeMethods.HidD_GetHidGuid(out var hidGuid);
		nint num = NativeMethods.SetupDiGetClassDevs(ref hidGuid, null, IntPtr.Zero, 18u);
		if (num == InvalidHandleValue)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to enumerate HID interfaces.");
		}
		List<HidInterfaceRecord> list = new List<HidInterfaceRecord>();
		try
		{
			uint num2 = 0u;
			while (true)
			{
				NativeMethods.SpDeviceInterfaceData deviceInterfaceData = new NativeMethods.SpDeviceInterfaceData
				{
					CbSize = Marshal.SizeOf<NativeMethods.SpDeviceInterfaceData>()
				};
				if (!NativeMethods.SetupDiEnumDeviceInterfaces(num, IntPtr.Zero, ref hidGuid, num2, ref deviceInterfaceData))
				{
					break;
				}
				NativeMethods.SpDevInfoData deviceInfoData = new NativeMethods.SpDevInfoData
				{
					CbSize = Marshal.SizeOf<NativeMethods.SpDevInfoData>()
				};
				NativeMethods.SetupDiGetDeviceInterfaceDetail(num, ref deviceInterfaceData, IntPtr.Zero, 0u, out var requiredSize, ref deviceInfoData);
				nint num3 = Marshal.AllocHGlobal(checked((int)requiredSize));
				try
				{
					Marshal.WriteInt32(num3, (IntPtr.Size == 8) ? 8 : 6);
					if (!NativeMethods.SetupDiGetDeviceInterfaceDetail(num, ref deviceInterfaceData, num3, requiredSize, out var _, ref deviceInfoData))
					{
						throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to read HID interface details.");
					}
					string path = Marshal.PtrToStringUni(IntPtr.Add(num3, 4)) ?? string.Empty;
					char[] array = new char[1024];
					string text;
					if (!NativeMethods.SetupDiGetDeviceInstanceId(num, ref deviceInfoData, array, array.Length, out var _))
					{
						text = string.Empty;
					}
					else
					{
						int num4 = Array.IndexOf(array, '\0');
						text = new string(array, 0, (num4 >= 0) ? num4 : array.Length);
					}
					string instanceId = text;
					list.Add(new HidInterfaceRecord(path, instanceId));
				}
				finally
				{
					Marshal.FreeHGlobal(num3);
				}
				num2++;
			}
			int lastWin32Error = Marshal.GetLastWin32Error();
			if (lastWin32Error != 259)
			{
				throw new Win32Exception(lastWin32Error, "Unable to enumerate a HID interface.");
			}
			return list;
		}
		finally
		{
			NativeMethods.SetupDiDestroyDeviceInfoList(num);
		}
	}
}
