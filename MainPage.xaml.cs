using System.Diagnostics;
using Screens.Maui.Drawing;
using Screens.Maui.Models;
using Screens.Maui.Services;

namespace Screens.Maui;

public partial class MainPage
{
	private static readonly int[] StrokeWidths = [3, 5, 7, 10, 12];

	private readonly IScreenCaptureService _screenCaptureService;
	private readonly IClipboardImageService _clipboardImageService;
	private readonly IFileSaveService _fileSaveService;
	private readonly IEditorSnapshotService _editorSnapshotService;
	private readonly EditorDocument _document = new();
	private readonly EditorDrawable _drawable;

	private EditorTool _selectedTool = EditorTool.Arrow;
	private Color _selectedColor = Color.FromArgb("#D23B3B");
	private Annotation? _previewAnnotation;
	private List<PointF> _activeStroke = [];
	private PointF? _dragStart;

	private float CurrentStrokeWidth => WidthPicker.SelectedIndex >= 0 ? StrokeWidths[WidthPicker.SelectedIndex] : StrokeWidths[0];

	public MainPage(
		IScreenCaptureService screenCaptureService,
		IClipboardImageService clipboardImageService,
		IFileSaveService fileSaveService,
		IEditorSnapshotService editorSnapshotService)
	{
		InitializeComponent();
		_screenCaptureService = screenCaptureService;
		_clipboardImageService = clipboardImageService;
		_fileSaveService = fileSaveService;
		_editorSnapshotService = editorSnapshotService;
		_drawable = new EditorDrawable(_document);
		OverlayView.Drawable = _drawable;
		WidthPicker.ItemsSource = StrokeWidths.Select(width => $"{width} px").ToList();
		WidthPicker.SelectedIndex = 0;
		UpdateEditorState();

		// Обрабатываем результат начального захвата из MauiProgram
		if (MauiProgram.InitialCaptureResult is { Status: CaptureStatus.Success } captureResult)
		{
			LoadScreenshot(captureResult);
		}
	}

	private async void OnCaptureClicked(object? sender, EventArgs e)
	{
		await ExecuteCaptureAsync();
	}

	public async Task ExecuteCaptureAsync()
	{
		var capture = await CaptureAreaAsync();
		await PresentCaptureResultAsync(capture);
	}

	private async Task<CaptureResult> CaptureAreaAsync()
	{
		StatusLabel.Text = "Waiting for macOS capture overlay...";
		return await _screenCaptureService.CaptureAreaAsync(CancellationToken.None);
	}

	private async Task PresentCaptureResultAsync(CaptureResult capture)
	{
		if (capture.Status == CaptureStatus.Cancelled)
		{
			StatusLabel.Text = "Capture cancelled.";
			await CloseApplicationAsync();
			return;
		}

		if (capture.Status == CaptureStatus.PermissionsRequired)
		{
			StatusLabel.Text = "Screen Recording permission is required.";
			await DisplayAlertAsync("Screen Recording Required", "Allow Screen Recording for Screens in System Settings and try again.", "OK");
			return;
		}

		if (capture.Status != CaptureStatus.Success || capture.PngBytes is null)
		{
			StatusLabel.Text = capture.ErrorMessage ?? "Capture failed.";
			await DisplayAlertAsync("Capture Failed", capture.ErrorMessage ?? "macOS did not return an image.", "OK");
			return;
		}

		LoadScreenshot(capture);
	}

	private async void OnCopyClicked(object? sender, EventArgs e)
	{
		await ExecuteCopyAsync();
	}

	public async Task ExecuteCopyAsync()
	{
		var pngBytes = await ExportCurrentPngAsync();
		if (pngBytes is null)
		{
			return;
		}

		await _clipboardImageService.CopyPngAsync(pngBytes);
		StatusLabel.Text = "PNG copied to the clipboard.";
		await CloseApplicationAsync();
	}

	private async void OnSaveClicked(object? sender, EventArgs e)
	{
		await ExecuteSaveAsync();
	}

	public async Task ExecuteSaveAsync()
	{
		var pngBytes = await ExportCurrentPngAsync();
		if (pngBytes is null)
		{
			return;
		}

		var filePath = await _fileSaveService.SavePngAsync(pngBytes, BuildSuggestedFileName());
		if (string.IsNullOrWhiteSpace(filePath))
		{
			StatusLabel.Text = "Save cancelled.";
			return;
		}

		StatusLabel.Text = $"Saved to {Path.GetFileName(filePath)}.";
		await CloseApplicationAsync();
	}

