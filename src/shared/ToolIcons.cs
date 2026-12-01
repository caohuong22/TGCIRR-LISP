using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Bo icon vector dung chung cho Ribbon, palette va thanh cong cu native.
 /// Moi lenh co mot hinh rieng, KHONG ve chu len icon; ten lenh + cach dung chi hien khi hover.
 /// Ban vector WPF (Art) giu nen trong suot de hoa hop voi Ribbon/Palette, dong thoi
 /// tang net cho size 16x16 de khong bi mo khi thu nho. Ban BMP native (SaveBmp) ve nen
 /// Tile toi de dam bao do tuong phan tren thanh cong cu co dien cua ca 3 CAD.
 /// </summary>
 public static class ToolIcons {
  static readonly Color Tile = Color.FromRgb(30, 41, 54);
  static readonly Color Ink = Color.FromRgb(216, 227, 239);
  public static readonly Color Blue = Color.FromRgb(140, 199, 232);
  public static readonly Color Mint = Color.FromRgb(134, 211, 186);
  public static readonly Color Sand = Color.FromRgb(231, 191, 134);

  static readonly Dictionary<string, ImageSource> Cache = new Dictionary<string, ImageSource>();

  /// <summary>Icon cua mot lenh theo khoa trong tools.json ("icon").</summary>
  public static ImageSource For(string key, Color accent) {
   return For(key, accent, 32);
  }

  /// <summary>Icon cua mot lenh theo kich thuoc muc tieu (16px dung net day hon de sac net).</summary>
  public static ImageSource For(string key, Color accent, int targetSize) {
   int bucket = targetSize <= 20 ? 16 : 32;
   string cacheKey = (key ?? "") + "|" + accent.ToString() + "|" + bucket;
   lock (Cache) {
    ImageSource cached;
    if (Cache.TryGetValue(cacheKey, out cached)) return cached;
   }
   var image = new DrawingImage(Art(key, accent, bucket));
   image.Freeze();
   lock (Cache) { Cache[cacheKey] = image; }
   return image;
  }

  /// <summary>Hinh ve goc (toa do 32x32, nen trong suot) - dung cho WPF va rasterize BMP.</summary>
  public static DrawingGroup Art(string key, Color accent) {
   return Art(key, accent, 32);
  }

  /// <summary>Hinh ve goc (toa do 32x32, nen trong suot) co do day net thich ung theo size.</summary>
  public static DrawingGroup Art(string key, Color accent, int targetSize) {
   double stroke = targetSize <= 20 ? 2.35 : 1.85;
   var g = new DrawingGroup();
   using (DrawingContext dc = g.Open()) {
    // Khung trong suot 32x32 giu dung le/ty le khi Stretch=Uniform ma khong dong hop nen toi.
    dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 32, 32));
    switch (key) {
     case "boundary":
      Glyph(dc, accent, stroke, "M6,23 L5,13 14,5 25,8 28,20 20,27 10,26 Z",
       "M10,17 L16,11 M12,22 L21,13");
      break;
     case "join-hatch":
      Glyph(dc, accent, stroke, "M4,13 L13,8 13,24 4,26 Z M19,8 L28,13 28,26 19,24 Z",
       "M10,14 L16,18 22,14");
      break;
     case "spline-polyline":
      Glyph(dc, accent, stroke, "M4,24 C7,4 17,29 27,7",
       "M4,24 L12,13 19,19 27,7");
      break;
     case "convert-polyline":
      Glyph(dc, accent, stroke, "M5,6 H12 V13 H5 Z M5,23 L11,19",
       "M17,25 L18,15 27,8 M24,7 H28 V11");
      break;
     case "select-similar":
      Glyph(dc, accent, stroke, "M4,7 H13 V16 H4 Z M14,17 H24 V27 H14 Z",
       "M19,6 H27 M19,10 H27");
      break;
     case "select-exact":
      Glyph(dc, accent, stroke, "M15,5 A10,10 0 1 0 25,16 M15,10 A5,5 0 1 0 20,16",
       "M16,16 L27,5 M22,5 H27 V10");
      break;
     case "select-hatch":
      Glyph(dc, accent, stroke, "M4,6 H23 V23 H4 Z M5,17 L15,7 M9,22 L21,10",
       "M17,16 L28,21 23,23 21,28 Z");
      break;
     case "drip":
      Glyph(dc, accent, stroke, "M5,6 V25 M5,9 H25 M5,20 H18",
       "M24,15 C22,19 19,22 19,24 A5,5 0 0 0 29,24 C29,21 26,18 24,15 Z");
      break;
     case "linetype":
      Glyph(dc, accent, stroke, "M4,8 H28 M4,16 H13 M19,16 H28",
       "M4,24 H11 M16,24 H17 M22,24 H28");
      break;
     case "layers":
      Glyph(dc, accent, stroke, "M4,11 L16,5 28,11 16,17 Z",
       "M4,17 L16,23 28,17 M4,22 L16,28 28,22");
      break;
     case "layer-add":
      Glyph(dc, accent, stroke, "M4,10 L14,5 24,10 14,15 Z M4,16 L14,21 18,19",
       "M24,16 V28 M18,22 H30");
      break;
     case "measure":
      Glyph(dc, accent, stroke, "M4,21 L22,3 29,10 11,28 Z",
       "M11,15 L14,18 M16,10 L20,14 M21,5 L24,8");
      break;
     case "dim-route":
      Glyph(dc, accent, stroke, "M4,8 H16 L28,20",
       "M5,16 V24 M17,16 V24 M5,20 H17 M17,20 L24,27");
      break;
     case "dim-manage":
      Glyph(dc, accent, stroke, "M4,5 V13 M27,5 V13 M4,9 H27",
       "M5,19 H27 M5,26 H27 M11,16 V22 M22,23 V29");
      break;
     case "number":
      Glyph(dc, accent, stroke, "M4,7 H20 V20 H12 L6,26 V20 H4 Z",
       "M10,12 L13,10 V16 M20,24 H28 M25,21 L28,24 25,27");
      break;
     case "copy":
      Glyph(dc, accent, stroke, "M19,6 V4 H5 V20 H9",
       "M12,12 H27 V28 H12 Z M16,20 H23 M19.5,16.5 V23.5");
      break;
     case "mtext-text":
      Glyph(dc, accent, stroke, "M4,7 H15 V25 H4 Z M7,12 H12 M7,18 H12",
       "M17,16 H28 M23,11 L28,16 23,21 M21,6 H28 M21,26 H28");
      break;
     case "text-mtext":
      Glyph(dc, accent, stroke, "M17,7 H28 V25 H17 Z M20,12 H25 M20,18 H25",
       "M4,6 H11 M4,26 H11 M3,16 H14 M9,11 L14,16 9,21");
      break;
     case "title-block":
      Glyph(dc, accent, stroke, "M3,7 H29 V25 H3 Z",
       "M14,17 H29 M14,17 V25 M21,17 V25");
      break;
     case "title-sync":
      Glyph(dc, accent, stroke, "M5,4 H22 V11 M5,4 V27 H22 V23 M9,10 H16 M9,15 H13",
       "M29,18 H15 M20,13 L15,18 20,23");
      break;
     case "title-index":
      Glyph(dc, accent, stroke, "M6,4 H26 V28 H6 Z",
       "M10,10 H11 M15,10 H22 M10,16 H11 M15,16 H22 M10,22 H11 M15,22 H22");
      break;
     case "print-profile":
      Glyph(dc, accent, stroke, "M9,12 V4 H23 V12 M9,22 H4 V12 H28 V22 H23",
       "M9,19 H23 V28 H9 Z M23,15 H24");
      break;
     case "fix-layout":
      Glyph(dc, accent, stroke, "M5,6 H21 V11 M5,6 V26 H24 V17 M9,11 H17",
       "M20,4 L22,9 L27,11 L22,13 L20,18 L18,13 L13,11 L18,9 Z M12,21 H21");
      break;
     case "palette":
      Glyph(dc, accent, stroke, "M4,5 H28 V27 H4 Z M12,5 V27",
       "M16,11 H24 M16,16 H24 M16,21 H21");
      break;
     case "toolbar":
      Glyph(dc, accent, stroke, "M3,10 H29 V22 H3 Z",
       "M8,14 V18 M14,14 V18 M20,14 V18 M25,14 V18");
      break;
     case "settings":
      Glyph(dc, accent, stroke, "M5,8 H27 M5,16 H27 M5,24 H27",
       "M11,4 V12 M22,12 V20 M14,20 V28");
      break;
     default:
      Glyph(dc, accent, stroke, "M16,5 V27 M5,16 H27", "M10,16 A6,6 0 1 0 22,16 A6,6 0 1 0 10,16");
      break;
    }
   }
   g.Freeze();
   return g;
  }

  // ----- Rasterize (gen-icons.ps1 dung) --------------------------------------
  public static void SaveBmp(string key, Color accent, string path, int size) {
   var visual = new DrawingVisual();
   using (DrawingContext dc = visual.RenderOpen()) {
    dc.PushTransform(new ScaleTransform(size / 32.0, size / 32.0));
    dc.DrawRectangle(new SolidColorBrush(Tile), null, new Rect(0, 0, 32, 32));
    dc.DrawDrawing(Art(key, accent, size));
    dc.Pop();
   }
   var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
   rtb.Render(visual);

   int stride = size * 4;
   var src = new byte[size * stride];
   rtb.CopyPixels(src, stride, 0);
   var source = BitmapSource.Create(size, size, 96, 96, PixelFormats.Pbgra32, null, src, stride);
   var bmp = new FormatConvertedBitmap(source, PixelFormats.Bgr24, null, 0);
   var encoder = new BmpBitmapEncoder();
   encoder.Frames.Add(BitmapFrame.Create(bmp));
   using (FileStream fs = File.Create(path)) encoder.Save(fs);
  }

  static void Glyph(DrawingContext dc, Color accent, double stroke, string outline, string detail) {
   DrawLine(dc, Ink, stroke, outline);
   DrawLine(dc, accent, stroke, detail);
  }

  static void DrawLine(DrawingContext dc, Color color, double stroke, string path) {
   var pen = new Pen(new SolidColorBrush(color), stroke) {
    StartLineCap = PenLineCap.Round,
    EndLineCap = PenLineCap.Round,
    LineJoin = PenLineJoin.Round
   };
   dc.DrawGeometry(null, pen, Geometry.Parse(path));
  }
 }
}
