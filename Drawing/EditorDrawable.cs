using Screens.Maui.Models;

namespace Screens.Maui.Drawing;

public sealed class EditorDrawable : IDrawable
{
	private readonly EditorDocument _document;

	public EditorDrawable(EditorDocument document)
	{
		_document = document;
	}

	public Annotation? PreviewAnnotation { get; set; }

	public void Draw(ICanvas canvas, RectF dirtyRect)
	{
		foreach (var annotation in _document.Annotations)
		{
			annotation.Draw(canvas);
		}

		PreviewAnnotation?.Draw(canvas);
	}
}