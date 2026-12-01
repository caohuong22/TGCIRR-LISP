using System;
using System.Collections.Generic;
using System.Linq;
using Tgirrr.CadLisp;

class Tests {
 static int passed;
 static void Check(string name, bool ok) { if (!ok) throw new Exception("FAILED: " + name); Console.WriteLine("PASS: " + name); passed++; }
 static PolyVertex P(double x, double y) { return new PolyVertex(x, y); }
 static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

 static void Main() {
  // --- Line / Arc / Circle ---
  var line = PolylineGeometry.Line(P(0, 0), P(10, 5));
  Check("line points", line.Points.Count == 2 && Near(line.Points[1].X, 10) && Near(line.Points[1].Y, 5));
  Check("line not closed", !line.Closed && line.Bulges.Count == 1 && Near(line.Bulges[0], 0));

  var arc = PolylineGeometry.Arc(0, 0, 5, 0, Math.PI / 2, 2);
  Check("arc endpoints", Near(arc.Points[0].X, 5) && Near(arc.Points[0].Y, 0) && Near(arc.Points[1].X, 0) && Near(arc.Points[1].Y, 5));
  Check("arc bulge", arc.Bulges.Count == 1 && Math.Abs(arc.Bulges[0] - Math.Tan(Math.PI / 8)) < 1e-9);
  Check("arc elevation", Near(arc.Elevation, 2));

  var half = PolylineGeometry.Arc(0, 0, 1, Math.PI, 0, 0);
  Check("arc wraps past 2pi", half.Bulges.Count == 1 && Math.Abs(half.Bulges[0] - 1.0) < 1e-9);

  var circle = PolylineGeometry.Circle(1, 2, 5, 3);
  Check("circle 4 points closed", circle.Points.Count == 4 && circle.Closed && circle.Bulges.Count == 4);
  Check("circle bulges", circle.Bulges.All(b => Math.Abs(b - Math.Tan(Math.PI / 8)) < 1e-9));
  Check("circle elevation", Near(circle.Elevation, 3));

  // --- Sample + closed detection ---
  var sampled = PolylineGeometry.Sampled(new[] { P(0, 0), P(10, 0), P(10, 10), P(0, 0) }, true, 0);
  Check("sampled drops duplicate end", sampled.Points.Count == 3 && sampled.Closed);
  var sampledOpen = PolylineGeometry.Sampled(new[] { P(0, 0), P(5, 5), P(10, 0) }, false, 0);
  Check("sampled open", sampledOpen.Points.Count == 3 && !sampledOpen.Closed && sampledOpen.Bulges.Count == 2);
  Check("sampled too few", PolylineGeometry.Sampled(new[] { P(0, 0) }, false, 0) == null);

  // --- Reverse ---
  var open = PolylineGeometry.FromVertices(new[] { P(0, 0), P(10, 0), P(20, 0) }, new[] { 0.5, 0.0 }, false, 0);
  var reversed = PolylineGeometry.Reverse(open);
  Check("reverse open points", reversed.Points[0].X == 20 && reversed.Points[2].X == 0);
  Check("reverse open bulges", Math.Abs(reversed.Bulges[0]) < 1e-9 && Math.Abs(reversed.Bulges[1] + 0.5) < 1e-9);

  var loop = PolylineGeometry.FromVertices(new[] { P(0, 0), P(10, 0), P(10, 10), P(0, 10) }, new[] { 1.0, 2.0, 3.0, 4.0 }, true, 0);
  var loopBack = PolylineGeometry.Reverse(loop);
  Check("reverse closed points", loopBack.Points[0].X == 0 && loopBack.Points[0].Y == 10 && loopBack.Points[3].X == 0 && loopBack.Points[3].Y == 0);
  Check("reverse closed bulges", loopBack.Bulges.SequenceEqual(new[] { -3.0, -2.0, -1.0, -4.0 }));

  // --- Join ---
  var a = PolylineGeometry.Line(P(0, 0), P(10, 0));
  var b = PolylineGeometry.Line(P(10, 0), P(10, 10));
  var joined = PolylineGeometry.Join(new[] { a, b }, 1e-6);
  Check("join two lines", joined.Count == 1 && joined[0].Points.Count == 3 && !joined[0].Closed);

  var reversedPiece = PolylineGeometry.Line(P(10, 10), P(10, 0));
  var joinedReverse = PolylineGeometry.Join(new[] { a, reversedPiece }, 1e-6);
  Check("join reversed piece", joinedReverse.Count == 1 && Near(joinedReverse[0].Points[2].Y, 10));

  var square = new[] {
   PolylineGeometry.Line(P(0, 0), P(10, 0)),
   PolylineGeometry.Line(P(10, 0), P(10, 10)),
   PolylineGeometry.Line(P(10, 10), P(0, 10)),
   PolylineGeometry.Line(P(0, 10), P(0, 0))
  };
  var closed = PolylineGeometry.Join(square, 1e-6);
  Check("join closes square", closed.Count == 1 && closed[0].Closed && closed[0].Points.Count == 4);
  Check("join closed bulges", closed[0].Bulges.Count == 4);

  var separate = PolylineGeometry.Join(new[] { PolylineGeometry.Line(P(0, 0), P(1, 0)), PolylineGeometry.Line(P(5, 5), P(6, 5)) }, 1e-6);
  Check("join keeps separate pieces", separate.Count == 2);

  var alreadyClosed = PolylineGeometry.Circle(0, 0, 1, 0);
  var kept = PolylineGeometry.Join(new[] { alreadyClosed }, 1e-6);
  Check("join keeps closed input", kept.Count == 1 && kept[0].Closed && kept[0].Points.Count == 4);

  var gap = PolylineGeometry.Line(P(0, 0), P(10, 0));
  var nearGap = PolylineGeometry.Line(P(10.0000005, 0), P(20, 0));
  Check("join tolerance", PolylineGeometry.Join(new[] { gap, nearGap }, 1e-6).Count == 1);
  Check("join outside tolerance", PolylineGeometry.Join(new[] { gap, PolylineGeometry.Line(P(10.001, 0), P(20, 0)) }, 1e-6).Count == 2);

  Check("join ignores short pieces", PolylineGeometry.Join(new[] { PolylineGeometry.Line(P(0, 0), P(0, 0)), a }, 1e-6).Count == 1);
  var zeroJoin = PolylineGeometry.Join(new[] { PolylineGeometry.Line(P(0, 0), P(0, 0)), a }, 1e-6);
  Check("join drops zero-length piece", zeroJoin.Count == 1 && zeroJoin[0].Points.Count == 2);

  // --- Join hai phia: khong phu thuoc thu tu manh (REGION explode co the tra manh xao tron) ---
  var shuffledSquare = new[] {
   PolylineGeometry.Line(P(10, 10), P(0, 10)),
   PolylineGeometry.Line(P(0, 0), P(10, 0)),
   PolylineGeometry.Line(P(0, 10), P(0, 0)),
   PolylineGeometry.Line(P(10, 0), P(10, 10))
  };
  var shuffledClosed = PolylineGeometry.Join(shuffledSquare, 1e-6);
  Check("join shuffled order closes loop", shuffledClosed.Count == 1 && shuffledClosed[0].Closed && shuffledClosed[0].Points.Count == 4);

  var scrambledOpen = PolylineGeometry.Join(new[] {
   PolylineGeometry.Line(P(20, 0), P(30, 0)),
   PolylineGeometry.Line(P(0, 0), P(10, 0)),
   PolylineGeometry.Line(P(10, 0), P(20, 0)) }, 1e-6);
  Check("join scrambled open chain", scrambledOpen.Count == 1 && scrambledOpen[0].Points.Count == 4
   && Near(scrambledOpen[0].Points[0].X, 0) && Near(scrambledOpen[0].Points[3].X, 30));

  // Manh dau tien nam giua chuoi: phai noi nguoc ve dau (prepend).
  var mid = PolylineGeometry.Line(P(10, 0), P(20, 0));
  var prepended = PolylineGeometry.Join(new[] { mid, PolylineGeometry.Line(P(0, 0), P(10, 0)) }, 1e-6);
  Check("join prepends head piece", prepended.Count == 1 && prepended[0].Points.Count == 3
   && Near(prepended[0].Points[0].X, 0) && Near(prepended[0].Points[2].X, 20));

  var prependedRev = PolylineGeometry.Join(new[] { mid, PolylineGeometry.Line(P(10, 0), P(0, 0)) }, 1e-6);
  Check("join prepends reversed piece", prependedRev.Count == 1 && prependedRev[0].Points.Count == 3
   && Near(prependedRev[0].Points[0].X, 0) && Near(prependedRev[0].Points[2].X, 20));

  // Bulge giu dung dau khi noi vao dau chuoi.
  var arcHead = PolylineGeometry.FromVertices(new[] { P(0, 0), P(10, 0) }, new[] { 0.5 }, false, 0);
  var arcPrepend = PolylineGeometry.Join(new[] { mid, arcHead }, 1e-6);
  Check("prepend keeps bulge sign", arcPrepend.Count == 1 && arcPrepend[0].Bulges.Count == 2
   && Math.Abs(arcPrepend[0].Bulges[0] - 0.5) < 1e-9 && Math.Abs(arcPrepend[0].Bulges[1]) < 1e-9);

  var arcHeadRev = PolylineGeometry.FromVertices(new[] { P(10, 0), P(0, 0) }, new[] { 0.5 }, false, 0);
  var arcPrependRev = PolylineGeometry.Join(new[] { mid, arcHeadRev }, 1e-6);
  Check("prepend reversed flips bulge", arcPrependRev.Count == 1 && arcPrependRev[0].Bulges.Count == 2
   && Math.Abs(arcPrependRev[0].Bulges[0] + 0.5) < 1e-9 && Math.Abs(arcPrependRev[0].Bulges[1]) < 1e-9);

  // --- FromVertices padding ---
  var padded = PolylineGeometry.FromVertices(new[] { P(0, 0), P(1, 1) }, null, false, 0);
  Check("bulges padded", padded.Bulges.Count == 1 && padded.Bulges[0] == 0);

  // --- TDL: dim theo tuyen ong ---
  var route = DimRouteService.Segments(
   new[] { new PolyVertex(0, 0), new PolyVertex(10, 0), new PolyVertex(10, 10) },
   new[] { 0.0, 0.0 }, false);
  Check("route splits straight segments", route.Count == 2);
  Check("route keeps order", Math.Abs(route[1].X1 - 10) < 1e-9 && Math.Abs(route[1].Y2 - 10) < 1e-9);
  Check("route skips zero length", DimRouteService.Segments(
   new[] { new PolyVertex(0, 0), new PolyVertex(0, 0), new PolyVertex(5, 0) },
   new[] { 0.0, 0.0 }, false).Count == 1);

  // Cung tron: bulge tan(90/4) = nua duong tron.
  double arcBulge = Math.Tan(Math.PI / 8.0);
  var arcSegments = DimRouteService.Segments(
   new[] { new PolyVertex(0, 0), new PolyVertex(10, 0) }, new[] { arcBulge }, false);
  var arcSegment = arcSegments[0];
  Check("route arc detected", arcSegment.IsArc && Math.Abs(arcSegment.SweepAngle - Math.PI / 2) < 1e-9);
  Check("route arc radius", Math.Abs(arcSegment.Radius - 10.0 / (2.0 * Math.Sin(Math.PI / 4.0))) < 1e-9);
  Check("route arc length", Math.Abs(arcSegment.ArcLength - arcSegment.Radius * Math.PI / 2) < 1e-9);
  Check("route arc center is above chord", arcSegment.CenterY > 0.1);
  Check("route arc mid on circle",
   Math.Abs(Math.Sqrt(Math.Pow(arcSegment.ArcMidX - arcSegment.CenterX, 2) + Math.Pow(arcSegment.ArcMidY - arcSegment.CenterY, 2)) - arcSegment.Radius) < 1e-9);

  // Diem dat dim: lech vuong goc, doi phia theo side.
  var straight = DimRouteService.Segments(new[] { new PolyVertex(0, 0), new PolyVertex(10, 0) }, new[] { 0.0 }, false)[0];
  double dx, dy;
  DimRouteService.DimPoint(straight, 5, 1, out dx, out dy);
  Check("dim point offset left", Math.Abs(dx - 5) < 1e-9 && Math.Abs(dy - 5) < 1e-9);
  DimRouteService.DimPoint(straight, 5, -1, out dx, out dy);
  Check("dim point offset right", Math.Abs(dy + 5) < 1e-9);
  Check("side sign picks left", DimRouteService.SideSign(straight, 5, 8) == 1);
  Check("side sign picks right", DimRouteService.SideSign(straight, 5, -8) == -1);

  // Tuyen chay doc: trai la phia -X.
  var vertical = DimRouteService.Segments(new[] { new PolyVertex(0, 0), new PolyVertex(0, 10) }, new[] { 0.0 }, false)[0];
  DimRouteService.DimPoint(vertical, 2, 1, out dx, out dy);
  Check("vertical route offsets to -X", Math.Abs(dx + 2) < 1e-9 && Math.Abs(dy - 5) < 1e-9);

  Check("route total length", Math.Abs(DimRouteService.TotalLength(route) - 20.0) < 1e-9);
  Check("route length text", DimRouteService.Length(1234.5) == "1234.5");

  Console.WriteLine($"CVPL regression: {passed} tests passed.");
 }
}
