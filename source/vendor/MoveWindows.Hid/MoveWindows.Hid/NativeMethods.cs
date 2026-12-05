using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MoveWindows.Hid;

internal static class NativeMethods
{
	internal struct SpDeviceInterfaceData
	{
		internal int CbSize;

		internal Guid InterfaceClassGuid;

		internal int Flags;

		internal nuint Reserved;
	}

	internal struct SpDevInfoData
	{
		internal int CbSize;

		internal Guid ClassGuid;

		internal uint DevInst;

		internal nuint Reserved;
	}

	internal struct HidpCaps
	{
		internal ushort Usage;

		internal ushort UsagePage;

		internal ushort InputReportByteLength;

		internal ushort OutputReportByteLength;

		internal ushort FeatureReportByteLength;

		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
		internal ushort[] Reserved;

		internal ushort NumberLinkCollectionNodes;

		internal ushort NumberInputButtonCaps;

		internal ushort NumberInputValueCaps;

		internal ushort NumberInputDataIndices;

		internal ushort NumberOutputButtonCaps;

		internal ushort NumberOutputValueCaps;

		internal ushort NumberOutputDataIndices;

		internal ushort NumberFeatureButtonCaps;

		internal ushort NumberFeatureValueCaps;

		internal ushort NumberFeatureDataIndices;
	}

	internal const uint DigcfPresent = 2u;

	internal const uint DigcfDeviceInterface = 16u;

	internal const uint GenericRead = 2147483648u;

	internal const uint GenericWrite = 1073741824u;

	internal const uint FileShareRead = 1u;

	internal const uint FileShareWrite = 2u;

	internal const uint OpenExisting = 3u;

	internal const uint FileFlagOverlapped = 1073741824u;

	internal const int ErrorNoMoreItems = 259;

	[DllImport("hid.dll")]
	internal static extern void HidD_GetHidGuid(out Guid hidGuid);

	[DllImport("hid.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static extern bool HidD_GetFeature(SafeFileHandle device, [In][Out] byte[] reportBuffer, int reportBufferLength);

	[DllImport("hid.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static extern bool HidD_SetFeature(SafeFileHandle device, byte[] reportBuffer, int reportBufferLength);

	[DllImport("hid.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static extern bool HidD_SetOutputReport(SafeFileHandle device, byte[] reportBuffer, int reportBufferLength);

	[DllImport("hid.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static extern bool HidD_GetPreparsedData(SafeFileHandle device, out nint preparsedData);

	[DllImport("hid.dll")]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static extern bool HidD_FreePreparsedData(nint preparsedData);

	[DllImport("hid.dll")]
	internal static extern int HidP_GetCaps(nint preparsedData, out HidpCaps capabilities);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	internal static extern nint SetupDiGetClassDevs(ref Guid classGuid, string? enumerator, nint hwndParent, uint flags);

	[DllImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool SetupDiEnumDeviceInterfaces(nint deviceInfoSet, nint deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool SetupDiGetDeviceInterfaceDetail(nint deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData, nint detailData, uint detailDataSize, out uint requiredSize, ref SpDevInfoData deviceInfoData);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool SetupDiGetDeviceInstanceId(nint deviceInfoSet, ref SpDevInfoData deviceInfoData, char[] deviceInstanceId, int deviceInstanceIdSize, out int requiredSize);

	[DllImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool SetupDiDestroyDeviceInfoList(nint deviceInfoSet);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	internal static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, nint securityAttributes, uint creationDisposition, uint flagsAndAttributes, nint templateFile);

	internal static SafeFileHandle OpenHid(string path, bool overlapped, bool readWrite = true)
	{
		uint desiredAccess = (readWrite ? 3221225472u : 0u);
		return CreateFile(path, desiredAccess, 3u, IntPtr.Zero, 3u, overlapped ? 1073741824u : 0u, IntPtr.Zero);
	}
}
