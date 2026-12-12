using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

public sealed class VectorCanvas : Control
{
    private const double MinimumZoom = 0.25;
    private const double MaximumZoom = 8;
    private const double ZoomFactor = 1.25;

    private static readonly Cursor Arrow = new(StandardCursorType.Arrow);
    private static readonly Cursor Cross = new(StandardCursorType.Cross);
    private static readonly Cursor Move = new(StandardCursorType.SizeAll);

    private VectorDocument _document = VectorDocument.Empty;
    private int _selected = -1;
    private DragGesture? _drag;
    private VectorShape? _preview;
    private PanGesture? _pan;
    private Vector _viewOffset;
    private bool _spacePressed;

    public event Action<int>? SelectionChanged;
    public event Action<VectorShape>? ShapeDrawn;
    public event Action<VectorShape>? ShapeEdited;
    public event Action? ZoomChanged;

    public ShapeKind? DrawingTool { get; private set; }
    public ShapeStyle DrawingStyle { get; private set; } = ShapeStyle.Default;
    public bool ShowGrid { get; private set; } = true;
    public double Zoom { get; private set; } = 1;
    public bool CanZoomIn => Zoom < MaximumZoom;
    public bool CanZoomOut => Zoom > MinimumZoom;

    private Point ViewCenter => new(Bounds.Width / 2, Bounds.Height / 2);
    private CanvasLayout Layout => CanvasLayout.Create(Bounds.Size, Zoom, _viewOffset);
    private VectorShape? SelectedShape => _selected >= 0 ? _document.Shapes[_selected] : null;

    public VectorCanvas()
    {
        LostFocus += (_, _) =>
        {
            _spacePressed = false;
            ResetCursor();
        };
    }

    public void SetState(VectorDocument document, int selected, ShapeKind? tool, ShapeStyle style, bool showGrid)
    {
        if (document != _document || tool != DrawingTool)
            CancelGesture();

        _document = document;
        _selected = selected;
        DrawingTool = tool;
        DrawingStyle = style;
        ShowGrid = showGrid;
        ResetCursor();
        InvalidateVisual();
    }

    public void CancelGesture()
    {
        IPointer? pointer = _drag?.Pointer ?? _pan?.Pointer;
        _drag = null;
        _pan = null;
        _preview = null;
        if (pointer?.Captured == this)
            pointer.Capture(null);

        ResetCursor();
        InvalidateVisual();
    }

    public void ZoomIn() => ChangeZoom(Zoom * ZoomFactor, ViewCenter);
    public void ZoomOut() => ChangeZoom(Zoom / ZoomFactor, ViewCenter);

    public void ResetView()
    {
        CancelGesture();
        _viewOffset = default;
        Zoom = 1;
        ZoomChanged?.Invoke();
        InvalidateVisual();
    }

    private void ChangeZoom(double requested, Point anchor)
    {
        if (_drag is not null || _pan is not null)
            return;

        double next = Math.Clamp(requested, MinimumZoom, MaximumZoom);
        if (next == Zoom)
            return;

        Point center = Layout.Page.Center;
        _viewOffset = center - ViewCenter + (anchor - center) * (1 - next / Zoom);
        Zoom = next;
        _viewOffset = Layout.Page.Center - ViewCenter;
        ZoomChanged?.Invoke();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        CanvasRenderer.Render(context, Bounds.Size, Layout, _document, _selected, _preview,
            _drag?.Original is not null, ShowGrid, DrawingTool is null);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Point position = e.GetPosition(this);
        PointerPointProperties buttons = e.GetCurrentPoint(this).Properties;
        if (_drag is not null || _pan is not null)
            return;

        if (buttons.IsMiddleButtonPressed || (_spacePressed && buttons.IsLeftButtonPressed))
        {
            _pan = new(e.Pointer, position, Layout.Page.Center - ViewCenter);
            e.Pointer.Capture(this);
            Cursor = Move;
            Focus();
            e.Handled = true;
            return;
        }

        CanvasLayout layout = Layout;
        if (!layout.Page.Contains(position) || (!buttons.IsLeftButtonPressed && e.Pointer.Type != PointerType.Touch))
            return;

        VectorPoint start = layout.ToDocument(position);
        _drag = DrawingTool is null
            ? BeginSelection(e.Pointer, position, start)
            : new DragGesture(e.Pointer, start, null, null);

        if (_drag is not null)
            e.Pointer.Capture(this);
        Focus();
        e.Handled = true;
    }

