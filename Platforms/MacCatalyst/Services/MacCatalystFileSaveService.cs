using System.Diagnostics;
using Screens.Maui.Services;

namespace Screens.Maui.Platforms.MacCatalyst.Services;

public sealed class MacCatalystFileSaveService : IFileSaveService
{
	public async Task<string?> SavePngAsync(byte[] pngBytes, string suggestedFileName)
	{
		var chosenPath = await PromptSavePathAsync(suggestedFileName);
		if (string.IsNullOrWhiteSpace(chosenPath))
		{
			return null;
		}

		await File.WriteAllBytesAsync(chosenPath, pngBytes);
		return chosenPath;
	}

	private static async Task<string?> PromptSavePathAsync(string suggestedFileName)
	{
		var escapedName = suggestedFileName.Replace("\\", "\\\\").Replace("\"", "\\\"");
		var script = $"POSIX path of (choose file name with prompt \"Save screenshot as\" default name \"{escapedName}\")";

		var startInfo = new ProcessStartInfo("/usr/bin/osascript")
		{
			UseShellExecute = false,
			RedirectStandardError = true,
			RedirectStandardOutput = true
		};

		startInfo.ArgumentList.Add("-e");
		startInfo.ArgumentList.Add(script);

		using var process = Process.Start(startInfo);
		if (process is null)
		{
			return null;
		}

		var output = await process.StandardOutput.ReadToEndAsync();
		await process.WaitForExitAsync();

		if (process.ExitCode != 0)
		{
			return null;
		}

		return output.Trim();
	}
}