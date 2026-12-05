using System;
using System.Buffers.Binary;
using System.Numerics;
using MoveWindows.Core;

namespace MoveWindows.Hid;

public static class PsMoveReportParser
{
	public const byte InputReportId = 1;

	public const int Zcm1MinimumLength = 44;

	public const int Zcm2MinimumLength = 44;

	public static bool TryParse(ReadOnlySpan<byte> report, MoveModel model, out DecodedMoveReport decoded)
	{
		decoded = default(DecodedMoveReport);
		bool flag = (uint)(model - 1) <= 1u;
		if (!flag || report.Length < 44 || report[0] != 1)
		{
			return false;
		}
		uint buttons = (uint)(report[2] | (report[1] << 8) | ((report[3] & 1) << 16) | ((report[4] & 0xF0) << 13));
		byte trigger = ((model == MoveModel.Zcm1) ? ((byte)((report[5] + report[6]) / 2)) : report[5]);
		Vector3 accelerometer = ((model == MoveModel.Zcm1) ? AverageOffsetBinary(report, 13, 19) : SignedVector(report, 13));
		Vector3 gyroscope = ((model == MoveModel.Zcm1) ? AverageOffsetBinary(report, 25, 31) : SignedVector(report, 25));
		Vector3? magnetometer = ((model == MoveModel.Zcm1) ? new Vector3?(DecodeMagnetometer(report)) : ((Vector3?)null));
		byte b = ((model == MoveModel.Zcm1) ? report[43] : report[40]);
		ushort deviceTimestamp = (ushort)((report[11] << 8) | b);
		decoded = new DecodedMoveReport((MoveButtons)buttons, trigger, BatteryInfo.FromPsMoveCode(report[12]), accelerometer, gyroscope, magnetometer, deviceTimestamp, (byte)(report[4] & 0xF));
		return true;
	}

	private static Vector3 AverageOffsetBinary(ReadOnlySpan<byte> data, int first, int second)
	{
		return new Vector3((float)(ReadOffsetBinary(data, first) + ReadOffsetBinary(data, second)) / 2f, (float)(ReadOffsetBinary(data, first + 2) + ReadOffsetBinary(data, second + 2)) / 2f, (float)(ReadOffsetBinary(data, first + 4) + ReadOffsetBinary(data, second + 4)) / 2f);
	}

	private static int ReadOffsetBinary(ReadOnlySpan<byte> data, int offset)
	{
		return BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset, 2)) - 32768;
	}

	private static Vector3 SignedVector(ReadOnlySpan<byte> data, int offset)
	{
		return new Vector3(BinaryPrimitives.ReadInt16LittleEndian(data.Slice(offset, 2)), BinaryPrimitives.ReadInt16LittleEndian(data.Slice(offset + 2, 2)), BinaryPrimitives.ReadInt16LittleEndian(data.Slice(offset + 4, 2)));
	}

	private static Vector3 DecodeMagnetometer(ReadOnlySpan<byte> data)
	{
		int num = DecodeSigned12(((data[38] & 0xF) << 8) | data[39]);
		int num2 = DecodeSigned12((data[40] << 4) | ((data[41] & 0xF0) >> 4));
		int num3 = DecodeSigned12(((data[41] & 0xF) << 8) | data[42]);
		return new Vector3(num, num2, num3);
	}

	private static int DecodeSigned12(int value)
	{
		if ((value & 0x800) == 0)
		{
			return value;
		}
		return value - 4096;
	}
}
