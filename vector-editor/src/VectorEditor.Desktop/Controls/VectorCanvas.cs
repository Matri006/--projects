using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

public sealed class VectorCanvas : Control
{
    private static readonly Cursor Arrow = new(StandardCursorType.Arrow);
    private static readonly Cursor Cross = new(StandardCursorType.Cross);
    private static readonly Cursor Move = new(StandardCursorType.SizeAll);

    private VectorDocument _document = VectorDocument.Empty;
    private int _selected = -1;
    private DragGesture? _drag;
    private VectorShape? _preview;

    public event Action<int>? SelectionChanged;
    public event Action<VectorShape>? ShapeDrawn;
    public event Action<VectorShape>? ShapeEdited;

    public ShapeKind? DrawingTool { get; private set; }
    public ShapeStyle DrawingStyle { get; private set; } = ShapeStyle.Default;
    public bool ShowGrid { get; private set; } = true;

    private CanvasLayout Layout => CanvasLayout.Create(Bounds.Size);
    private VectorShape? SelectedShape => _selected >= 0 ? _document.Shapes[_selected] : null;

    public void SetState(VectorDocument document, int selected, ShapeKind? tool, ShapeStyle style, bool showGrid)
    {
        if (document != _document || tool != DrawingTool)
            CancelGesture();

        _document = document;
        _selected = selected;
        DrawingTool = tool;
        DrawingStyle = style;
        ShowGrid = showGrid;
        Cursor = tool is null ? Arrow : Cross;
        InvalidateVisual();
    }

    public void CancelGesture()
    {
        IPointer? pointer = _drag?.Pointer;
        _drag = null;
        _preview = null;
        if (pointer?.Captured == this)
            pointer.Capture(null);

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        CanvasRenderer.Render(context, Bounds.Size, _document, _selected, _preview,
            _drag?.Original is not null, ShowGrid, DrawingTool is null);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Point position = e.GetPosition(this);
        CanvasLayout layout = Layout;
        if (_drag is not null || !layout.Page.Contains(position)
            || (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.Pointer.Type != PointerType.Touch))
            return;

        VectorPoint start = layout.ToDocument(position);
        _drag = DrawingTool is null
            ? BeginSelection(e.Pointer, position, start)
            : new DragGesture(e.Pointer, start, null, null, null);

        if (_drag is not null)
            e.Pointer.Capture(this);
        Focus();
        e.Handled = true;
    }

    private DragGesture? BeginSelection(IPointer pointer, Point position, VectorPoint start)
    {
        if (SelectedShape is { } selected && ShapeHandles.HitTest(selected, Layout, position) is { } handle)
            return new DragGesture(pointer, start, selected, handle.Point, handle.Anchor);

        int index = HitTest(start);
        SelectionChanged?.Invoke(index);
        return index < 0 ? null : new DragGesture(pointer, start, _document.Shapes[index], null, null);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point position = e.GetPosition(this);
        if (_drag?.Pointer == e.Pointer)
        {
            UpdatePreview(position);
            e.Handled = true;
            return;
        }

        if (DrawingTool is null)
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
            _preview = new(kind, drag.Start, point, DrawingStyle);
        else if (drag.Original is { } original)
            _preview = offset == default ? original : Transform(original, drag, offset);

        InvalidateVisual();
    }

    private static VectorShape Transform(VectorShape shape, DragGesture drag, VectorPoint offset)
    {
        if (drag.Handle is VectorPoint handle && drag.Anchor is VectorPoint anchor)
        {
            VectorPoint end = VectorDocument.ClampPoint(handle.Offset(offset));
            return shape with { Start = anchor, End = end };
        }

        return VectorDocument.MoveWithinPage(shape, offset);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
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
        if (_drag?.Pointer == e.Pointer)
            CancelGesture();
    }

    private int HitTest(VectorPoint point)
    {
        double tolerance = 5 / Layout.Scale;
        for (int index = _document.Shapes.Count - 1; index >= 0; index--)
        {
            if (_document.Shapes[index].HitTest(point, tolerance))
                return index;
        }

        return -1;
    }

    private sealed record DragGesture(IPointer Pointer, VectorPoint Start, VectorShape? Original,
        VectorPoint? Handle, VectorPoint? Anchor);
}
