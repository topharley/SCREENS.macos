namespace Screens.Maui.Services;

public interface IFileSaveService
{
	Task<string?> SavePngAsync(byte[] pngBytes, string suggestedFileName);
}