	private void OnToolButtonClicked(object? sender, EventArgs e)
	{
		if (sender is not ImageButton button || button.CommandParameter is not string value)
		{
			return;
		}

		_selectedTool = Enum.Parse<EditorTool>(value);
		_previewAnnotation = null;
		ResetInteraction();
		UpdateEditorState();
		StatusLabel.Text = $"Active tool: {button.AutomationId}.";
	}

	private void OnWidthPresetChanged(object? sender, EventArgs e)
	{
		if (WidthPicker.SelectedIndex < 0)
		{
			return;
		}

		StrokeLabel.Text = $"{StrokeWidths[WidthPicker.SelectedIndex]} px";
		StatusLabel.Text = $"Stroke width: {StrokeWidths[WidthPicker.SelectedIndex]} px.";
	}

	private void OnFontSizeChanged(object? sender, ValueChangedEventArgs e)
	{
		FontSizeLabel.Text = $"{Math.Round(e.NewValue)} pt";
	}

	private void OnColorClicked(object? sender, EventArgs e)
	{
		if (sender is Button button && button.CommandParameter is string value)
		{
			_selectedColor = Color.FromArgb(value);
			UpdateEditorState();
			StatusLabel.Text = "Color changed.";
		}
	}

	private void OnUndoClicked(object? sender, EventArgs e)
	{
		_document.Undo();
		UpdateEditorState();
	}

	private void OnRedoClicked(object? sender, EventArgs e)
	{
		_document.Redo();
		UpdateEditorState();
	}

	private async void OnCanvasStartInteraction(object? sender, TouchEventArgs e)
	{
		var point = GetInteractionPoint(e);
		if (point is null || !_document.HasScreenshot)
		{
			return;
		}

		if (_selectedTool == EditorTool.Text)
		{
			var text = await DisplayPromptAsync("Add Text", "Annotation text", accept: "Insert", cancel: "Cancel", maxLength: 160);
			if (!string.IsNullOrWhiteSpace(text))
			{
				_document.Commit(new TextAnnotation(point.Value, text.Trim(), _selectedColor, (float)FontSizeSlider.Value));
				UpdateEditorState();
			}
			return;
		}

		if (_selectedTool == EditorTool.Eraser)
		{
			if (_document.EraseAt(point.Value, MathF.Max(12, CurrentStrokeWidth * 2)))
			{
				UpdateEditorState();
			}
			return;
		}

		_dragStart = point;
		_activeStroke = [point.Value];
	}

	private void OnCanvasDragInteraction(object? sender, TouchEventArgs e)
	{
		var point = GetInteractionPoint(e);
		if (point is null || _dragStart is null)
		{
			return;
		}

		if (_selectedTool is EditorTool.Pen or EditorTool.Highlight)
		{
			_activeStroke.Add(point.Value);
			_previewAnnotation = BuildFreehandAnnotation([.. _activeStroke]);
		}
		else
		{
			_previewAnnotation = BuildShapeAnnotation(_dragStart.Value, point.Value);
		}

		_drawable.PreviewAnnotation = _previewAnnotation;
		OverlayView.Invalidate();
	}

	private void OnCanvasEndInteraction(object? sender, TouchEventArgs e)
	{
		var point = GetInteractionPoint(e);
		if (point is null || _dragStart is null)
		{
			ResetInteraction();
			return;
		}

		Annotation? finalAnnotation = _selectedTool is EditorTool.Pen or EditorTool.Highlight
			? BuildFreehandAnnotation([.. _activeStroke, point.Value])
			: BuildShapeAnnotation(_dragStart.Value, point.Value);

		if (finalAnnotation is not null)
		{
			_document.Commit(finalAnnotation);
		}

		ResetInteraction();
		UpdateEditorState();
	}

	private void LoadScreenshot(CaptureResult capture)
	{
		_document.LoadScreenshot(capture.PngBytes!, capture.PixelSize);
		ScreenshotImage.Source = ImageSource.FromStream(() => new MemoryStream(capture.PngBytes!));
		CanvasHost.WidthRequest = capture.PixelSize.Width;
		CanvasHost.HeightRequest = capture.PixelSize.Height;
		ScreenshotImage.WidthRequest = capture.PixelSize.Width;
		ScreenshotImage.HeightRequest = capture.PixelSize.Height;
		OverlayView.WidthRequest = capture.PixelSize.Width;
		OverlayView.HeightRequest = capture.PixelSize.Height;
		EditorSurface.WidthRequest = capture.PixelSize.Width + 16;
		EditorSurface.HeightRequest = capture.PixelSize.Height + 16;
		StatusLabel.Text = $"Loaded {capture.PixelSize.Width:0} x {capture.PixelSize.Height:0} screenshot.";
		UpdateEditorState();
	}

