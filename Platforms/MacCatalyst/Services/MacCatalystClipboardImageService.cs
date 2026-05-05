using Foundation;
using Screens.Maui.Services;
using UIKit;

namespace Screens.Maui.Platforms.MacCatalyst.Services;

public sealed class MacCatalystClipboardImageService : IClipboardImageService
{
	public Task CopyPngAsync(byte[] pngBytes)
	{
		using var data = NSData.FromArray(pngBytes);
		using var image = UIImage.LoadFromData(data);
		UIPasteboard.General.Image = image;
		return Task.CompletedTask;
	}
}
