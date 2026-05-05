namespace Screens.Maui.Services;

public interface IEditorSnapshotService
{
	Task<byte[]> CapturePngAsync(IView view);
}