	private async Task<byte[]?> ExportCurrentPngAsync()
	{
		if (!_document.HasScreenshot)
		{
			return null;
		}

		try
		{
			return await _editorSnapshotService.CapturePngAsync(CanvasHost);
		}
		catch (Exception ex)
		{
			Debug.WriteLine(ex);
			await DisplayAlertAsync("Export Failed", "The editor view could not be rendered into a PNG file.", "OK");
			return null;
		}
	}

	private Annotation? BuildShapeAnnotation(PointF start, PointF end)
	{
		return _selectedTool switch
		{
			EditorTool.Line => new LineAnnotation(start, end, _selectedColor, CurrentStrokeWidth),
			EditorTool.Arrow => new ArrowAnnotation(start, end, _selectedColor, CurrentStrokeWidth),
			EditorTool.Rectangle => new RectangleAnnotation(RectF.FromLTRB(start.X, start.Y, end.X, end.Y), _selectedColor, CurrentStrokeWidth),
			EditorTool.Ellipse => new EllipseAnnotation(RectF.FromLTRB(start.X, start.Y, end.X, end.Y), _selectedColor, CurrentStrokeWidth),
			EditorTool.Blur => new BlurAnnotation(RectF.FromLTRB(start.X, start.Y, end.X, end.Y)),
			_ => null
		};
	}

	private Annotation BuildFreehandAnnotation(IReadOnlyList<PointF> points)
	{
		if (_selectedTool == EditorTool.Highlight)
		{
			return new FreehandAnnotation(points, _selectedColor.WithAlpha(0.35f), MathF.Max(10, CurrentStrokeWidth + 6));
		}

		return new FreehandAnnotation(points, _selectedColor, CurrentStrokeWidth);
	}

	private static PointF? GetInteractionPoint(TouchEventArgs e)
	{
		if (e.Touches is null || e.Touches.Length == 0)
		{
			return null;
		}

		return e.Touches[0];
	}

	private void ResetInteraction()
	{
		_dragStart = null;
		_activeStroke.Clear();
		_previewAnnotation = null;
		_drawable.PreviewAnnotation = null;
		OverlayView.Invalidate();
	}

	private void UpdateEditorState()
	{
		UndoButton.IsEnabled = _document.CanUndo;
		RedoButton.IsEnabled = _document.CanRedo;
		CopyButton.IsEnabled = _document.HasScreenshot;
		SaveButton.IsEnabled = _document.HasScreenshot;
		_drawable.PreviewAnnotation = _previewAnnotation;
		UpdateToolButtonStates();
		UpdateColorButtonStates();
		OverlayView.Invalidate();
	}

	private void UpdateToolButtonStates()
	{
		var toolButtons = new Dictionary<ImageButton, EditorTool>
		{
			[ArrowToolButton] = EditorTool.Arrow,
			[PenToolButton] = EditorTool.Pen,
			[RectToolButton] = EditorTool.Rectangle,
			[LineToolButton] = EditorTool.Line,
			[EraserToolButton] = EditorTool.Eraser,
			[HighlightToolButton] = EditorTool.Highlight,
			[BlurToolButton] = EditorTool.Blur,
			[TextToolButton] = EditorTool.Text,
			[EllipseToolButton] = EditorTool.Ellipse
		};

		foreach (var pair in toolButtons)
		{
			pair.Key.BackgroundColor = pair.Value == _selectedTool ? Color.FromArgb("#CDD7DA") : Color.FromArgb("#E6DED0");
			pair.Key.BorderColor = pair.Value == _selectedTool ? Color.FromArgb("#173039") : Color.FromArgb("#D4CCBE");
			pair.Key.BorderWidth = pair.Value == _selectedTool ? 2 : 1;
		}
	}

	private void UpdateColorButtonStates()
	{
		var colorButtons = new Dictionary<Button, string>
		{
			[RedColorButton] = "#D23B3B",
			[WhiteColorButton] = "#FFFFFF",
			[OrangeColorButton] = "#D48A22",
			[GreenColorButton] = "#4F9A43",
			[BlueColorButton] = "#2E5AAC",
			[BlackColorButton] = "#111111"
		};

		foreach (var pair in colorButtons)
		{
			var isSelected = Color.FromArgb(pair.Value).ToArgbHex() == _selectedColor.ToArgbHex();
			pair.Key.BorderColor = isSelected ? Color.FromArgb("#173039") : Color.FromArgb(pair.Value == "#FFFFFF" ? "#C9C1B2" : pair.Value);
			pair.Key.BorderWidth = isSelected ? 3 : 2;
		}
	}

	private static string BuildSuggestedFileName()
	{
		return $"Screens {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png";
	}

	private async Task CloseApplicationAsync()
	{
		if (Application.Current is not null && Window is not null)
		{
			Application.Current.CloseWindow(Window);
		}

		Environment.Exit(0);
	}
}
