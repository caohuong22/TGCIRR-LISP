using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
#if AUTOCAD
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
#elif ZWCAD
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.Colors;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
using ZwSoft.ZwCAD.Geometry;
using ZwSoft.ZwCAD.Runtime;
#elif GSTARCAD
using Gssoft.Gscad.ApplicationServices;
using Gssoft.Gscad.Colors;
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.EditorInput;
using Gssoft.Gscad.Geometry;
using Gssoft.Gscad.Runtime;
#endif

namespace Tgirrr.CadLisp {
 /// <summary>
 /// CVPL / CVP (xoa nguon) va CVPLG / CV2PL (giu nguon): chuyen LINE, ARC, CIRCLE,
 /// ELLIPSE, SPLINE, POLYLINE cu va REGION sang LWPOLYLINE, giu Layer/Mau/Net.
 /// </summary>
 public sealed class ConvertToPolylineCommands {
  const string FilterTypes = "LINE,ARC,CIRCLE,ELLIPSE,SPLINE,POLYLINE,LWPOLYLINE,REGION";

  sealed class EntityStyle {
   internal string Layer, Linetype;
   internal Color Color;
   internal LineWeight LineWeight;
   internal double LinetypeScale;
  }

  [CommandMethod("TGIRRCVPL")]
  public void ConvertDelete() { Run(false); }

  [CommandMethod("TGIRRCVP")]
  public void ConvertDeleteAlias() { Run(false); }

  [CommandMethod("TGIRRCVPLG")]
  public void ConvertKeep() { Run(true); }

  [CommandMethod("TGIRRCV2PL")]
  public void ConvertKeepAlias() { Run(true); }

