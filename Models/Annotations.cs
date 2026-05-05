namespace Screens.Maui.Models;

public abstract class Annotation
{
	protected Annotation(Color strokeColor, float strokeWidth)
	{
		StrokeColor = strokeColor;
		StrokeWidth = strokeWidth;
	}

	public Color StrokeColor { get; }

	public float StrokeWidth { get; }

	public abstract void Draw(ICanvas canvas);

	public abstract Annotation Clone();

	public virtual bool Hits(PointF point, float tolerance)
	{
		return false;
	}

	protected static RectF Normalize(RectF rect)
	{
		var left = Math.Min(rect.Left, rect.Right);
		var top = Math.Min(rect.Top, rect.Bottom);
		var right = Math.Max(rect.Left, rect.Right);
		var bottom = Math.Max(rect.Top, rect.Bottom);
		return RectF.FromLTRB(left, top, right, bottom);
	}

	protected static float DistanceToSegment(PointF point, PointF start, PointF end)
	{
		var dx = end.X - start.X;
		var dy = end.Y - start.Y;
		if (Math.Abs(dx) < float.Epsilon && Math.Abs(dy) < float.Epsilon)
		{
			return MathF.Sqrt(MathF.Pow(point.X - start.X, 2) + MathF.Pow(point.Y - start.Y, 2));
		}

		var t = ((point.X - start.X) * dx + (point.Y - start.Y) * dy) / ((dx * dx) + (dy * dy));
		t = Math.Clamp(t, 0f, 1f);
		var projected = new PointF(start.X + (dx * t), start.Y + (dy * t));
		return MathF.Sqrt(MathF.Pow(point.X - projected.X, 2) + MathF.Pow(point.Y - projected.Y, 2));
	}
}

public sealed class FreehandAnnotation : Annotation
{
	public FreehandAnnotation(IReadOnlyList<PointF> points, Color strokeColor, float strokeWidth)
		: base(strokeColor, strokeWidth)
	{
		Points = [.. points];
	}

	public IReadOnlyList<PointF> Points { get; }

	public override void Draw(ICanvas canvas)
	{
		if (Points.Count < 2)
		{
			return;
		}

		canvas.StrokeColor = StrokeColor;
		canvas.StrokeSize = StrokeWidth;
		for (var index = 1; index < Points.Count; index++)
		{
			canvas.DrawLine(Points[index - 1].X, Points[index - 1].Y, Points[index].X, Points[index].Y);
		}
	}

	public override Annotation Clone() => new FreehandAnnotation(Points, StrokeColor, StrokeWidth);

	public override bool Hits(PointF point, float tolerance)
	{
		for (var index = 1; index < Points.Count; index++)
		{
			if (DistanceToSegment(point, Points[index - 1], Points[index]) <= tolerance)
			{
				return true;
			}
		}

		return false;
	}
}

public sealed class LineAnnotation : Annotation
{
	public LineAnnotation(PointF start, PointF end, Color strokeColor, float strokeWidth)
		: base(strokeColor, strokeWidth)
	{
		Start = start;
		End = end;
	}

	public PointF Start { get; }

	public PointF End { get; }

	public override void Draw(ICanvas canvas)
	{
		canvas.StrokeColor = StrokeColor;
		canvas.StrokeSize = StrokeWidth;
		canvas.DrawLine(Start.X, Start.Y, End.X, End.Y);
	}

	public override Annotation Clone() => new LineAnnotation(Start, End, StrokeColor, StrokeWidth);

	public override bool Hits(PointF point, float tolerance)
	{
		return DistanceToSegment(point, Start, End) <= tolerance;
	}
}

public sealed class ArrowAnnotation : Annotation
{
	public ArrowAnnotation(PointF start, PointF end, Color strokeColor, float strokeWidth)
		: base(strokeColor, strokeWidth)
	{
		Start = start;
		End = end;
	}

	public PointF Start { get; }

	public PointF End { get; }