    private DragGesture? BeginSelection(IPointer pointer, Point position, VectorPoint start)
    {
        if (SelectedShape is { } selected && ShapeHandles.HitTest(selected, Layout, position) is { } handle)
            return new DragGesture(pointer, start, selected, handle);

        int index = HitTest(start);
        SelectionChanged?.Invoke(index);
        return index < 0 ? null : new DragGesture(pointer, start, _document.Shapes[index], null);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point position = e.GetPosition(this);
        if (_pan is { } pan && pan.Pointer == e.Pointer)
        {
            _viewOffset = pan.Offset + (position - pan.Start);
            InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_drag?.Pointer == e.Pointer)
        {
            UpdatePreview(position);
            e.Handled = true;
            return;
        }

        if (DrawingTool is null && !_spacePressed)
            Cursor = SelectedShape is { } shape && ShapeHandles.HitTest(shape, Layout, position) is not null
                ? Cross : HitTest(Layout.ToDocument(position)) >= 0 && Layout.Page.Contains(position) ? Move : Arrow;
    }

    private void UpdatePreview(Point position)
    {
        if (_drag is not { } drag)
            return;

        VectorPoint point = Layout.ToDocument(position);
        VectorPoint offset = point.Difference(drag.Start);
        if (DrawingTool is ShapeKind kind)
        {
            _preview = new(kind, drag.Start, point, DrawingStyle);
            if (kind == ShapeKind.Curve)
                _preview = _preview with { CurveControl = DefaultCurveControl(drag.Start, point) };
        }
        else if (drag.Original is { } original)
            _preview = offset == default ? original : Transform(original, drag, offset);

        InvalidateVisual();
    }

    private static VectorShape Transform(VectorShape shape, DragGesture drag, VectorPoint offset)
    {
        if (drag.Handle is { } handle)
        {
            VectorPoint point = VectorDocument.ClampPoint(handle.Point.Offset(offset));
            return handle.Kind switch
            {
                HandleKind.Start => shape with { Start = point },
                HandleKind.End => shape with { End = point },
                HandleKind.Control => shape with { CurveControl = point },
                _ => shape with { Start = handle.Anchor, End = point },
            };
        }

        return VectorDocument.MoveWithinPage(shape, offset);
    }

    private static VectorPoint DefaultCurveControl(VectorPoint start, VectorPoint end)
    {
        VectorPoint difference = end.Difference(start);
        var midpoint = new VectorPoint((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        var bend = new VectorPoint(-difference.Y * 0.4, difference.X * 0.4);
        VectorPoint first = VectorDocument.ClampPoint(midpoint.Offset(bend));
        VectorPoint second = VectorDocument.ClampPoint(midpoint.Difference(bend));
        return first.DistanceTo(midpoint) + 1e-9 >= second.DistanceTo(midpoint) ? first : second;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pan?.Pointer == e.Pointer)
        {
            _viewOffset = Layout.Page.Center - ViewCenter;
            CancelGesture();
            e.Handled = true;
            return;
        }

        if (_drag?.Pointer != e.Pointer)
            return;

        UpdatePreview(e.GetPosition(this));
        VectorShape? result = _preview;
        bool drawing = _drag.Original is null;
        CancelGesture();

        if (result is { HasSize: true })
        {
            if (drawing)
                ShapeDrawn?.Invoke(result);
            else
                ShapeEdited?.Invoke(result);
        }
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_drag?.Pointer == e.Pointer || _pan?.Pointer == e.Pointer)
            CancelGesture();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Delta.Y == 0)
            return;

        ChangeZoom(Zoom * Math.Pow(ZoomFactor, e.Delta.Y), e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.Space || e.KeyModifiers != KeyModifiers.None)
            return;

        _spacePressed = true;
        ResetCursor();
        e.Handled = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key != Key.Space)
            return;

        _spacePressed = false;
        ResetCursor();
    }

    private void ResetCursor() => Cursor = _pan is not null || _spacePressed ? Move
        : DrawingTool is null ? Arrow : Cross;

    private int HitTest(VectorPoint point)
    {
        double tolerance = 5 / Layout.Scale;
        for (int index = _document.Shapes.Count - 1; index >= 0; index--)
        {
            VectorShape shape = _document.Shapes[index];
            if (shape.Kind == ShapeKind.SvgPath ? SvgPathGeometry.HitTest(shape, point, tolerance)
                : shape.HitTest(point, tolerance))
                return index;
        }

        return -1;
    }

    private sealed record DragGesture(IPointer Pointer, VectorPoint Start, VectorShape? Original, ShapeHandle? Handle);
    private sealed record PanGesture(IPointer Pointer, Point Start, Vector Offset);
}
