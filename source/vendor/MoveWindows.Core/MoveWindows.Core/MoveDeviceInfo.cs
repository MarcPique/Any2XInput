namespace MoveWindows.Core;

public sealed record MoveDeviceInfo(string StableId, string Serial, MoveModel Model, ushort VendorId, ushort ProductId, MoveConnectionKind Connection, string DisplayName, string InputPath, string? FeaturePath, string? DeviceInstanceId = null, string? Firmware = null);
