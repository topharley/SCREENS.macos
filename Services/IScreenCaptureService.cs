using Screens.Maui.Models;

namespace Screens.Maui.Services;

public interface IScreenCaptureService
{
	Task<CaptureResult> CaptureAreaAsync(CancellationToken cancellationToken);
}