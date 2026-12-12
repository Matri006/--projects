namespace RectangleTrainer.Core.Geometry;

/// <summary>Four ordered grid vertices. A dragged vertex may temporarily break the rectangle.</summary>
public sealed class GridFigure
{
    public const int Columns = 12;
    public const int Rows = 9;

    private readonly GridPoint[] _points;

    public GridFigure(IEnumerable<GridPoint> points)
    {
        _points = points.ToArray();
        if (_points.Length != 4)
            throw new ArgumentException("Нужны ровно четыре вершины.", nameof(points));
        if (_points.Any(p => p.X < 0 || p.X > Columns || p.Y < 0 || p.Y > Rows))
            throw new ArgumentOutOfRangeException(nameof(points), "Вершины должны быть на сетке.");

        Points = Array.AsReadOnly(_points);
    }

    public IReadOnlyList<GridPoint> Points
    {
        get;
    }

    public double Area
    {
        get
        {
            int twiceArea = 0;
            for (int i = 0; i < _points.Length; i++)
            {
                GridPoint start = _points[i];
                GridPoint end = _points[(i + 1) % _points.Length];
                twiceArea += start.X * end.Y - start.Y * end.X;
            }
            return Math.Abs(twiceArea) / 2d;
        }
    }

    public double Perimeter => Enumerable.Range(0, _points.Length).Sum(SideLength);

    public bool IsRectangle => Enumerable.Range(0, _points.Length).All(HasRightAngle) && Area > 0;

    public bool IsAxisAligned => IsRectangle
        && _points[0].Y == _points[1].Y && _points[1].X == _points[2].X
        && _points[2].Y == _points[3].Y && _points[3].X == _points[0].X
        && _points[0].X < _points[1].X && _points[0].Y < _points[3].Y;

    public static GridFigure Rectangle(int width, int height)
    {
        if (width < 1 || width > Columns || height < 1 || height > Rows)
            throw new ArgumentOutOfRangeException(nameof(width));

        int left = (Columns - width) / 2;
        int top = (Rows - height) / 2;
        return FromBounds(left, top, left + width, top + height);
    }

    public double SideLength(int index)
    {
        GridPoint start = _points[index % _points.Length];
        GridPoint end = _points[(index + 1) % _points.Length];
        int dx = end.X - start.X;
        int dy = end.Y - start.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public GridFigure MovePoint(int index, int x, int y)
    {
        if (index is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(index));

        GridPoint[] copy = (GridPoint[])_points.Clone();
        copy[index] = new(Math.Clamp(x, 0, Columns), Math.Clamp(y, 0, Rows));
        return new(copy);
    }

    public GridFigure AlignToGrid()
    {
        var (left, right) = NonEmptyRange(_points.Select(p => p.X), Columns);
        var (top, bottom) = NonEmptyRange(_points.Select(p => p.Y), Rows);
        return FromBounds(left, top, right, bottom);
    }

    public GridFigure MoveSide(Side side, int coordinate)
    {
        GridFigure figure = IsAxisAligned ? this : AlignToGrid();
        int left = figure._points[0].X;
        int right = figure._points[1].X;
        int top = figure._points[0].Y;
        int bottom = figure._points[2].Y;
        return side switch
        {
            Side.Top => FromBounds(left, Math.Clamp(coordinate, 0, bottom - 1), right, bottom),
            Side.Right => FromBounds(left, top, Math.Clamp(coordinate, left + 1, Columns), bottom),
            Side.Bottom => FromBounds(left, top, right, Math.Clamp(coordinate, top + 1, Rows)),
            Side.Left => FromBounds(Math.Clamp(coordinate, 0, right - 1), top, right, bottom),
            _ => throw new ArgumentOutOfRangeException(nameof(side)),
        };
    }

    private bool HasRightAngle(int index)
    {
        GridPoint start = _points[index];
        GridPoint corner = _points[(index + 1) % _points.Length];
        GridPoint end = _points[(index + 2) % _points.Length];
        int ux = corner.X - start.X;
        int uy = corner.Y - start.Y;
        int vx = end.X - corner.X;
        int vy = end.Y - corner.Y;
        return (ux != 0 || uy != 0) && ux * vx + uy * vy == 0;
    }

    private static (int Min, int Max) NonEmptyRange(IEnumerable<int> coordinates, int limit)
    {
        int min = coordinates.Min();
        int max = coordinates.Max();
        if (min == max)
        {
            min = Math.Min(min, limit - 1);
            max = min + 1;
        }
        return (min, max);
    }

    private static GridFigure FromBounds(int left, int top, int right, int bottom) => new([
        new(left, top), new(right, top), new(right, bottom), new(left, bottom),
    ]);
}
