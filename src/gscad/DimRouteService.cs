using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tgirrr.CadLisp {
 /// <summary>Mot doan cua tuyen ong da chuan hoa: diem dau, diem cuoi, bulge.</summary>
 internal sealed class RouteSegment {
  internal double X1, Y1, X2, Y2, Bulge;

  internal bool IsArc { get { return Math.Abs(Bulge) > 1e-9; } }

  internal double Dx { get { return X2 - X1; } }
  internal double Dy { get { return Y2 - Y1; } }
  internal double ChordLength { get { return Math.Sqrt(Dx * Dx + Dy * Dy); } }
  internal double MidX { get { return (X1 + X2) / 2.0; } }
  internal double MidY { get { return (Y1 + Y2) / 2.0; } }

  /// <summary>Goc quet co dau (radian): duong = cung nguoc chieu kim dong ho.</summary>
  internal double SweepAngle { get { return 4.0 * Math.Atan(Bulge); } }
  internal double Radius {
   get {
    if (!IsArc) return 0.0;
    double half = Math.Abs(SweepAngle) / 2.0;
    double s = Math.Sin(half);
    return Math.Abs(s) < 1e-12 ? 0.0 : ChordLength / (2.0 * s);
   }
  }
  internal double ArcLength { get { return IsArc ? Radius * Math.Abs(SweepAngle) : ChordLength; } }
  internal double Length { get { return IsArc ? ArcLength : ChordLength; } }

  internal double CenterX {
   get {
    double len = ChordLength;
    if (len < 1e-12 || !IsArc) return MidX;
    double r = Radius;
    double offset = r * Math.Cos(SweepAngle / 2.0) * Math.Sign(SweepAngle);
    return MidX + (-Dy / len) * offset;
   }
  }
  internal double CenterY {
   get {
    double len = ChordLength;
    if (len < 1e-12 || !IsArc) return MidY;
    double r = Radius;
    double offset = r * Math.Cos(SweepAngle / 2.0) * Math.Sign(SweepAngle);
    return MidY + (Dx / len) * offset;
   }
  }

  /// <summary>Diem giua cung (hoac giua doan thang) - dung dat dim ban kinh.</summary>
  internal double ArcMidX {
   get {
    if (!IsArc) return MidX;
    double a = Math.Atan2(Y1 - CenterY, X1 - CenterX) + SweepAngle / 2.0;
    return CenterX + Radius * Math.Cos(a);
   }
  }
  internal double ArcMidY {
   get {
    if (!IsArc) return MidY;
    double a = Math.Atan2(Y1 - CenterY, X1 - CenterX) + SweepAngle / 2.0;
    return CenterY + Radius * Math.Sin(a);
   }
  }
 }

 /// <summary>Cai dat cua TDL (dim theo tuyen ong).</summary>
 internal sealed class DimRouteSettings {
  internal double Offset = 20.0;
  /// <summary>Chord = dim day cung, Radius = dim ban kinh, Skip = bo qua cung.</summary>
  internal string ArcMode = "Chord";
  /// <summary>Left / Right / Pick.</summary>
  internal string Side = "Pick";

  internal DimRouteSettings Clone() {
   return new DimRouteSettings { Offset = Offset, ArcMode = ArcMode, Side = Side };
  }

  internal static DimRouteSettings Load() {
   var settings = new DimRouteSettings();
   try {
    string path = DimRouteStore.FilePath;
    if (!File.Exists(path)) return settings;
    foreach (string line in File.ReadAllLines(path, Encoding.UTF8)) {
     if (line == null) continue;
     int eq = line.IndexOf('=');
     if (eq <= 0) continue;
     string key = line.Substring(0, eq).Trim().ToLowerInvariant();
     string value = line.Substring(eq + 1).Trim();
     double number;
     if (key == "offset" && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && number > 0)
      settings.Offset = number;
     else if (key == "arcmode" && value.Length > 0) settings.ArcMode = value;
     else if (key == "side" && value.Length > 0) settings.Side = value;
    }
   } catch { }
   return settings;
  }

  internal void Save() {
   try { DimRouteStore.Write(this); } catch { }
  }
 }

 internal static class DimRouteStore {
  internal static string FilePath {
   get {
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    return Path.Combine(appData, "TGIRR", "dim-route.txt");
   }
  }

  internal static void Write(DimRouteSettings settings) {
   string path = DimRouteStore.FilePath;
   string dir = Path.GetDirectoryName(path);
   if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
   File.WriteAllLines(path, new[] {
    "v1",
    "offset=" + settings.Offset.ToString("0.###", CultureInfo.InvariantCulture),
    "arcmode=" + settings.ArcMode,
    "side=" + settings.Side
   }, new UTF8Encoding(false));
  }
 }

 /// <summary>Hinh hoc thuan C# cho TDL: tach tuyen ong thanh doan va tinh diem dat dim.</summary>
 internal static class DimRouteService {
  internal const double MinLength = 1e-6;

  /// <summary>Tach cac dinh (kem bulge) thanh danh sach doan; bo doan dai ~ 0.</summary>
  internal static List<RouteSegment> Segments(IList<PolyVertex> points, IList<double> bulges, bool closed) {
   var result = new List<RouteSegment>();
   if (points == null || points.Count < 2) return result;
   int count = closed ? points.Count : points.Count - 1;
   for (int i = 0; i < count; i++) {
    PolyVertex a = points[i];
    PolyVertex b = points[(i + 1) % points.Count];
    double bulge = bulges != null && i < bulges.Count ? bulges[i] : 0.0;
    var segment = new RouteSegment { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Bulge = bulge };
    if (segment.ChordLength < MinLength) continue;
    result.Add(segment);
   }
   return result;
  }

  /// <summary>Doan thang/cung don le (Line, Arc) thanh mot doan cua tuyen.</summary>
  internal static RouteSegment Single(double x1, double y1, double x2, double y2, double bulge) {
   return new RouteSegment { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Bulge = bulge };
  }

  /// <summary>Phap tuyen trai cua doan (don vi): quay vector huong 90 do nguoc chieu kim dong ho.</summary>
  internal static void LeftNormal(RouteSegment segment, out double nx, out double ny) {
   double len = segment.ChordLength;
   if (len < MinLength) { nx = 0; ny = 1; return; }
   nx = -segment.Dy / len;
   ny = segment.Dx / len;
  }

  /// <summary>+1 neu diem di qua ben trai doan, -1 neu ben phai (theo huong di).</summary>
  internal static int SideSign(RouteSegment segment, double px, double py) {
   double nx, ny;
   LeftNormal(segment, out nx, out ny);
   double dot = (px - segment.MidX) * nx + (py - segment.MidY) * ny;
   return dot >= 0 ? 1 : -1;
  }

  /// <summary>Diem dat duong dim: lech khoang cach ve phia cho truoc (side = +1 trai, -1 phai).</summary>
  internal static void DimPoint(RouteSegment segment, double distance, int side, out double x, out double y) {
   double nx, ny;
   LeftNormal(segment, out nx, out ny);
   x = segment.MidX + nx * distance * side;
   y = segment.MidY + ny * distance * side;
  }

  /// <summary>Diem tren cung cach day cung khoang cach (dung cho leader cua dim ban kinh).</summary>
  internal static void ArcLeaderPoint(RouteSegment segment, double distance, int side, out double x, out double y) {
   if (!segment.IsArc) { DimPoint(segment, distance, side, out x, out y); return; }
   double nx, ny;
   LeftNormal(segment, out nx, out ny);
   double sign = Math.Sign(segment.SweepAngle);
   x = segment.ArcMidX + nx * distance * side * sign;
   y = segment.ArcMidY + ny * distance * side * sign;
  }

  /// <summary>Tong chieu dai tuyen (doan thang + cung) - de bao cao sau khi dim.</summary>
  internal static double TotalLength(IEnumerable<RouteSegment> segments) {
   double total = 0;
   if (segments == null) return 0;
   foreach (RouteSegment segment in segments) if (segment.Length > 0) total += segment.Length;
   return total;
  }

  internal static string Length(double value) {
   return value.ToString("0.###", CultureInfo.InvariantCulture);
  }
 }
}
