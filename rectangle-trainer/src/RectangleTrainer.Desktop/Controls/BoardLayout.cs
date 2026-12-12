using Avalonia;
using RectangleTrainer.Core.Geometry;

namespace RectangleTrainer.Desktop.Controls;

/// <summary>Converts between grid coordinates and control coordinates.</summary>
internal readonly record struct BoardLayout(double Cell, Point Origin)
{
    public static BoardLayout Create(Size size)
    {
        double cell = Math.Max(1, Math.Min((size.Width - 82) / GridFigure.Columns,
            (size.Height - 64) / GridFigure.Rows));
        return new(cell, new Point((size.Width - cell * GridFigure.Columns) / 2,
            (size.Height - cell * GridFigure.Rows) / 2));
    }

    public Point ToScreen(GridPoint point) => new(Origin.X + Cell * point.X, Origin.Y + Cell * point.Y);

    public GridPoint ToGrid(Point point) => new(
        (int)Math.Round((point.X - Origin.X) / Cell, MidpointRounding.AwayFromZero),
        (int)Math.Round((point.Y - Origin.Y) / Cell, MidpointRounding.AwayFromZero));
}
