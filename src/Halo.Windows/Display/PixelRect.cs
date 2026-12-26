namespace Halo.Windows.Display;

/// <summary>
/// A rectangle in physical screen pixels, expressed as inclusive-left /
/// exclusive-right edges (the Win32 RECT convention).
/// </summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public int CenterX => Left + (Width / 2);

    public int CenterY => Top + (Height / 2);

    public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
}
