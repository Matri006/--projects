using VectorEditor.Core.Geometry;

namespace VectorEditor.Core.Editing;

public sealed class EditorSession
{
    private readonly Stack<EditState> _undo = new();
    private readonly Stack<EditState> _redo = new();
    private VectorDocument _savedDocument = VectorDocument.Empty;
    private EditState _state = new(VectorDocument.Empty, -1);

    public VectorDocument Document => _state.Document;
    public int SelectedIndex => _state.SelectedIndex;
    public VectorShape? SelectedShape => SelectedIndex >= 0 ? Document.Shapes[SelectedIndex] : null;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public bool IsModified => Document != _savedDocument;

    public void Select(int index)
    {
        if (index < -1 || index >= Document.Shapes.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        _state = _state with { SelectedIndex = index };
    }

    public void AddShape(VectorShape shape) => Commit(Document.Shapes.Append(shape), Document.Shapes.Count);

    public void EditSelected(VectorShape shape)
    {
        if (SelectedShape is null || SelectedShape == shape)
            return;

        VectorShape[] shapes = Document.Shapes.ToArray();
        shapes[SelectedIndex] = shape;
        Commit(shapes, SelectedIndex);
    }

    public void DeleteSelected()
    {
        if (SelectedShape is null)
            return;

        var shapes = Document.Shapes.ToList();
        shapes.RemoveAt(SelectedIndex);
        Commit(shapes, Math.Min(SelectedIndex, shapes.Count - 1));
    }

    public void ChangeOrder(int offset)
    {
        int target = SelectedIndex + offset;
        if (SelectedShape is not { } shape || target == SelectedIndex || target < 0 || target >= Document.Shapes.Count)
            return;

        var shapes = Document.Shapes.ToList();
        shapes.RemoveAt(SelectedIndex);
        shapes.Insert(target, shape);
        Commit(shapes, target);
    }

    public void Undo()
    {
        if (!_undo.TryPop(out EditState? previous))
            return;

        _redo.Push(_state);
        _state = previous;
    }

    public void Redo()
    {
        if (!_redo.TryPop(out EditState? next))
            return;

        _undo.Push(_state);
        _state = next;
    }

    public void Load(VectorDocument document)
    {
        _state = new(document, -1);
        _undo.Clear();
        _redo.Clear();
        MarkSaved();
    }

    public void MarkSaved() => _savedDocument = Document;

    private void Commit(IEnumerable<VectorShape> shapes, int selectedIndex)
    {
        var next = new EditState(new VectorDocument(shapes), selectedIndex);
        _undo.Push(_state);
        _redo.Clear();
        _state = next;
    }

    private sealed record EditState(VectorDocument Document, int SelectedIndex);
}
