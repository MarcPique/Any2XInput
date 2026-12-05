using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MoveWindows.Core;

namespace MoveWindows.Hid;

public sealed class WindowsHidMoveDiscovery : IMoveDeviceDiscovery
{
	public const ushort SonyVendorId = 1356;

	public const ushort Zcm1ProductId = 981;

	public const ushort Zcm2ProductId = 3166;

	private readonly IAppLogger _log;

	public WindowsHidMoveDiscovery(IAppLogger? log = null)
	{
		_log = log ?? NullAppLogger.Instance;
	}

	public Task<IReadOnlyList<IMoveDevice>> FindAllAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		MoveModel model2;
		HidInterfaceRecord[] source = (from record in HidInterfaceEnumerator.EnumeratePresent()
			where TryGetModel(record.Path, out model2)
			select record).ToArray();
		List<IMoveDevice> list = new List<IMoveDevice>();
		foreach (HidInterfaceRecord item in source.Where((HidInterfaceRecord record) => record.Path.Contains("&col01#", StringComparison.OrdinalIgnoreCase)))
		{
			cancellationToken.ThrowIfCancellationRequested();
			TryGetModel(item.Path, out var model);
			ushort productId = (ushort)((model == MoveModel.Zcm2) ? 3166 : 981);
			string expectedFeaturePath = item.Path.Replace("&col01#", "&col02#", StringComparison.OrdinalIgnoreCase).Replace("&0000#", "&0001#", StringComparison.OrdinalIgnoreCase);
			string text = source.FirstOrDefault((HidInterfaceRecord candidate) => string.Equals(candidate.Path, expectedFeaturePath, StringComparison.OrdinalIgnoreCase))?.Path ?? expectedFeaturePath;
			MoveConnectionKind connection = ((!IsBluetoothHid(item.Path, item.InstanceId)) ? MoveConnectionKind.Usb : MoveConnectionKind.Bluetooth);
			string text2;
			try
			{
				text2 = WindowsHidMoveDevice.ReadPairingInfo(text, model, connection).ControllerAddress;
			}
			catch (Exception ex)
			{
				if (connection == MoveConnectionKind.Bluetooth)
				{
					// Windows keeps the paired Bluetooth HID interface registered while
					// the controller is powered down. An unreadable feature collection in
					// that state is not a new controller; skip it and let the next scan
					// acquire the real MAC address after the user presses PS.
					_log.Debug("WindowsHidMoveDiscovery", $"Paired Bluetooth endpoint is currently asleep: {item.InstanceId}. {ex.Message}");
					continue;
				}
				text2 = "pnp-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(item.InstanceId + item.Path))).Substring(0, 16).ToLowerInvariant();
				_log.Warning("WindowsHidMoveDiscovery", $"Feature address unavailable for {item.InstanceId}; using stable PnP fallback {text2}.", ex);
			}
			MoveDeviceInfo info = new MoveDeviceInfo(text2, text2, model, 1356, productId, connection, (model == MoveModel.Zcm2) ? "Sony PS Move ZCM2" : "Sony PS Move ZCM1", item.Path, text, item.InstanceId);
			list.Add(new WindowsHidMoveDevice(info, _log));
		}
		return Task.FromResult((IReadOnlyList<IMoveDevice>)list);
	}

	public static bool TryGetModel(string path, out MoveModel model)
	{
		model = MoveModel.Unknown;
		bool num = path.Contains("vid_054c", StringComparison.OrdinalIgnoreCase);
		bool flag = path.Contains("vid&0002054c", StringComparison.OrdinalIgnoreCase);
		if (!num && !flag)
		{
			return false;
		}
		if (path.Contains("pid_03d5", StringComparison.OrdinalIgnoreCase) || path.Contains("pid&03d5", StringComparison.OrdinalIgnoreCase))
		{
			model = MoveModel.Zcm1;
			return true;
		}
		if (path.Contains("pid_0c5e", StringComparison.OrdinalIgnoreCase) || path.Contains("pid&0c5e", StringComparison.OrdinalIgnoreCase))
		{
			model = MoveModel.Zcm2;
			return true;
		}
		return false;
	}

	private static bool IsBluetoothHid(string path, string instanceId)
	{
		if (!path.Contains("{00001124-0000-1000-8000-00805f9b34fb}", StringComparison.OrdinalIgnoreCase) && !instanceId.Contains("{00001124-0000-1000-8000-00805f9b34fb}", StringComparison.OrdinalIgnoreCase))
		{
			return path.Contains("vid&0002054c", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
