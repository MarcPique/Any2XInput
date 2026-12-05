using System;
using System.IO;
using System.Linq;

namespace MoveWindows.Core;

public sealed class AppPaths
{
	private readonly string? _legacyData;

	private readonly string? _legacyLogs;
	public string Root { get; }

	public string Data { get; }

	public string Profiles { get; }

	public string Controllers { get; }

	public string Calibration { get; }

	public string CombinedControllers { get; }

	public string Logs { get; }

	public string Drivers { get; }

	public string ThirdParty { get; }

	public string SettingsFile => Path.Combine(Data, "Settings.json");

	public string MainLog => Path.Combine(Logs, "MoveWindows.log");

	public AppPaths(string? root = null)
		: this(root, useUserData: false)
	{
	}

	public AppPaths(string? root, bool useUserData)
	{
		Root = Path.GetFullPath(root ?? AppContext.BaseDirectory);
		string storageRoot = Root;
		if (useUserData)
		{
			string? configuredStorageRoot = Environment.GetEnvironmentVariable("MOVEWINDOWS_DATA_ROOT");
			storageRoot = string.IsNullOrWhiteSpace(configuredStorageRoot)
				? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoveWindows")
				: Path.GetFullPath(configuredStorageRoot);
			_legacyData = Path.Combine(Root, "Data");
			_legacyLogs = Path.Combine(Root, "Logs");
		}
		Data = Path.Combine(storageRoot, "Data");
		Profiles = Path.Combine(Data, "Profiles");
		Controllers = Path.Combine(Data, "Controllers");
		Calibration = Path.Combine(Data, "Calibration");
		CombinedControllers = Path.Combine(Data, "CombinedControllers");
		Logs = Path.Combine(storageRoot, "Logs");
		Drivers = Path.Combine(Root, "Drivers");
		ThirdParty = Path.Combine(Root, "ThirdParty");
	}

	public void EnsureCreated()
	{
		MigrateLegacyFiles();
		string[] array = new string[8] { Data, Profiles, Controllers, Calibration, CombinedControllers, Logs, Drivers, ThirdParty };
		for (int i = 0; i < array.Length; i++)
		{
			Directory.CreateDirectory(array[i]);
		}
	}

	private void MigrateLegacyFiles()
	{
		if (_legacyData != null && Directory.Exists(_legacyData) && !PathsEqual(_legacyData, Data))
		{
			CopyMissing(_legacyData, Data);
		}
		if (_legacyLogs != null && Directory.Exists(_legacyLogs) && !PathsEqual(_legacyLogs, Logs))
		{
			CopyMissing(_legacyLogs, Logs);
		}
	}

	private static void CopyMissing(string source, string destination)
	{
		foreach (string sourceFile in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
		{
			string relative = Path.GetRelativePath(source, sourceFile);
			string destinationFile = Path.Combine(destination, relative);
			if (File.Exists(destinationFile))
			{
				continue;
			}
			Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
			File.Copy(sourceFile, destinationFile, overwrite: false);
		}
	}

	private static bool PathsEqual(string left, string right)
	{
		return string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
	}

	public static string SafeIdentityFileName(string identity)
	{
		return string.Concat(from ch in identity.ToLowerInvariant()
			select (!char.IsLetterOrDigit(ch)) ? '_' : ch);
	}
}
