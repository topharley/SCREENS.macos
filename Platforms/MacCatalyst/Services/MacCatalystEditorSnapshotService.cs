using Screens.Maui.Services;
using UIKit;

namespace Screens.Maui.Platforms.MacCatalyst.Services;

public sealed class MacCatalystEditorSnapshotService : IEditorSnapshotService
{
	public Task<byte[]> CapturePngAsync(IView view)
	{
		if (view.Handler?.PlatformView is not UIView nativeView)
		{
			throw new InvalidOperationException("The editor view is not attached to a native Mac Catalyst view.");
		}

		var size = nativeView.Bounds.Size;
		var renderer = new UIGraphicsImageRenderer(size);
		using var image = renderer.CreateImage(_ =>
		{
			nativeView.DrawViewHierarchy(nativeView.Bounds, true);
		});
		using var data = image.AsPNG();
		if (data is null)
		{
			throw new InvalidOperationException("The native view snapshot did not produce PNG data.");
		}

		return Task.FromResult(data.ToArray());
	}
}
