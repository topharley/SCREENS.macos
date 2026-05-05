namespace Screens.Maui.Models;

public enum CaptureStatus
{
	Success,
	Cancelled,
	PermissionsRequired,
	Failed
}

public sealed class CaptureResult
{
	public static CaptureResult Cancelled() => new() { Status = CaptureStatus.Cancelled };

	public static CaptureResult PermissionDenied(string? message = null) => new()
	{
		Status = CaptureStatus.PermissionsRequired,
		ErrorMessage = message
	};

	public static CaptureResult Failure(string? message) => new()
	{
		Status = CaptureStatus.Failed,
		ErrorMessage = message
	};

	public static CaptureResult Success(byte[] pngBytes, SizeF pixelSize) => new()
	{
		Status = CaptureStatus.Success,
		PngBytes = pngBytes,
		PixelSize = pixelSize
	};

	public CaptureStatus Status { get; init; }

	public byte[]? PngBytes { get; init; }

	public SizeF PixelSize { get; init; }

	public string? ErrorMessage { get; init; }
}