  void Run(bool keep) {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   Editor ed = doc.Editor;
   var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, FilterTypes) });
   PromptSelectionResult selection = ed.SelectImplied();
   if (selection.Status != PromptStatus.OK || selection.Value == null || selection.Value.Count == 0)
    selection = ed.GetSelection(filter);
   if (selection.Status != PromptStatus.OK || selection.Value == null || selection.Value.Count == 0) {
    ed.WriteMessage("\nCVPL: Không có đối tượng nào được chọn.");
    return;
   }
   ed.WriteMessage("\n[CVPL] Quét chọn LINE/ARC/CIRCLE/ELLIPSE/SPLINE/POLYLINE/REGION"
    + (keep ? " (GIỮ đối tượng nguồn):" : " (XÓA đối tượng nguồn):"));
   int made = 0, skipped = 0;
   using (doc.LockDocument()) {
    foreach (ObjectId id in selection.Value.GetObjectIds()) {
     bool isRegion;
     using (Transaction tr = doc.TransactionManager.StartTransaction()) {
      Entity entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
      if (entity == null) { skipped++; continue; }
      isRegion = entity is Region;
      if (!isRegion && entity is Polyline) { skipped++; continue; }
      if (!isRegion && !(entity is Curve) && !(entity is Polyline2d) && !(entity is Polyline3d)) { skipped++; continue; }
     }
     try {
      int count = isRegion ? ConvertRegion(doc, ed, id, keep) : ConvertEntity(doc, id, keep);
      if (count > 0) made += count;
      else skipped++;
     } catch (System.Exception ex) {
      ed.WriteMessage("\nCVPL: Lỗi khi chuyển đối tượng - " + ex.Message);
      skipped++;
     }
    }
   }
   ed.WriteMessage("\nTGIRR [CVPL]: Đã chuyển " + made + " polyline mới"
    + (keep ? " (giữ nguồn)." : ", xóa đối tượng nguồn.")
    + " Bỏ qua " + skipped + " đối tượng.");
  }

  int ConvertEntity(Document doc, ObjectId id, bool keep) {
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    Entity entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
    if (entity == null) return 0;
    PolyPiece piece = PieceFrom(tr, entity);
    if (piece == null) return 0;
    var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForWrite);
    Polyline created = CreatePolyline(tr, space, piece, StyleOf(entity), piece.Elevation);
    // POLYLINE cu co be rong net (ConstantWidth) -> giu lai cho LWPOLYLINE moi.
    var oldPolyline = entity as Polyline2d;
    if (oldPolyline != null && oldPolyline.ConstantWidth != 0) created.ConstantWidth = oldPolyline.ConstantWidth;
    if (!keep) {
     entity.UpgradeOpen();
     entity.Erase();
    }
    tr.Commit();
    return 1;
   }
  }

  int ConvertRegion(Document doc, Editor ed, ObjectId id, bool keep) {
   EntityStyle style;
   double elevation;
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    Entity source = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
    if (source == null) return 0;
    style = StyleOf(source);
    elevation = source.GeometricExtents.MinPoint.Z;
   }
   ObjectId explodeId = id;
   if (keep) explodeId = CloneRegion(doc, id);
   if (explodeId.IsNull) return 0;
   // Duong 1: nguon goc la region tam (keep) hoac region nguon (khong keep).
   long rootHandle = RegionHandleOf(doc, explodeId);
   // Duong 2: chi nhung thuc the xuat hien SAU khi goi EXPLODE moi duoc coi la san pham.
   // Thuc the do tien trinh khac tao RA TRUOC lenh explode nam trong baseline nen KHONG BAO GIO bi
   // erase, du sau do van hoan tat/xoa o vong lap guard.
   HashSet<ObjectId> baseline = SpaceIds(doc);
   HashSet<string> added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   bool exploded = false;
   try {
    ed.Command("_.EXPLODE", explodeId);
    exploded = true;
    int guard = 0;
    while (guard++ < 5 && CommandActive("EXPLODE")) ed.Command("");
   } catch (System.Exception ex) {
    ed.WriteMessage("\nCVPL: Không explode được REGION - " + ex.Message);
   }
   if (!exploded) {
    if (keep) EraseQuietly(doc, explodeId);
    return 0;
   }
   // Quet lai toi da 5 lan (giu nguyen co che guard). Chi chot (freeze) tap san pham khi region goc
   // DA BIEN MAT - do la bang chung EXPLODE da chay xong va chi con hai cach: region->duong bien
   // (line/arc/ellipse/spline) hoac explode de quy (region con lai mang cung Handle goc).
   // Neu duong khac dang-canh tranh ve them vao khong gian, chung chi roi vao mot vong sai lech
   // KHONG duoc chot -> khong bi xoa.
   List<ObjectId> final = null;
   for (int pass = 0; pass < 5; pass++) {
    foreach (ObjectId candidate in SpaceIds(doc)) {
     if (!baseline.Contains(candidate)) added.Add(HandleOf(candidate));
    }
    final = ExplodeProductsOf(doc, added, rootHandle);
    if (final.Count > 0 && !SourceAlive(doc, explodeId)) break;
    ed.Command("");
   }
   final = ExplodeProductsOf(doc, added, rootHandle);
   if (final == null || final.Count == 0) {
    ed.WriteMessage("\nCVPL: REGION không tạo được đường biên.");
    if (keep) EraseQuietly(doc, explodeId);
    return 0;
   }
   int made = 0;
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForWrite);
    var geometry = new List<PolyPiece>();
    foreach (ObjectId pieceId in final) {
     Entity entity = tr.GetObject(pieceId, OpenMode.ForRead, false) as Entity;
     if (entity == null) continue;
     PolyPiece piece = PieceFrom(tr, entity);
     if (piece != null) geometry.Add(piece);
     entity.UpgradeOpen();
     entity.Erase();
    }
    foreach (PolyPiece piece in PolylineGeometry.Join(geometry, PolylineGeometry.JoinTolerance)) {
     CreatePolyline(tr, space, piece, style, elevation);
     made++;
    }
    tr.Commit();
   }
   // Don dep phong thu: nhanh keep=true explode mot BAN CLONE tam (explodeId chua duoc doi bao gio, chi
   // duoc gan = CloneRegion(doc, id) o dau ham). Neu EXPLODE khong tu tieu thu nguon (edge case cua host),
   // clone se song lai sau khi polyline da tao xong -> 2 region chong nhau. Chi xoa khi chinh clone con song;
   // SourceAlive/EraseQuietly deu an toan khi clone da bi EXPLODE xoa.
   if (keep && made > 0 && explodeId != id && SourceAlive(doc, explodeId)) EraseQuietly(doc, explodeId);
   return made;
  }

  // Snap handle cua mot doi tuong ve long; ObjectId.Null (handle rong) tra ve -1.
  static long RegionHandleOf(Document doc, ObjectId id) {
   string handle = HandleOf(id);
   return handle.Length == 0 ? -1L : FromHex(handle);
  }

  static string HandleOf(ObjectId id) {
   if (id.IsNull || id.IsErased) return string.Empty;
   return id.Handle.Value.ToString();
  }

  static long FromHex(string value) {
   long result = 0;
   foreach (char c in value) {
    int digit;
    if (c >= '0' && c <= '9') digit = c - '0';
    else if (c >= 'A' && c <= 'F') digit = c - 'A' + 10;
    else if (c >= 'a' && c <= 'f') digit = c - 'a' + 10;
    else return -1L;
    if (result > (long.MaxValue >> 4)) return -1L;
    result = (result << 4) | (uint)digit;
   }
   return result;
  }

  // Region nguon con song (dang duoc mo de doc) => EXPLODE chua hoan tat.
  static bool SourceAlive(Document doc, ObjectId id) {
   if (id.IsNull || id.IsErased) return false;
   try {
    if (!id.IsValid) return false;
    using (Transaction tr = doc.TransactionManager.StartTransaction()) {
     return tr.GetObject(id, OpenMode.ForRead, false) != null;
    }
   } catch (System.Exception) {
    return false;
   }
  }

  // Loc tap ung vien (handle moi xuat hien SAU lenh explode) ve dung san pham cua region:
  //  - Line/Arc/Circle/Ellipse/Spline: bien cua region -> nhan (region tron explode ra CIRCLE).
  //  - Region: chi nhan neu Handle CUNG goc (san pham explode de quy cua chinh no); neu Handle khac
  //    thi do la region khac do tien trinh khac tao -> bo qua, khong gom, khong xoa.
  //  - Loai khac: bo qua.
  static List<ObjectId> ExplodeProductsOf(Document doc, HashSet<string> added, long handle) {
   var result = new List<ObjectId>();
   if (added.Count == 0) return result;
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForRead);
    foreach (ObjectId candidate in space) {
     if (candidate.IsErased) continue;
     string handleText = HandleOf(candidate);
     if (handleText.Length == 0 || !added.Contains(handleText)) continue;
     if (FromHex(handleText) == handle) continue;
     Entity entity = tr.GetObject(candidate, OpenMode.ForRead, false) as Entity;
     if (entity == null) continue;
     if (entity is Line || entity is Arc || entity is Circle || entity is Ellipse || entity is Spline || entity is Region) {
      result.Add(candidate);
     }
    }
   }
   return result;
  }

  ObjectId CloneRegion(Document doc, ObjectId id) {
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    var region = tr.GetObject(id, OpenMode.ForRead, false) as Region;
    if (region == null) return ObjectId.Null;
    var clone = (Region)region.Clone();
    var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForWrite);
    space.AppendEntity(clone);
    tr.AddNewlyCreatedDBObject(clone, true);
    tr.Commit();
    return clone.ObjectId;
   }
  }

  void EraseQuietly(Document doc, ObjectId id) {
   try {
    using (Transaction tr = doc.TransactionManager.StartTransaction()) {
     Entity entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
     if (entity == null || entity.IsErased) return;
     entity.UpgradeOpen();
     entity.Erase();
     tr.Commit();
    }
   } catch (System.Exception) { }
  }

  HashSet<ObjectId> SpaceIds(Document doc) {
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForRead);
    return new HashSet<ObjectId>(space.Cast<ObjectId>());
   }
  }

  static bool CommandActive(string name) {
   string commands = Application.GetSystemVariable("CMDNAMES") as string;
   return commands != null && commands.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0;
  }

  static EntityStyle StyleOf(Entity entity) {
   return new EntityStyle {
    Layer = entity.Layer,
    Color = entity.Color,
    Linetype = entity.Linetype,
    LineWeight = entity.LineWeight,
    LinetypeScale = entity.LinetypeScale
   };
  }

  static PolyPiece PieceFrom(Transaction tr, Entity entity) {
   var line = entity as Line;
   if (line != null) {
    PolyPiece piece = PolylineGeometry.Line(Vertex(line.StartPoint), Vertex(line.EndPoint));
    piece.Elevation = line.StartPoint.Z;
    return piece;
   }
   var arc = entity as Arc;
   if (arc != null) {
    // Cung tron day du (start == end): bulge tan(pi/2) cuc lon -> dung vong tron 4 diem.
    PolyPiece piece = PolylineGeometry.Sweep(arc.StartAngle, arc.EndAngle) >= 2 * Math.PI - 1e-9
     ? PolylineGeometry.Circle(arc.Center.X, arc.Center.Y, arc.Radius, arc.Center.Z)
     : PolylineGeometry.Arc(arc.Center.X, arc.Center.Y, arc.Radius, arc.StartAngle, arc.EndAngle, arc.Center.Z);
    piece.Elevation = arc.Center.Z;
    return piece;
   }
   var circle = entity as Circle;
   if (circle != null) {
    PolyPiece piece = PolylineGeometry.Circle(circle.Center.X, circle.Center.Y, circle.Radius, circle.Center.Z);
    piece.Elevation = circle.Center.Z;
    return piece;
   }
   var poly2d = entity as Polyline2d;
   if (poly2d != null) return FromOldPolyline(tr, (IEnumerable)poly2d, poly2d.Closed, 0);
   var poly3d = entity as Polyline3d;
   if (poly3d != null) return FromOldPolyline(tr, (IEnumerable)poly3d, poly3d.Closed, 0);
   var curve = entity as Curve;
   if (curve != null) {
    var points = new List<PolyVertex>();
    double first = curve.StartParam;
    double last = curve.EndParam;
    for (int i = 0; i <= PolylineGeometry.SampleCount; i++) {
     double param = first + (last - first) * i / PolylineGeometry.SampleCount;
     points.Add(Vertex(curve.GetPointAtParameter(param)));
    }
    bool closed = PolylineGeometry.Near(points[0], points[points.Count - 1], 1e-7);
    PolyPiece piece = PolylineGeometry.Sampled(points, closed, 0);
    if (piece != null) piece.Elevation = curve.GetPointAtParameter(first).Z;
    return piece;
   }
   return null;
  }

  static PolyPiece FromOldPolyline(Transaction tr, IEnumerable vertices, bool closed, double elevation) {
   var points = new List<PolyVertex>();
   var bulges = new List<double>();
   bool elevationSet = false;
   foreach (ObjectId vertexId in vertices) {
    var vertex2d = tr.GetObject(vertexId, OpenMode.ForRead) as Vertex2d;
    if (vertex2d != null) {
     points.Add(Vertex(vertex2d.Position));
     bulges.Add(vertex2d.Bulge);
     if (!elevationSet) { elevation = vertex2d.Position.Z; elevationSet = true; }
     continue;
    }
    var vertex3d = tr.GetObject(vertexId, OpenMode.ForRead) as PolylineVertex3d;
    if (vertex3d != null) {
     points.Add(Vertex(vertex3d.Position));
     bulges.Add(0.0);
     // POLYLINE 3D: giu Z dinh dau tien (LWPOLYLINE la 2D, dinh lech Z bi ha ve mat phang nay).
     if (!elevationSet) { elevation = vertex3d.Position.Z; elevationSet = true; }
    }
   }
   PolyPiece piece = PolylineGeometry.FromVertices(points, bulges, closed, elevation);
   return piece;
  }

  static PolyVertex Vertex(Point3d point) { return new PolyVertex(point.X, point.Y); }

  static Polyline CreatePolyline(Transaction tr, BlockTableRecord space, PolyPiece piece, EntityStyle style, double elevation) {
   var polyline = new Polyline();
   for (int i = 0; i < piece.Points.Count; i++) {
    double bulge = i < piece.Bulges.Count ? piece.Bulges[i] : 0.0;
    polyline.AddVertexAt(i, new Point2d(piece.Points[i].X, piece.Points[i].Y), bulge, 0, 0);
   }
   polyline.Closed = piece.Closed;
   polyline.Elevation = piece.Elevation != 0 ? piece.Elevation : elevation;
   if (style != null) {
    polyline.Layer = style.Layer;
    polyline.Color = style.Color;
    polyline.Linetype = style.Linetype;
    polyline.LineWeight = style.LineWeight;
    polyline.LinetypeScale = style.LinetypeScale;
   }
   space.AppendEntity(polyline);
   tr.AddNewlyCreatedDBObject(polyline, true);
   return polyline;
  }
 }
}
