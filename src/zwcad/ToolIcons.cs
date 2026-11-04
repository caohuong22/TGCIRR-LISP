using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Bo icon vector dung chung cho Ribbon, palette, Quick Tools va thanh cong cu native.
 /// Moi lenh co mot hinh rieng, KHONG ve chu len icon; ten lenh + cach dung chi hien khi hover.
 /// Chi dung System.Windows.Media nen file nay duoc copy nguyen van sang moi host CAD.
 /// gen-icons.ps1 compile file nay roi rasterize ra BMP 16/32 cho toolbar native,
 /// nho vay icon tren moi be mat luon giong het nhau.
 /// </summary>
 public static class ToolIcons {
  static readonly Color Tile = Color.FromRgb(30, 41, 54);
  static readonly Color Ink = Color.FromRgb(232, 239, 247);
  static readonly Color Dim = Color.FromRgb(132, 150, 170);
  static readonly Color Yellow = Color.FromRgb(255, 196, 61);

  static readonly Dictionary<string, ImageSource> Cache = new Dictionary<string, ImageSource>();

  /// <summary>Icon cua mot lenh theo khoa trong tools.json ("icon").</summary>
  public static ImageSource For(string key, Color accent) {
   string cacheKey = (key ?? "") + "|" + accent.ToString();
   lock (Cache) {
    ImageSource cached;
    if (Cache.TryGetValue(cacheKey, out cached)) return cached;
   }
   var image = new DrawingImage(Art(key, accent));
   image.Freeze();
   lock (Cache) { Cache[cacheKey] = image; }
   return image;
  }

  /// <summary>Hinh ve goc (toa do 32x32) - dung cho ca WPF lan rasterize ra BMP.</summary>
  public static DrawingGroup Art(string key, Color accent) {
   var g = Canvas(accent);
   switch (key) {
    case "boundary": Boundary(g, accent); break;
    case "join-hatch": JoinHatch(g, accent); break;
    case "spline-polyline": SplinePolyline(g, accent); break;
    case "convert-polyline": ConvertPolyline(g, accent); break;
    case "select-similar": SelectSimilar(g, accent); break;
    case "select-exact": SelectExact(g, accent); break;
    case "select-hatch": SelectHatch(g, accent); break;
    case "drip": Drip(g, accent); break;
    case "linetype": Linetype(g, accent); break;
    case "layers": Layers(g, accent); break;
    case "layer-add": LayerAdd(g, accent); break;
    case "measure": Measure(g, accent); break;
    case "dim-route": DimRoute(g, accent); break;
    case "dim-manage": DimManage(g, accent); break;    case "number": Number(g, accent); break;
    case "copy": Copy(g, accent); break;
    case "mtext-text": MTextToText(g, accent); break;
    case "text-mtext": TextToMText(g, accent); break;
    case "palette": Palette(g, accent); break;
    case "quick": Quick(g, accent); break;
    case "title-block": TitleBlock(g, accent); break;
    case "title-sync": TitleSync(g, accent); break;
    case "title-index": TitleIndex(g, accent); break;
    case "print-profile": PrintProfile(g, accent); break;
    case "toolbar": Toolbar(g, accent); break;
    case "settings": Settings(g, accent); break;
    default: Fallback(g, accent); break;
   }
   g.Freeze();
   return g;
  }

  // ----- Rasterize (gen-icons.ps1 dung) --------------------------------------
  public static void SaveBmp(string key, Color accent, string path, int size) {
   var visual = new DrawingVisual();
   using (DrawingContext dc = visual.RenderOpen()) {
    dc.PushTransform(new ScaleTransform(size / 32.0, size / 32.0));
    dc.DrawDrawing(Art(key, accent));
    dc.Pop();
   }
   var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
   rtb.Render(visual);

   int stride = size * 4;
   var src = new byte[size * stride];
   rtb.CopyPixels(src, stride, 0);
   var dst = new byte[size * size * 3];
   for (int i = 0, j = 0; i < src.Length; i += 4, j += 3) {
    dst[j] = src[i + 2];
    dst[j + 1] = src[i + 1];
    dst[j + 2] = src[i];
   }
   var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgr24, null, dst, size * 3);
   var encoder = new BmpBitmapEncoder();
   encoder.Frames.Add(BitmapFrame.Create(bmp));
   using (FileStream fs = File.Create(path)) encoder.Save(fs);
  }

  // ----- Khung chung --------------------------------------------------------
  static DrawingGroup Canvas(Color accent) {
   var g = new DrawingGroup();
   g.Children.Add(new GeometryDrawing(new SolidColorBrush(Tile), null,
    new RectangleGeometry(new Rect(0, 0, 32, 32))));
   g.Children.Add(new GeometryDrawing(null, new Pen(new SolidColorBrush(accent), 1.8),
    new RectangleGeometry(new Rect(0.9, 0.9, 30.2, 30.2), 4, 4)));
   return g;
  }

  static SolidColorBrush Fill(Color c) {
   var b = new SolidColorBrush(c);
   b.Freeze();
   return b;
  }

  static Pen Stroke(Color c, double width) {
   var p = new Pen(Fill(c), width);
   p.StartLineCap = PenLineCap.Round;
   p.EndLineCap = PenLineCap.Round;
   p.LineJoin = PenLineJoin.Round;
   p.Freeze();
   return p;
  }

  static Pen Dashed(Color c, double width) {
   var p = new Pen(Fill(c), width);
   p.DashStyle = new DashStyle(new double[] { 1.6, 1.4 }, 0);
   p.Freeze();
   return p;
  }

  static void Add(DrawingGroup g, Brush fill, Pen pen, Geometry geo) {
   g.Children.Add(new GeometryDrawing(fill, pen, geo));
  }

  static void Box(DrawingGroup g, Brush fill, Pen pen, double x, double y, double w, double h) {
   Add(g, fill, pen, new RectangleGeometry(new Rect(x, y, w, h)));
  }

  static void RBox(DrawingGroup g, Brush fill, Pen pen, double x, double y, double w, double h, double r) {
   Add(g, fill, pen, new RectangleGeometry(new Rect(x, y, w, h), r, r));
  }

  static void Dot(DrawingGroup g, Brush fill, double cx, double cy, double r) {
   Add(g, fill, null, new EllipseGeometry(new Point(cx, cy), r, r));
  }

  static Geometry Poly(bool closed, params double[] xy) {
   var geo = new StreamGeometry();
   using (StreamGeometryContext c = geo.Open()) {
    c.BeginFigure(new Point(xy[0], xy[1]), closed, closed);
    for (int i = 2; i + 1 < xy.Length; i += 2) c.LineTo(new Point(xy[i], xy[i + 1]), true, false);
   }
   geo.Freeze();
   return geo;
  }

  static Geometry Curve(double x1, double y1, double cx1, double cy1, double cx2, double cy2, double x2, double y2) {
   var geo = new StreamGeometry();
   using (StreamGeometryContext c = geo.Open()) {
    c.BeginFigure(new Point(x1, y1), false, false);
    c.BezierTo(new Point(cx1, cy1), new Point(cx2, cy2), new Point(x2, y2), true, false);
   }
   geo.Freeze();
   return geo;
  }

  static void Arrow(DrawingGroup g, double x1, double y1, double x2, double y2) {
   Add(g, null, Stroke(Yellow, 1.9), Poly(false, x1, y1, x2, y2));
   double a = Math.Atan2(y2 - y1, x2 - x1);
   double len = 3.8;
   Add(g, null, Stroke(Yellow, 1.9), Poly(false,
    x2, y2,
    x2 - len * Math.Cos(a - 0.5), y2 - len * Math.Sin(a - 0.5)));
   Add(g, null, Stroke(Yellow, 1.9), Poly(false,
    x2, y2,
    x2 - len * Math.Cos(a + 0.5), y2 - len * Math.Sin(a + 0.5)));
  }

  static void Star(DrawingGroup g, double cx, double cy, double outer, double inner, Color color) {
   var geo = new StreamGeometry();
   using (StreamGeometryContext c = geo.Open()) {
    for (int i = 0; i < 10; i++) {
     double ang = Math.PI / 2 + i * Math.PI / 5;
     double r = (i % 2 == 0) ? outer : inner;
     var p = new Point(cx + r * Math.Cos(ang), cy - r * Math.Sin(ang));
     if (i == 0) c.BeginFigure(p, true, true);
     else c.LineTo(p, true, false);
    }
   }
   geo.Freeze();
   Add(g, Fill(color), null, geo);
  }

  /// <summary>Duong hatch cheo trong mot vung (clip theo dung hinh cua vung do).</summary>
  static void Hatch(DrawingGroup g, Color color, double width, Geometry area, double spacing) {
   Rect b = area.Bounds;
   var lines = new GeometryGroup();
   for (double d = -b.Height; d < b.Width; d += spacing) {
    lines.Children.Add(new LineGeometry(
     new Point(b.X + d, b.Bottom),
     new Point(b.X + d + b.Height, b.Top)));
   }
   var clipped = new DrawingGroup { ClipGeometry = area };
   clipped.Children.Add(new GeometryDrawing(null, Stroke(color, width), lines));
   g.Children.Add(clipped);
  }

  static void Cursor(DrawingGroup g) {
   Add(g, Fill(Ink), new Pen(Fill(Color.FromRgb(20, 28, 38)), 1.0),
    Poly(true, 21,18, 28,27, 24.5,26.5, 22.5,30, 20,19));
  }

  // ----- Tung icon ----------------------------------------------------------
  static void Boundary(DrawingGroup g, Color accent) {
   var patch = Poly(true, 6,22, 8,11, 15,6.5, 23,9, 26.5,17, 24,26, 12.5,27);
   Hatch(g, Ink, 2.0, patch, 7.5);
   Add(g, null, Dashed(accent, 2.2), patch);
   Dot(g, Fill(Yellow), 24, 8.2, 2.2);
  }

  static void JoinHatch(DrawingGroup g, Color accent) {
   var left = Poly(true, 4,12, 15,9, 15,26, 4,24);
   var right = Poly(true, 17,9, 28,12, 28,24, 17,26);
   Hatch(g, Ink, 1.8, left, 6.5);
   Hatch(g, Ink, 1.8, right, 6.5);
   Add(g, null, Stroke(accent, 2.2), left);
   Add(g, null, Stroke(accent, 2.2), right);
   Add(g, null, Stroke(Yellow, 2.6), Poly(false, 16,3.2, 16,8.8));
   Add(g, null, Stroke(Yellow, 2.6), Poly(false, 13.2,6, 18.8,6));
  }

  static void SplinePolyline(DrawingGroup g, Color accent) {
   Add(g, null, Stroke(Ink, 2.2), Curve(4,25, 7,8, 12,26, 15,10));
   Dot(g, Fill(accent), 4,25, 2.0);
   Dot(g, Fill(accent), 15,10, 2.0);
   Add(g, null, Stroke(accent, 2.4), Poly(false, 19,25, 23,16, 26,23, 29,13));
   Arrow(g, 16.4,17.5, 18.4,17.5);
  }

  static void ConvertPolyline(DrawingGroup g, Color accent) {
   Add(g, null, Stroke(Ink, 2.0), new EllipseGeometry(new Point(8.5,9.5), 4.0, 4.0));
   Add(g, null, Stroke(Ink, 2.0), Poly(false, 4.5,25.5, 13,20.5));
   Add(g, null, Stroke(accent, 2.4), Poly(false, 18,25, 22,16, 26,22, 29,15));
   Dot(g, Fill(accent), 22,16, 1.6);
   Arrow(g, 15,17.5, 17,17.5);
  }

  static void SelectSimilar(DrawingGroup g, Color accent) {
   Add(g, null, Dashed(accent, 1.8), new RectangleGeometry(new Rect(4,5,20,19), 2, 2));
   Box(g, Fill(accent), null, 7,8, 6,6);
   Box(g, Fill(accent), null, 15,8, 6,6);
   Box(g, Fill(accent), null, 7,16, 6,6);
   Add(g, null, Stroke(Dim, 1.7), Poly(true, 15,16, 21,16, 21,22, 15,22));
   Add(g, null, Stroke(Yellow, 2.2), new RectangleGeometry(new Rect(5.8,6.8, 8.4,8.4)));
  }

  static void SelectExact(DrawingGroup g, Color accent) {
   Add(g, null, Dashed(accent, 1.8), new RectangleGeometry(new Rect(4,5,20,19), 2, 2));
   Box(g, Fill(accent), null, 7,8, 6,6);
   Box(g, Fill(accent), null, 15,8, 6,6);
   Box(g, Fill(accent), null, 7,16, 6,6);
   Add(g, null, Stroke(Yellow, 2.8), Poly(false, 14.5,19.5, 17.5,22.5, 23.5,15.5));
  }

  static void SelectHatch(DrawingGroup g, Color accent) {
   var swatch = new RectangleGeometry(new Rect(4,7,17,19), 2, 2);
   Hatch(g, Ink, 1.8, swatch, 6.5);
   Add(g, null, Stroke(accent, 2.2), swatch);
   Dot(g, Fill(Dim), 25.5, 9.2, 2.4);
   Dot(g, Fill(Dim), 25.5, 22.8, 2.4);
   Add(g, null, Stroke(Ink, 2.0), new EllipseGeometry(new Point(25.5,16), 3.8, 3.8));
   Dot(g, Fill(Yellow), 25.5, 16, 2.4);
  }

  static void Drip(DrawingGroup g, Color accent) {
   RBox(g, null, Stroke(accent, 2.2), 4,6, 24,20, 3);
   Add(g, null, Stroke(Ink, 2.0), Poly(false, 8,11.5, 24,11.5, 24,17, 8,17, 8,22.5, 22,22.5));
   Dot(g, Fill(Yellow), 12, 11.5, 2.2);
   Dot(g, Fill(Yellow), 20, 17, 2.2);
   Dot(g, Fill(Yellow), 14, 22.5, 2.2);
  }

  static void Linetype(DrawingGroup g, Color accent) {
   Box(g, Fill(Ink), null, 7,6.5, 18,3.0);
   Box(g, Fill(Ink), null, 7,12.5, 12,3.0);
   Add(g, null, Stroke(accent, 2.4), Poly(false, 4,23, 10,23));
   Box(g, Fill(accent), null, 13,21.8, 2.4,2.4);
   Add(g, null, Stroke(accent, 2.4), Poly(false, 17.5,23, 23,23));
   Box(g, Fill(accent), null, 25.5,21.8, 2.4,2.4);
  }

  static void Layers(DrawingGroup g, Color accent) {
   Add(g, Fill(accent), null, Poly(true, 16,5, 27,10.5, 16,16, 5,10.5));
   Add(g, null, Stroke(Ink, 1.9), Poly(false, 5,16.5, 16,22, 27,16.5));
   Add(g, null, Stroke(Dim, 1.7), Poly(false, 5,22.5, 16,28, 27,22.5));
  }

  static void LayerAdd(DrawingGroup g, Color accent) {
   Add(g, Fill(accent), null, Poly(true, 14,5, 24,9.5, 14,14, 4,9.5));
   Add(g, null, Stroke(Ink, 1.7), Poly(false, 4,14.5, 14,19, 24,14.5));
   Add(g, null, Stroke(Yellow, 2.8), Poly(false, 24,18, 24,26));
   Add(g, null, Stroke(Yellow, 2.8), Poly(false, 20,22, 28,22));
  }

  static void Measure(DrawingGroup g, Color accent) {
   Add(g, null, Stroke(accent, 2.4), Poly(false, 5,17, 27,17));
   Add(g, null, Stroke(accent, 2.4), Poly(false, 5,13, 5,21));
   Add(g, null, Stroke(accent, 2.4), Poly(false, 27,13, 27,21));
   Add(g, null, Stroke(Ink, 1.6), Poly(false, 11,14.5, 11,19.5));
   Add(g, null, Stroke(Ink, 1.6), Poly(false, 16,14.5, 16,19.5));
   Add(g, null, Stroke(Ink, 1.6), Poly(false, 21,14.5, 21,19.5));
  }

  /// <summary>Tuyen ong gap khuc + duong dim song song ben duoi, mui ten hai dau.</summary>
  static void DimRoute(DrawingGroup g, Color accent) {
   // Tuyen ong: doan ngang roi be xuong (goc phai).
   Add(g, null, Stroke(Ink, 2.6), Poly(false, 5,10, 17,10, 26,20));
   Dot(g, Fill(accent), 17,10, 1.8);
   // Duong giong (tick) + duong dim hai dau.
   Add(g, null, Stroke(accent, 1.8), Poly(false, 5,14, 5,19));
   Add(g, null, Stroke(accent, 1.8), Poly(false, 17,14, 17,19));
   Add(g, null, Stroke(accent, 2.0), Poly(false, 5,16.5, 17,16.5));
   Add(g, Fill(Yellow), null, Poly(true, 5.6,16.5, 9,14.8, 9,18.2));
   Add(g, Fill(Yellow), null, Poly(true, 16.4,16.5, 13,14.8, 13,18.2));
  }

  /// <summary>Banh rang (bieu tuong quan ly/cai dat) tai tam cho truoc.</summary>
  static void Gear(DrawingGroup g, double cx, double cy, double outer, double inner, Color color) {
   var ring = new StreamGeometry();
   using (StreamGeometryContext c = ring.Open()) {
    for (int i = 0; i < 8; i++) {
     double a0 = i * Math.PI / 4;
     double a1 = a0 + Math.PI / 8;
     double a2 = a0 + Math.PI / 4;
     var p0 = new Point(cx + outer * Math.Cos(a0), cy + outer * Math.Sin(a0));
     var p1 = new Point(cx + inner * Math.Cos(a1), cy + inner * Math.Sin(a1));
     var p2 = new Point(cx + outer * Math.Cos(a2), cy + outer * Math.Sin(a2));
     if (i == 0) c.BeginFigure(p0, true, true);
     else c.LineTo(p0, true, false);
     c.LineTo(p1, true, false);
     c.LineTo(p2, true, false);
    }
   }
   ring.Freeze();
   Add(g, Fill(color), null, ring);
  }

  /// <summary>Dim nho + banh rang = quan ly dim cua TGIRR (QLD).</summary>
  static void DimManage(DrawingGroup g, Color accent) {
   // Duong dim gon o nua tren.
   Add(g, null, Stroke(accent, 1.6), Poly(false, 5,8, 5,12));
   Add(g, null, Stroke(accent, 1.6), Poly(false, 19,8, 19,12));
   Add(g, null, Stroke(accent, 1.8), Poly(false, 5,10, 19,10));
   Add(g, Fill(Yellow), null, Poly(true, 5.5,10, 8.6,8.5, 8.6,11.5));
   Add(g, Fill(Yellow), null, Poly(true, 18.5,10, 15.4,8.5, 15.4,11.5));
   // Banh rang goc phai duoi: thao tac (xem/xoa/cai dat).
   Gear(g, 21, 22, 8.2, 5.4, Ink);
   Add(g, Fill(Tile), null, new EllipseGeometry(new Point(21, 22), 3.0, 3.0));
  }

  static void Number(DrawingGroup g, Color accent) {   RBox(g, null, Stroke(accent, 2.2), 5,5, 15,11, 2.5);
   Add(g, Fill(Ink), null, Poly(true, 8,16, 13,16, 8,21));
   Box(g, Fill(Ink), null, 8,9, 9,2.8);
   Add(g, null, Stroke(Dim, 1.9), Poly(false, 16,21, 24,26));
   Dot(g, Fill(Yellow), 25.5, 27, 2.4);
  }

  static void Copy(DrawingGroup g, Color accent) {
   RBox(g, Fill(Tile), Stroke(accent, 2.0), 4,5, 13,13, 2);
   Box(g, Fill(Ink), null, 6.5,8, 8,1.9);
   Box(g, Fill(Ink), null, 6.5,12, 6,1.9);
   RBox(g, Fill(Tile), Stroke(Ink, 1.8), 12,13, 13,13, 2);
   Box(g, Fill(Ink), null, 14.5,16, 8,1.9);
   Box(g, Fill(Ink), null, 14.5,20, 6,1.9);
   Add(g, null, Stroke(Yellow, 2.6), Poly(false, 25.5,5, 25.5,11));
   Add(g, null, Stroke(Yellow, 2.6), Poly(false, 22.5,8, 28.5,8));
  }

  static void MTextToText(DrawingGroup g, Color accent) {
   // MText (khung doan van) -> nhieu dong Text roi nhau.
   RBox(g, Fill(Ink), null, 4,7, 12,18, 2);
   Add(g, null, Stroke(Tile, 1.7), Poly(false, 6.5,12, 13.5,12));
   Add(g, null, Stroke(Tile, 1.7), Poly(false, 6.5,16, 13.5,16));
   Add(g, null, Stroke(Tile, 1.7), Poly(false, 6.5,20, 11,20));
   Arrow(g, 17.2,16, 20,16);
   Box(g, Fill(Ink), null, 22,8.5, 6.5,2.8);
   Box(g, Fill(Ink), null, 22,14.6, 6.5,2.8);
   Box(g, Fill(Ink), null, 22,20.7, 6.5,2.8);
  }

  static void TextToMText(DrawingGroup g, Color accent) {
   // Nhieu dong Text roi -> 1 MText (khung doan van).
   Box(g, Fill(Ink), null, 4,8.5, 6.5,2.8);
   Box(g, Fill(Ink), null, 4,14.6, 6.5,2.8);
   Box(g, Fill(Ink), null, 4,20.7, 6.5,2.8);
   Arrow(g, 12,16, 14.8,16);
   RBox(g, Fill(Ink), null, 16.5,7, 12,18, 2);
   Add(g, null, Stroke(Tile, 1.7), Poly(false, 19,12, 26,12));
   Add(g, null, Stroke(Tile, 1.7), Poly(false, 19,16, 26,16));
   Add(g, null, Stroke(Tile, 1.7), Poly(false, 19,20, 23.5,20));
  }

  static void Palette(DrawingGroup g, Color accent) {
   RBox(g, null, Stroke(accent, 2.2), 3,4, 26,24, 3);
   Add(g, null, Stroke(Ink, 1.6), Poly(false, 3.5,10, 28.5,10));
   Box(g, Fill(accent), null, 6,13, 7.5,4.5);
   Box(g, Fill(Ink), null, 16,13, 7.5,4.5);
   Box(g, Fill(Ink), null, 6,20, 7.5,4.5);
   Box(g, Fill(accent), null, 16,20, 7.5,4.5);
   Star(g, 26,7.5, 3.0, 1.3, Yellow);
  }

  static void Quick(DrawingGroup g, Color accent) {
   Star(g, 16,14, 10, 4.3, Yellow);
   Add(g, null, Stroke(accent, 2.2), Poly(false, 5,27, 27,27));
  }

  static void Toolbar(DrawingGroup g, Color accent) {
   RBox(g, null, Stroke(accent, 2.2), 3,6, 26,20, 3);
   Box(g, Fill(Ink), null, 6,9, 5.5,5.5);
   Box(g, Fill(accent), null, 13.2,9, 5.5,5.5);
   Box(g, Fill(Ink), null, 20.4,9, 5.5,5.5);
   Dot(g, Fill(Dim), 7,22, 1.2);
   Dot(g, Fill(Dim), 10.5,22, 1.2);
   Dot(g, Fill(Dim), 14,22, 1.2);
  }

  static void Settings(DrawingGroup g, Color accent) {
   // Banh rang: 8 rang + lo giua.
   var ring = new StreamGeometry();
   using (StreamGeometryContext c = ring.Open()) {
    for (int i = 0; i < 8; i++) {
     double a0 = i * Math.PI / 4;
     double a1 = a0 + Math.PI / 8;
     double a2 = a0 + Math.PI / 4;
     var p0 = new Point(16 + 9.5 * Math.Cos(a0), 16 + 9.5 * Math.Sin(a0));
     var p1 = new Point(16 + 12.5 * Math.Cos(a1), 16 + 12.5 * Math.Sin(a1));
     var p2 = new Point(16 + 9.5 * Math.Cos(a2), 16 + 9.5 * Math.Sin(a2));
     if (i == 0) c.BeginFigure(p0, true, true);
     else c.LineTo(p0, true, false);
     c.LineTo(p1, true, false);
     c.LineTo(p2, true, false);
    }
   }
   ring.Freeze();
   Add(g, Fill(accent), null, ring);
   Add(g, Fill(Tile), null, new EllipseGeometry(new Point(16, 16), 4.4, 4.4));
   Add(g, null, Stroke(Ink, 1.6), new EllipseGeometry(new Point(16, 16), 4.4, 4.4));
   Dot(g, Fill(Yellow), 26.5, 6.5, 2.4);
  }

  static void TitleBlock(DrawingGroup g, Color accent) {
   // To giay (goc gap) + khung trong + o ten con trong (chua dien thong tin).
   var page = Poly(true, 6,4, 20,4, 26,10, 26,28, 6,28);
   Add(g, Fill(Color.FromRgb(38, 54, 74)), Stroke(Ink, 2.0), page);
   Add(g, null, Stroke(Ink, 1.8), Poly(false, 20,4, 20,10, 26,10));
   Add(g, null, Stroke(accent, 1.4), new RectangleGeometry(new Rect(9,7, 14, 18.5)));
   Add(g, null, Stroke(accent, 1.6), Poly(false, 9,20, 23,20));
   Add(g, null, Stroke(accent, 1.6), Poly(false, 9,23, 23,23));
   Add(g, null, Stroke(accent, 1.6), Poly(false, 16,20, 16,25.5));
  }

  static void TitleSync(DrawingGroup g, Color accent) {
   // To giay + o ten da dien thong tin, mui ten = dien dong loat.
   Box(g, null, Stroke(Ink, 2.0), 3,5, 16,22);
   Box(g, Fill(accent), null, 5,6.5, 12,6);
   Add(g, null, Stroke(Tile, 1.6), Poly(false, 6.5,9.5, 15.5,9.5));
   Add(g, null, Stroke(Ink, 1.7), Poly(false, 5,15.5, 17,15.5));
   Add(g, null, Stroke(Ink, 1.7), Poly(false, 5,19.5, 17,19.5));
   Add(g, null, Stroke(Ink, 1.7), Poly(false, 5,23.5, 13,23.5));
   Arrow(g, 20,16, 27.5,16);
  }

  /// <summary>DANHMUC: bang danh muc nhieu dong (header to mau + cac dong ke) + dau trang.</summary>
  static void TitleIndex(DrawingGroup g, Color accent) {
   Box(g, null, Stroke(Ink, 1.8), 4,7, 21,18);
   Box(g, Fill(accent), null, 6,9, 17,4.5);
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 6,17, 23,17));
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 6,21, 23,21));
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 12,13.5, 12,25));
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 18,13.5, 18,25));
   Add(g, Fill(accent), null, new EllipseGeometry(new Point(24.5, 24.5), 3.2, 3.2));
  }

  /// <summary>
  /// TGIRRIN: to giay in (khung) + bang profile tung layout (header to mau + cac dong ke) + mui ten
  /// ap xuong = "ap profile in cho layout".
  /// </summary>
  static void PrintProfile(DrawingGroup g, Color accent) {
   Box(g, null, Stroke(Ink, 2.0), 3,5, 20,22);
   Box(g, Fill(accent), null, 5,7, 16,4.2);
   Add(g, null, Stroke(Tile, 1.4), Poly(false, 6,14.5, 20,14.5));
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 6,18.5, 20,18.5));
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 6,22.5, 20,22.5));
   Add(g, null, Stroke(Ink, 1.3), Poly(false, 14,9.5, 14,24));
   Arrow(g, 21.5,10, 27,15.5);
  }

  static void Fallback(DrawingGroup g, Color accent) {   Add(g, null, Stroke(accent, 2.0), new EllipseGeometry(new Point(16, 16), 8, 8));
   Add(g, null, Stroke(Ink, 1.8), Poly(false, 16, 4, 16, 12));
   Add(g, null, Stroke(Ink, 1.8), Poly(false, 16, 28, 16, 20));
   Add(g, null, Stroke(Ink, 1.8), Poly(false, 4, 16, 12, 16));
   Add(g, null, Stroke(Ink, 1.8), Poly(false, 28, 16, 20, 16));
  }
 }
}