	public override void Draw(ICanvas canvas)
	{
		var dx = End.X - Start.X;
		var dy = End.Y - Start.Y;
		var length = MathF.Sqrt((dx * dx) + (dy * dy));
		if (length <= float.Epsilon)
		{
			canvas.FillColor = StrokeColor;
			canvas.FillCircle(End.X, End.Y, Math.Max(3f, StrokeWidth * 0.9f));
			return;
		}

		var unitX = dx / length;
		var unitY = dy / length;
		var angle = Math.Atan2(dy, dx);
		var headLength = Math.Max(18f, StrokeWidth * 5f);
		var headHalfWidth = Math.Max(8f, StrokeWidth * 2.4f);
		var shaftEnd = new PointF(
			End.X - (unitX * headLength * 0.72f),
			End.Y - (unitY * headLength * 0.72f));

		canvas.StrokeColor = StrokeColor;
		canvas.StrokeSize = Math.Max(StrokeWidth * 1.2f, StrokeWidth + 1f);
		canvas.StrokeLineCap = LineCap.Round;
		canvas.StrokeLineJoin = LineJoin.Round;
		canvas.DrawLine(Start.X, Start.Y, shaftEnd.X, shaftEnd.Y);

		var left = new PointF(
			End.X - (float)(Math.Cos(angle - Math.PI / 6d) * headLength),
			End.Y - (float)(Math.Sin(angle - Math.PI / 6d) * headLength));
		var right = new PointF(
			End.X - (float)(Math.Cos(angle + Math.PI / 6d) * headLength),
			End.Y - (float)(Math.Sin(angle + Math.PI / 6d) * headLength));

		var baseCenter = new PointF(
			End.X - (unitX * headLength),
			End.Y - (unitY * headLength));
		var normalX = -unitY;
		var normalY = unitX;
		var baseLeft = new PointF(
			baseCenter.X + (normalX * headHalfWidth),
			baseCenter.Y + (normalY * headHalfWidth));
		var baseRight = new PointF(
			baseCenter.X - (normalX * headHalfWidth),
			baseCenter.Y - (normalY * headHalfWidth));

		var headPath = new PathF();
		headPath.MoveTo(End.X, End.Y);
		headPath.LineTo(baseLeft.X, baseLeft.Y);
		headPath.LineTo(baseRight.X, baseRight.Y);
		headPath.Close();

		canvas.FillColor = StrokeColor;
		canvas.FillPath(headPath);
		canvas.DrawLine(baseLeft.X, baseLeft.Y, End.X, End.Y);
		canvas.DrawLine(baseRight.X, baseRight.Y, End.X, End.Y);
	}

	public override Annotation Clone() => new ArrowAnnotation(Start, End, StrokeColor, StrokeWidth);

	public override bool Hits(PointF point, float tolerance)
	{
		return DistanceToSegment(point, Start, End) <= tolerance;
	}
}

public sealed class RectangleAnnotation : Annotation
{
	public RectangleAnnotation(RectF bounds, Color strokeColor, float strokeWidth)
		: base(strokeColor, strokeWidth)
	{
		Bounds = Normalize(bounds);
	}

	public RectF Bounds { get; }

	public override void Draw(ICanvas canvas)
	{
		canvas.StrokeColor = StrokeColor;
		canvas.StrokeSize = StrokeWidth;
		canvas.DrawRectangle(Bounds);
	}

	public override Annotation Clone() => new RectangleAnnotation(Bounds, StrokeColor, StrokeWidth);

	public override bool Hits(PointF point, float tolerance)
	{
		var expanded = new RectF(Bounds.X - tolerance, Bounds.Y - tolerance, Bounds.Width + tolerance * 2, Bounds.Height + tolerance * 2);
		return expanded.Contains(point) && !new RectF(Bounds.X + tolerance, Bounds.Y + tolerance, Math.Max(0, Bounds.Width - tolerance * 2), Math.Max(0, Bounds.Height - tolerance * 2)).Contains(point);
	}
}

public sealed class EllipseAnnotation : Annotation
{
	public EllipseAnnotation(RectF bounds, Color strokeColor, float strokeWidth)
		: base(strokeColor, strokeWidth)
	{
		Bounds = Normalize(bounds);
	}

	public RectF Bounds { get; }

