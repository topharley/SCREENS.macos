using System.Diagnostics;
using CoreGraphics;
using Foundation;
using Screens.Maui.Models;
using Screens.Maui.Services;
using UIKit;

namespace Screens.Maui.Platforms.MacCatalyst.Services;

public sealed class MacCatalystScreenCaptureService : IScreenCaptureService
{
	private const int MaxWidth = 1280;
	private const float JpegQuality = 0.85f;
	
	public async Task<CaptureResult> CaptureAreaAsync(CancellationToken cancellationToken)
	{
		var tempFile = Path.Combine(FileSystem.CacheDirectory, $"capture-{Guid.NewGuid():N}.png");
		var startInfo = new ProcessStartInfo("/usr/sbin/screencapture")
		{
			UseShellExecute = false,
			RedirectStandardError = true,
			RedirectStandardOutput = true
		};

		startInfo.ArgumentList.Add("-i");
		startInfo.ArgumentList.Add("-x");
		startInfo.ArgumentList.Add(tempFile);

		using var process = Process.Start(startInfo);
		if (process is null)
		{
			return CaptureResult.Failure("Unable to start macOS screencapture.");
		}

		await process.WaitForExitAsync(cancellationToken);
		var error = await process.StandardError.ReadToEndAsync(cancellationToken);

		if (!File.Exists(tempFile) || new FileInfo(tempFile).Length == 0)
		{
			if (error.Contains("not authorized", StringComparison.OrdinalIgnoreCase) || error.Contains("permission", StringComparison.OrdinalIgnoreCase))
			{
				return CaptureResult.PermissionDenied(error.Trim());
			}

			return process.ExitCode == 0 ? CaptureResult.Cancelled() : CaptureResult.Failure(string.IsNullOrWhiteSpace(error) ? "Capture cancelled or failed." : error.Trim());
		}

		var pngBytes = await File.ReadAllBytesAsync(tempFile, cancellationToken);
		File.Delete(tempFile);

		using var data = NSData.FromArray(pngBytes);
		using var originalImage = UIImage.LoadFromData(data);
		if (originalImage is null)
		{
			return CaptureResult.Failure("macOS returned an unreadable PNG image.");
		}

		using var resizedImage = ResizeImageIfNeeded(originalImage);
		var jpegBytes = CompressToJpeg(resizedImage, JpegQuality);
		
		return CaptureResult.Success(jpegBytes, new SizeF((float)resizedImage.Size.Width, (float)resizedImage.Size.Height));
	}
	
	private static UIImage ResizeImageIfNeeded(UIImage image)
	{
		if (image.Size.Width <= MaxWidth)
		{
			return image;
		}

		var scale = MaxWidth / (float)image.Size.Width;
		var newWidth = MaxWidth;
		var newHeight = (int)(image.Size.Height * scale);

		UIGraphics.BeginImageContext(new CGSize(newWidth, newHeight));
		try
		{
			image.Draw(new CGRect(0, 0, newWidth, newHeight));
			var resized = UIGraphics.GetImageFromCurrentImageContext();
			return resized ?? image;
		}
		finally
		{
			UIGraphics.EndImageContext();
		}
	}
	
	private static byte[] CompressToJpeg(UIImage image, float quality)
	{
		using var jpegData = image.AsJPEG(quality);
		if (jpegData is null)
		{
			throw new InvalidOperationException("Failed to compress image to JPEG.");
		}
		
		return jpegData.ToArray();
	}
}
