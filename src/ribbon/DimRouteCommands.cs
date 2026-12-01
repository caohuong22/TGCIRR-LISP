using System;
using System.Collections.Generic;
using System.Globalization;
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
 /// TDL: dim chieu dai theo tuyen ong. Chon mot hoac nhieu Line/Arc/Polyline cua tuyen,
 /// tool tach tuyen thanh tung doan (ke ca cung tron theo bulge), roi dat dim thang hang
 /// lech ve mot phia. Dim do tool tao nam tren layer TG-DIM va co XData TGIRR_DIM de lan
 /// chay sau tu xoa dim cu cua dung tuyen do (khong nhan ban).
 /// </summary>
 public sealed class DimRouteCommands {
  const string LayerName = "TG-DIM";
  const string AppName = "TGIRR_DIM";
  const string FilterTypes = "LINE,ARC,LWPOLYLINE";
  const double JoinTolerance = 1e-3;

  sealed class Piece {
   internal ObjectId Source;
   internal double Z;
   internal readonly List<RouteSegment> Segments = new List<RouteSegment>();
  }

  sealed class Settings {
   internal double Offset;
   internal string ArcMode;
   internal string Side;
  }

  [CommandMethod("TGIRRTDL")]
  [CommandMethod("TGIRRDIMROUTE")]
  public void Run() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   Editor ed = doc.Editor;

   var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, FilterTypes) });
   // Nhan tap chon truoc (QLD re-dim, hoac nguoi dung chon tuyen roi go TDL).
   PromptSelectionResult selection = ed.SelectImplied();
   if (selection.Status != PromptStatus.OK || selection.Value == null || selection.Value.Count == 0) {
    selection = ed.GetSelection(new PromptSelectionOptions {
     MessageForAdding = "\nChọn tuyến ống (Line/Arc/Polyline) cần dim: "
    }, filter);
   } else {
    ed.SetImpliedSelection(new ObjectId[0]);
   }
   if (selection.Status != PromptStatus.OK || selection.Value == null || selection.Value.Count == 0) {
    ed.WriteMessage("\nTDL: Không có tuyến ống nào được chọn.");
    return;
   }

   List<Piece> pieces = ReadPieces(doc, selection.Value.GetObjectIds());
   if (pieces.Count == 0) {
    ed.WriteMessage("\nTDL: Tuyến đã chọn không có đoạn nào dùng được (đoạn dài ~ 0).");
    return;
   }
   Order(pieces);

   DimRouteSettings saved = DimRouteSettings.Load();
   var options = new Settings { Offset = saved.Offset, ArcMode = saved.ArcMode, Side = saved.Side };

   var offsetOptions = new PromptDoubleOptions("\nKhoảng lệch dim so với tuyến <" + DimRouteService.Length(options.Offset) + ">: ") {
    DefaultValue = options.Offset,
    UseDefaultValue = true,
    AllowNone = false,
    AllowNegative = false,
    AllowZero = false
   };
   PromptDoubleResult offset = ed.GetDouble(offsetOptions);
   if (offset.Status != PromptStatus.OK) { ed.WriteMessage("\nTDL: Đã huỷ."); return; }
   options.Offset = offset.Value;

   string arcDefault = options.ArcMode == "Radius" ? "B" : options.ArcMode == "Skip" ? "K" : "D";
   string sideDefault = options.Side == "Right" ? "P" : options.Side == "Pick" ? "C" : "T";
   var arcOptions = new PromptKeywordOptions(
    "\nCung tròn: [D]ây cung/[B]án kính/[K]hông dim <" + arcDefault + ">: ") {
    AllowNone = true
   };
   arcOptions.Keywords.Add("D");
   arcOptions.Keywords.Add("B");
   arcOptions.Keywords.Add("K");
   arcOptions.Keywords.Default = arcDefault;
   PromptResult arc = ed.GetKeywords(arcOptions);
   if (arc.Status == PromptStatus.Cancel) { ed.WriteMessage("\nTDL: Đã huỷ."); return; }
   if (arc.Status == PromptStatus.OK) {
    string key = arc.StringResult.ToUpperInvariant();
    options.ArcMode = key == "B" ? "Radius" : key == "K" ? "Skip" : "Chord";
   }

   var sideOptions = new PromptKeywordOptions(
    "\nPhía đặt dim [T]rái/[P]hải/[C]họn điểm <" + sideDefault + ">: ") {
    AllowNone = true
   };
   sideOptions.Keywords.Add("T");
   sideOptions.Keywords.Add("P");
   sideOptions.Keywords.Add("C");
   sideOptions.Keywords.Default = sideDefault;
   PromptResult side = ed.GetKeywords(sideOptions);
   if (side.Status == PromptStatus.Cancel) { ed.WriteMessage("\nTDL: Đã huỷ."); return; }
   string sideKey = side.Status == PromptStatus.OK ? side.StringResult.ToUpperInvariant() : "T";
   options.Side = sideKey == "P" ? "Right" : sideKey == "C" ? "Pick" : "Left";

   int sideSign = options.Side == "Right" ? -1 : 1;
   if (options.Side == "Pick") {
    var pointOptions = new PromptPointOptions("\nChọn một điểm về phía muốn đặt dim: ");
    PromptPointResult point = ed.GetPoint(pointOptions);
    if (point.Status != PromptStatus.Cancel && point.Status == PromptStatus.OK) {
     foreach (Piece piece in pieces) {
      foreach (RouteSegment segment in piece.Segments) {
       sideSign = DimRouteService.SideSign(segment, point.Value.X, point.Value.Y);
       break;
      }
      break;
     }
    }
   }

   int created = 0, skippedArcs = 0, removed = 0;
   double totalLength = 0;
   var newSettings = new DimRouteSettings { Offset = options.Offset, ArcMode = options.ArcMode, Side = options.Side };
   newSettings.Save();

   var sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach (Piece piece in pieces) sources.Add(piece.Source.Handle.ToString());

   using (doc.LockDocument())
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    try {
     ObjectId layerId = EnsureLayer(tr, doc.Database);
     ObjectId styleId = doc.Database.Dimstyle;
     EnsureRegApp(tr, doc.Database);
     var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForWrite);

     removed = ErasePrevious(tr, space, sources);

     foreach (Piece piece in pieces) {
      string source = piece.Source.Handle.ToString();
      for (int i = 0; i < piece.Segments.Count; i++) {
       RouteSegment segment = piece.Segments[i];
       totalLength += segment.Length;
       if (segment.IsArc && options.ArcMode == "Skip") { skippedArcs++; continue; }
       Dimension dimension = options.ArcMode == "Radius" && segment.IsArc
        ? BuildRadius(segment, piece.Z, options.Offset, sideSign, styleId)
        : BuildAligned(segment, piece.Z, options.Offset, sideSign, styleId);
       if (dimension == null) continue;
       dimension.LayerId = layerId;
       dimension.XData = new ResultBuffer(
        new TypedValue((int)DxfCode.ExtendedDataRegAppName, AppName),
        new TypedValue((int)DxfCode.ExtendedDataAsciiString, source),
        new TypedValue((int)DxfCode.ExtendedDataInteger32, i));
       space.AppendEntity(dimension);
       tr.AddNewlyCreatedDBObject(dimension, true);
       created++;
      }
     }
     tr.Commit();
    } catch (System.Exception ex) {
     tr.Abort();
     ed.WriteMessage("\nTDL: Lỗi khi tạo dim - " + ex.Message);
     return;
    }
   }

   ed.WriteMessage(string.Format(CultureInfo.InvariantCulture,
    "\nTDL: Đã đặt {0} dim cho tuyến (tổng chiều dài {1}){2}{3}.",
    created, DimRouteService.Length(totalLength),
    skippedArcs > 0 ? ", bỏ qua " + skippedArcs + " cung" : "",
    removed > 0 ? ", xoá " + removed + " dim cũ" : ""));
  }

  /// <summary>Xoa dim cu do TDL tao cho dung cac tuyen dang chon (theo XData TGIRR_DIM).</summary>
  static int ErasePrevious(Transaction tr, BlockTableRecord space, HashSet<string> sources) {
   int removed = 0;
   var stale = new List<Entity>();
   foreach (ObjectId id in space) {
    var dimension = tr.GetObject(id, OpenMode.ForRead, false) as Dimension;
    if (dimension == null) continue;
    string source = XDataSource(dimension);
    if (source == null || !sources.Contains(source)) continue;
    stale.Add(dimension);
   }
   foreach (Entity dimension in stale) {
    dimension.UpgradeOpen();
    dimension.Erase();
    removed++;
   }
   return removed;
  }

  /// <summary>Handle cua tuyen nguon ghi trong XData TGIRR_DIM (null neu khong phai dim cua tool).</summary>
  static string XDataSource(Entity entity) {
   ResultBuffer data = null;
   try { data = entity.GetXDataForApplication(AppName); } catch { }
   if (data == null) return null;
   foreach (TypedValue value in data) {
    if (value.TypeCode == (int)DxfCode.ExtendedDataRegAppName) continue;
    if (value.TypeCode == (int)DxfCode.ExtendedDataAsciiString) return value.Value as string;
   }
   return null;
  }

  static Dimension BuildAligned(RouteSegment segment, double z, double distance, int side, ObjectId styleId) {
   double x, y;
   DimRouteService.DimPoint(segment, distance, side, out x, out y);
   var dimension = new AlignedDimension(
    new Point3d(segment.X1, segment.Y1, z),
    new Point3d(segment.X2, segment.Y2, z),
    new Point3d(x, y, z),
    "",
    styleId);
   dimension.UsingDefaultTextPosition = true;
   return dimension;
  }

  static Dimension BuildRadius(RouteSegment segment, double z, double distance, int side, ObjectId styleId) {
   double x, y;
   DimRouteService.ArcLeaderPoint(segment, distance, side, out x, out y);
   var center = new Point3d(segment.CenterX, segment.CenterY, z);
   var chord = new Point3d(segment.ArcMidX, segment.ArcMidY, z);
   double leader = new Point3d(x, y, z).DistanceTo(chord);
   if (leader < 1e-6) leader = distance;
   return new RadialDimension(center, chord, leader, "", styleId);
  }

  /// <summary>Doc tuyen tu cac doi tuong da chon thanh cac doan (Line/Arc/LWPOLYLINE/POLYLINE).</summary>
  static List<Piece> ReadPieces(Document doc, ObjectId[] ids) {
   var pieces = new List<Piece>();
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    foreach (ObjectId id in ids) {
     var entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
     if (entity == null) continue;
     var piece = new Piece { Source = id, Z = 0.0 };
     if (entity is Line) {
      var line = (Line)entity;
      piece.Z = line.StartPoint.Z;
      piece.Segments.Add(DimRouteService.Single(line.StartPoint.X, line.StartPoint.Y, line.EndPoint.X, line.EndPoint.Y, 0.0));
     } else if (entity is Arc) {
      var arc = (Arc)entity;
      piece.Z = arc.Center.Z;
      piece.Segments.Add(DimRouteService.Single(arc.StartPoint.X, arc.StartPoint.Y, arc.EndPoint.X, arc.EndPoint.Y,
       Math.Tan((arc.EndAngle - arc.StartAngle) / 4.0)));
     } else if (entity is Polyline) {
      var poly = (Polyline)entity;
      piece.Z = poly.Elevation;
      var points = new List<PolyVertex>();
      var bulges = new List<double>();
      for (int i = 0; i < poly.NumberOfVertices; i++) {
       Point2d vertex = poly.GetPoint2dAt(i);
       points.Add(new PolyVertex(vertex.X, vertex.Y));
       bulges.Add(poly.GetBulgeAt(i));
      }
      if (bulges.Count > 0) bulges.RemoveAt(bulges.Count - 1);
      piece.Segments.AddRange(DimRouteService.Segments(points, bulges, poly.Closed));
     } else {
      continue;
     }
     if (piece.Segments.Count > 0) pieces.Add(piece);
    }
    tr.Commit();
   }
   return pieces;
  }

  /// <summary>Noi cac tuyen roi thanh mot tuyen lien tuc theo diem dau/cuoi gan nhau.</summary>
  static void Order(List<Piece> pieces) {
   if (pieces.Count < 2) return;
   var remaining = new List<Piece>(pieces);
   var ordered = new List<Piece> { remaining[0] };
   remaining.RemoveAt(0);
   bool progress = true;
   while (remaining.Count > 0 && progress) {
    progress = false;
    Piece last = ordered[ordered.Count - 1];
    RouteSegment tail = last.Segments[last.Segments.Count - 1];
    for (int i = 0; i < remaining.Count; i++) {
     Piece candidate = remaining[i];
     RouteSegment head = candidate.Segments[0];
     RouteSegment foot = candidate.Segments[candidate.Segments.Count - 1];
     if (Near(tail.X2, tail.Y2, head.X1, head.Y1)) {
      ordered.Add(candidate); remaining.RemoveAt(i); progress = true; break;
     }
     if (Near(tail.X2, tail.Y2, foot.X2, foot.Y2)) {
      Reverse(candidate); ordered.Add(candidate); remaining.RemoveAt(i); progress = true; break;
     }
    }
   }
   foreach (Piece rest in remaining) ordered.Add(rest);
   pieces.Clear();
   pieces.AddRange(ordered);
  }

  static bool Near(double x1, double y1, double x2, double y2) {
   return Math.Abs(x1 - x2) <= JoinTolerance && Math.Abs(y1 - y2) <= JoinTolerance;
  }

  static void Reverse(Piece piece) {
   piece.Segments.Reverse();
   for (int i = 0; i < piece.Segments.Count; i++) {
    RouteSegment s = piece.Segments[i];
    piece.Segments[i] = new RouteSegment { X1 = s.X2, Y1 = s.Y2, X2 = s.X1, Y2 = s.Y1, Bulge = -s.Bulge };
   }
  }

  static ObjectId EnsureLayer(Transaction tr, Database db) {
   var table = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
   if (table.Has(LayerName)) return table[LayerName];
   table.UpgradeOpen();
   var record = new LayerTableRecord {
    Name = LayerName,
    Color = Color.FromColorIndex(ColorMethod.ByAci, 3)
   };
   table.Add(record);
   tr.AddNewlyCreatedDBObject(record, true);
   return record.ObjectId;
  }

  static void EnsureRegApp(Transaction tr, Database db) {
   var table = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
   if (table.Has(AppName)) return;
   table.UpgradeOpen();
   var record = new RegAppTableRecord { Name = AppName };
   table.Add(record);
   tr.AddNewlyCreatedDBObject(record, true);
  }
 }
}