	public override void Draw(ICanvas canvas)
	{
		canvas.StrokeColor = StrokeColor;
		canvas.StrokeSize = StrokeWidth;
		canvas.DrawEllipse(Bounds);
	}

	public override Annotation Clone() => new EllipseAnnotation(Bounds, StrokeColor, StrokeWidth);

	public override bool Hits(PointF point, float tolerance)
	{
		var centerX = Bounds.Center.X;
		var centerY = Bounds.Center.Y;
		var radiusX = Math.Max(1f, Bounds.Width / 2f);
		var radiusY = Math.Max(1f, Bounds.Height / 2f);
		var normalized = Math.Pow((point.X - centerX) / radiusX, 2) + Math.Pow((point.Y - centerY) / radiusY, 2);
		return normalized >= 1d - tolerance / Math.Max(radiusX, radiusY) && normalized <= 1d + tolerance / Math.Max(radiusX, radiusY);
	}
}

public sealed class BlurAnnotation : Annotation
{
	private readonly IReadOnlyList<(RectF Rect, Color Color)> _tiles;

	public BlurAnnotation(RectF bounds)
		: base(Colors.Transparent, 0)
	{
		Bounds = Normalize(bounds);
		_tiles = BuildTiles(Bounds);
	}

	public RectF Bounds { get; }

	public override void Draw(ICanvas canvas)
	{
		foreach (var tile in _tiles)
		{
			canvas.FillColor = tile.Color;
			canvas.FillRectangle(tile.Rect);
		}

		canvas.StrokeColor = Color.FromArgb("#D9E0E6").WithAlpha(0.6f);
		canvas.StrokeSize = 1;
		canvas.DrawRectangle(Bounds);
	}

	public override Annotation Clone() => new BlurAnnotation(Bounds);

	public override bool Hits(PointF point, float tolerance)
	{
		return new RectF(Bounds.X - tolerance, Bounds.Y - tolerance, Bounds.Width + tolerance * 2, Bounds.Height + tolerance * 2).Contains(point);
	}

	private static IReadOnlyList<(RectF Rect, Color Color)> BuildTiles(RectF bounds)
	{
		const float tileSize = 8f;
		var tiles = new List<(RectF Rect, Color Color)>();
		for (var x = bounds.Left; x < bounds.Right; x += tileSize)
		{
			for (var y = bounds.Top; y < bounds.Bottom; y += tileSize)
			{
				var width = Math.Min(tileSize, bounds.Right - x);
				var height = Math.Min(tileSize, bounds.Bottom - y);
				var parity = (((int)((x - bounds.Left) / tileSize)) + ((int)((y - bounds.Top) / tileSize))) % 2;
				var color = parity == 0
					? Color.FromArgb("#B8C2CC").WithAlpha(0.62f)
					: Color.FromArgb("#D4DCE4").WithAlpha(0.74f);
				tiles.Add((new RectF(x, y, width, height), color));
			}
		}

		return tiles;
	}
}

public sealed class TextAnnotation : Annotation
{
	public TextAnnotation(PointF location, string text, Color strokeColor, float fontSize)
		: base(strokeColor, 1)
	{
		Location = location;
		Text = text;
		FontSize = fontSize;
	}

	public PointF Location { get; }

	public string Text { get; }

	public float FontSize { get; }

	public override void Draw(ICanvas canvas)
	{
		canvas.FontColor = StrokeColor;
		canvas.FontSize = FontSize;
		var width = Math.Max(FontSize, Text.Length * FontSize * 0.7f);
		var height = Math.Max(FontSize * 1.4f, FontSize + 6f);
		canvas.DrawString(Text, Location.X, Location.Y, width, height, HorizontalAlignment.Left, VerticalAlignment.Top);
	}

	public override Annotation Clone() => new TextAnnotation(Location, Text, StrokeColor, FontSize);

	public override bool Hits(PointF point, float tolerance)
	{
		var bounds = new RectF(Location.X - tolerance, Location.Y - FontSize, Math.Max(FontSize, Text.Length * FontSize * 0.6f), FontSize + tolerance * 2);
		return bounds.Contains(point);
	}
}