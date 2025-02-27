using System;

namespace Platformer;

public struct XY
{
    public int X;
    public int Y;

    public XY(int x, int y)
    {
        X = x;
        Y = y;
    }

    public static XY operator +(XY a, XY b) => new(a.X + b.X, a.Y + b.Y);
    public static XY operator -(XY a, XY b) => new(a.X - b.X, a.Y - b.Y);
    public static XY operator *(XY a, int b) => new(a.X * b, a.Y * b);
    public static XY operator /(XY a, int b) => new(a.X / b, a.Y / b);
    public static bool operator ==(XY a, XY b) => a.X == b.X && a.Y == b.Y;
    public static bool operator !=(XY a, XY b) => a.X != b.X || a.Y != b.Y;

    public override readonly bool Equals(object? obj) => obj is XY xy && xy == this;
    public override readonly int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode();
    public override readonly string ToString() => $"({X}, {Y})";

    internal readonly void Deconstruct(out int uTile, out int vTile)
    {
        uTile = X;
        vTile = Y;
    }
}