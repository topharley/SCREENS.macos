namespace Screens.Maui.Services;

public interface IClipboardImageService
{
	Task CopyPngAsync(byte[] pngBytes);
}