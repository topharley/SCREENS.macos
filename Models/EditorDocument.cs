namespace Screens.Maui.Models;

public sealed class EditorDocument
{
	private readonly List<Annotation> _annotations = [];
	private readonly Stack<List<Annotation>> _undoStack = [];
	private readonly Stack<List<Annotation>> _redoStack = [];

	public IReadOnlyList<Annotation> Annotations => _annotations;

	public byte[]? ScreenshotBytes { get; private set; }

	public SizeF ScreenshotSize { get; private set; }

	public bool HasScreenshot => ScreenshotBytes is not null;

	public bool CanUndo => _undoStack.Count > 0;

	public bool CanRedo => _redoStack.Count > 0;

	public void LoadScreenshot(byte[] pngBytes, SizeF screenshotSize)
	{
		ScreenshotBytes = pngBytes;
		ScreenshotSize = screenshotSize;
		_annotations.Clear();
		_undoStack.Clear();
		_redoStack.Clear();
	}

	public void Commit(Annotation annotation)
	{
		PushUndoSnapshot();
		_annotations.Add(annotation);
		_redoStack.Clear();
	}

	public bool EraseAt(PointF point, float tolerance)
	{
		for (var index = _annotations.Count - 1; index >= 0; index--)
		{
			if (_annotations[index].Hits(point, tolerance))
			{
				PushUndoSnapshot();
				_annotations.RemoveAt(index);
				_redoStack.Clear();
				return true;
			}
		}

		return false;
	}

	public void ClearAnnotations()
	{
		if (_annotations.Count == 0)
		{
			return;
		}

		PushUndoSnapshot();
		_annotations.Clear();
		_redoStack.Clear();
	}

	public void Undo()
	{
		if (_undoStack.Count == 0)
		{
			return;
		}

		_redoStack.Push(CloneAnnotations(_annotations));
		Restore(_undoStack.Pop());
	}

	public void Redo()
	{
		if (_redoStack.Count == 0)
		{
			return;
		}

		_undoStack.Push(CloneAnnotations(_annotations));
		Restore(_redoStack.Pop());
	}

	private void Restore(List<Annotation> snapshot)
	{
		_annotations.Clear();
		_annotations.AddRange(CloneAnnotations(snapshot));
	}

	private void PushUndoSnapshot()
	{
		_undoStack.Push(CloneAnnotations(_annotations));
	}

	private static List<Annotation> CloneAnnotations(IEnumerable<Annotation> annotations)
	{
		return annotations.Select(annotation => annotation.Clone()).ToList();
	}
}