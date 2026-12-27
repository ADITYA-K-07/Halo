using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Halo.Windows.Interop;
using Drawing = System.Drawing;

namespace Halo.App.Windows;

internal static class Glass
{
    public static Brush Capture(int x, int y, int width, int height, double scale, bool panel)
    {
        var app = Application.Current;
        var fallback = (Brush)app.FindResource("GlassFallbackBrush");
        try
        {
            using var bitmap = new Drawing.Bitmap(width, height, Drawing.Imaging.PixelFormat.Format32bppRgb);
            using (var graphics = Drawing.Graphics.FromImage(bitmap))
            {
                var dc = graphics.GetHdc();
                try { if (!OverlayNative.Capture(dc,x,y,width,height)) return fallback; }
                finally { graphics.ReleaseHdc(dc); }
            }

            int w = Math.Max(1,width/5), h = Math.Max(1,height/5);
            using var small = new Drawing.Bitmap(bitmap,w,h);
            var pixels = new byte[w*h*4];
            var bits = small.LockBits(new Drawing.Rectangle(0,0,w,h), Drawing.Imaging.ImageLockMode.ReadOnly, Drawing.Imaging.PixelFormat.Format32bppRgb);
            try { System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,pixels,0,pixels.Length); }
            finally { small.UnlockBits(bits); }
            double sum = 0;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                double light = .0722*pixels[i] + .7152*pixels[i+1] + .2126*pixels[i+2];
                sum += light;
                for (int j = i; j < i+3; j++)
                    pixels[j] = (byte)Math.Clamp(pixels[j]*1.12 - light*.12,0,255);
            }
            var image = BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,pixels,w*4);
            var visual = new DrawingVisual();
            var rect = new Rect(0,0,w,h);
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new ImageBrush(image),null,rect);
                dc.PushOpacity(sum / (w*h) > 150 ? .84 : .62);
                dc.DrawRectangle((Brush)app.FindResource("NavyBrush"),null,rect);
                dc.Pop();
                if (panel) dc.DrawRectangle((Brush)app.FindResource("PanelGlassBrush"),null,rect);
            }
            var blurred = new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            var layer = new DrawingVisual { Effect = new BlurEffect { KernelType = KernelType.Gaussian, Radius = 26*scale/5 } };
            layer.Children.Add(visual);
            blurred.Render(layer);
            return new ImageBrush(blurred);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or ArgumentException or InvalidOperationException or OutOfMemoryException)
        {
            return fallback;
        }
    }
}
