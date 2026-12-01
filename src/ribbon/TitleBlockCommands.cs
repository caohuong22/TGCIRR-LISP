using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
 /// TENBV: hop thoai nhap thong tin du an/ban ve roi dien vao khung ten (MText + XData theo
 /// vi tri da hieu chinh). TENBVCAL: chon khung ten, khoanh VUNG khung ten roi click vi tri tung o
 /// mot lan — luu vao title-map.txt theo (Layout, Block) + anchor vung khung ten.
 /// Ho so luu o %APPDATA%\TGIRR\title-block.txt (+ projects\&lt;ten-du-an&gt;.txt).
 /// </summary>
 public sealed class TitleBlockCommands {
  const string AppName = "TGIRR_TB";
  const string LayerName = "TG-KHUNG";
  const string StyleName = "TG-TITLE";

  [CommandMethod("TGIRRTB")]
  public void Edit() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   try {
    if (!RequireLayout(doc, "TENBV")) return;
    TitleBlockProfile profile = TitleBlockStore.LoadCurrent();
    string hint = LayoutHint(doc);
    var window = new TitleBlockWindow(profile, hint);
    if (CadApp.ShowModalWindow(window) != true) return;
    profile = window.Profile;
    bool calibrate = window.Calibrate;
    TitleBlockStore.SaveCurrent(profile);
    doc.Editor.WriteMessage("\n[TGIRR] Đã lưu hồ sơ: " + TitleBlockStore.CurrentFile);
    if (calibrate && !Calibrate(doc)) return;
    Fill(doc, profile);
   } catch (System.Exception ex) {
    doc.Editor.WriteMessage("\nTGIRR TB: " + ex.Message);
   }
  }

  [CommandMethod("TGIRRTBCAL")]
  public void CalibrateCommand() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   try {
    if (!RequireLayout(doc, "TENBVCAL")) return;
    if (!Calibrate(doc)) return;
    Fill(doc, TitleBlockStore.LoadCurrent());
   } catch (System.Exception ex) { doc.Editor.WriteMessage("\nTGIRR TB: " + ex.Message); }
  }

  /// <summary>
  /// Hieu chinh vi tri o chu cho layout hien hanh:
  /// (a) chon khung ten trong layout; (b) chon 2 goc doi dien cua VUNG khung ten (khong phai ca to giay);
  /// (c) click vi tri tung o roi click canh phai cua o (Enter/Esc = khong gioi han be rong), Enter bo qua, Esc thoi.
  /// Chi ghi entry cua layout hien hanh.
  /// Tra ve true khi da ghi ban do.
  /// </summary>
  static bool Calibrate(Document doc) {
   Editor ed = doc.Editor;
   using (var tr = doc.TransactionManager.StartTransaction()) {
    string layoutName;
    if (!TryCurrentLayout(tr, doc, out layoutName)) {
     ed.WriteMessage("\n[TGIRR] Không đọc được layout hiện hành.");
     return false;
    }
    List<FrameCandidate> frames = FindFrames(tr, doc.Database);
    if (frames.Count == 0) {
     ed.WriteMessage("\n[TGIRR] Chưa có khung tên trong layout này — gõ KHO để chèn khung trước.");
     return false;
    }
    FrameCandidate frame;
    if (!PickFrame(ed, frames, layoutName, out frame)) return false;

    Point3d corner1, corner2;
    if (!PickRegionCorners(ed, frame, layoutName, out corner1, out corner2)) return false;
    TitleBlockRegion region = LocalRegion(frame, corner1, corner2);
    if (!region.IsValid) {
     ed.WriteMessage("\n[TGIRR] Vùng khung tên quá nhỏ — thôi hiệu chỉnh.");
     return false;
    }

    double scale = BlockScale(frame.Block);
    double unitHeight = 1.0 / scale;
    var map = TitleBlockMap.Load(TitleBlockStore.MapFile);
    // Hieu chinh lai tu dau cho (layout, block) nay: bo vi tri cu cua chinh entry do.
    TitleBlockEntry entry = map.Replace(layoutName, frame.BlockName, region, scale, unitHeight);
    int saved = 0, skipped = 0;
    bool cancelled = false;
    using (doc.LockDocument()) {
     foreach (TitleBlockField field in TitleBlockFields.All) {
      if (field.IsPaperSize) continue;
      var options = new PromptPointOptions("\nClick vị trí đặt chữ [" + field.Label + "] <Enter bỏ qua, Esc thôi>: ");
      PromptPointResult result = ed.GetPoint(options);
      if (result.Status == PromptStatus.Cancel) { cancelled = true; break; }
      if (result.Status != PromptStatus.OK) { skipped++; continue; }
      double u, v;
      region.ToUnit(LocalX(frame, result.Value.X), LocalY(frame, result.Value.Y), out u, out v);
      double heightMm = field.Height * scale;
      double cellWidth = 0.0;
      var widthOptions = new PromptPointOptions("\nCạnh PHẢI của ô [" + field.Label + "] <Enter = không giới hạn>: ");
      widthOptions.AllowNone = true;
      widthOptions.BasePoint = result.Value;
      widthOptions.UseBasePoint = true;
      PromptPointResult edge = ed.GetPoint(widthOptions);
      // Escape o prompt be rong = khong gioi han o (giong Enter), khong huy ca ban hieu chinh.
      if (edge.Status == PromptStatus.OK) {
       // Be rong o luu theo don vi GIAY luc hieu chinh (hieu X world tho = local * s_cal), cung he voi heightMm
       // = field.Height * scale o tren — de luc dien MText.Width = CellWidth * UnitHeightFor(s_fill) dung ti le.
       cellWidth = Math.Abs(edge.Value.X - result.Value.X);
       if (cellWidth <= 1e-6) cellWidth = 0.0;
      }
      entry.Set(field.Key, u, v, heightMm, cellWidth);
      saved++;
     }
     if (saved > 0) map.Save(TitleBlockStore.MapFile);
    }
    if (saved > 0) {
     ed.WriteMessage("\n[TGIRR] Đã lưu " + saved + " vị trí ô chữ cho layout \"" + layoutName + "\" / khung \""
      + frame.BlockName + "\" (Esc = giữ " + saved + " ô). File: " + TitleBlockStore.MapFile);
     ed.WriteMessage("\n[TGIRR] Các layout khác giữ nguyên bản đồ của chúng.");
    } else {
     ed.WriteMessage("\n[TGIRR] Không có ô nào được click — bản đồ không thay đổi.");
    }
    if (skipped > 0) ed.WriteMessage(" Bỏ qua " + skipped + " ô (sẽ dùng vị trí dự phòng khi điền).");
    if (cancelled && saved > 0) ed.WriteMessage("\n[TGIRR] Đã dừng sớm theo Esc.");
    return saved > 0;
   }
  }

  /// <summary>Xoa chu cu (co XData TGIRR_TB) va ghi lai cac truong dang co gia tri vao khung ten cua layout hien hanh.</summary>
  static void Fill(Document doc, TitleBlockProfile profile) {
   Editor ed = doc.Editor;
   using (var tr = doc.TransactionManager.StartTransaction()) {
    string layoutName;
    if (!TryCurrentLayout(tr, doc, out layoutName)) {
     ed.WriteMessage("\n[TGIRR] Không đọc được layout hiện hành.");
     return;
    }
    List<FrameCandidate> frames = FindFrames(tr, doc.Database);
    if (frames.Count == 0) {
     ed.WriteMessage("\n[TGIRR] Chưa có khung tên trong layout này — gõ KHO để chèn khung trước.");
     return;
    }
    var map = TitleBlockMap.Load(TitleBlockStore.MapFile);
    FrameCandidate frame = null;
    foreach (var candidate in frames) {
     if (map.Find(layoutName, candidate.BlockName) == null) continue;
     frame = candidate;
     break;
    }
    if (frame == null) frame = frames[0];
    // Khong tinh duoc toa do khi khung ten bi xoay -> bao huong dan thay vi ghi lech o.
    if (HasRotation(frame.Block)) {
     ed.WriteMessage("\n[TGIRR] Khung tên \"" + frame.BlockName + "\" đang bị xoay (góc "
      + (frame.Block.Rotation * 180.0 / Math.PI).ToString("0.##", CultureInfo.InvariantCulture)
      + "°). Hãy xoay lại về 0° (hoặc chạy TENBVCAL sau khi đã đưa về 0°) rồi điền lại.");
     return;
    }
    ObjectId spaceId = frame.SpaceId;
    double scaleFactor = BlockScale(frame.Block);
    TitleBlockEntry entry = map.Find(layoutName, frame.BlockName);

    using (doc.LockDocument()) {
     EnsureLayer(tr, doc.Database);
     ObjectId styleId = EnsureStyle(tr, doc.Database);
     EnsureRegApp(tr, doc.Database);

     // Xoa chu TGIRR_TB cu: chi trong layout nay (va neu entry thuoc khung khac thi ca space cua khung do),
     // khong dung model space.
     var spaces = new List<ObjectId>();
     spaces.Add(spaceId);
     if (!frame.SpaceId.IsNull && !spaces.Contains(frame.SpaceId)) spaces.Add(frame.SpaceId);
     EraseOldTexts(tr, spaces);

     var space = (BlockTableRecord)tr.GetObject(spaceId, OpenMode.ForWrite);
     Point3d origin = frame.Block.Position;
     Scale3d blockScale = frame.Block.ScaleFactors;
     double sx = Math.Abs(blockScale.X) > 1e-9 ? Math.Abs(blockScale.X) : 1.0;
     double sy = Math.Abs(blockScale.Y) > 1e-9 ? Math.Abs(blockScale.Y) : 1.0;
     TitleBlockRegion region = entry != null && entry.Region.IsValid ? entry.Region : TitleBlockMap.Default().Entries[0].Region;
     // Chieu cao kieu chu (don vi ve) tren 1 mm chu: Unknown scale (du lieu v1) -> Height la don vi ve san.
     double unitHeight = entry != null ? entry.UnitHeightFor(scaleFactor) : 1.0;

     int written = 0, missing = 0;
     var sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
     // Vung text vua ghi: dung de dat nen che phia SAU chu (xem EnsureOpaqueBackground).
     var writtenTexts = new List<Entity>();
     foreach (TitleBlockField field in TitleBlockFields.All) {
      if (field.IsPaperSize) continue;
      string value = profile.Get(field.Key).Trim();
      if (value.Length == 0) continue;
      string source = "";
      TitleBlockPlacement place = entry != null ? entry.Get(field.Key) : null;
      if (place != null) source = entry.IsGlobal ? (entry.IsLegacy ? "v1" : "seed") : "layout";
      else place = map.Get(field.Key, layoutName, frame.BlockName, out source);
      if (place == null) { missing++; continue; }
      sources.Add(source);
      // Toa do: vung khung ten trong he local cua block -> world = Position + local * ScaleFactors.
      double x = origin.X + region.LocalX(place.U) * sx;
      double y = origin.Y + region.LocalY(place.V) * sy;
      var text = new MText {
       Location = new Point3d(x, y, 0.0),
       TextHeight = Math.Max(1e-6, place.TextHeight * unitHeight),
       Contents = Escape(value),
       Layer = LayerName,
       TextStyleId = styleId
      };
      // O co be rong (da hieu chinh): gioi han be rong MText theo don vi ve de chu tu xuong dong, khong tran o.
      if (place.CellWidth > 1e-6) text.Width = Math.Max(1e-6, place.CellWidth * unitHeight);
      text.XData = new ResultBuffer(
       new TypedValue((int)DxfCode.ExtendedDataRegAppName, AppName),
       new TypedValue((int)DxfCode.ExtendedDataAsciiString, field.Key));
      space.AppendEntity(text);
      tr.AddNewlyCreatedDBObject(text, true);
      writtenTexts.Add(text);
      written++;
     }
     // Nen che phia sau chu (trieu chung "chu bi chim trong nen"): nen tao O DANG SAU
     // nhung hien thi TRUOC moi doi tuong khac trong layout — xem EnsureOpaqueBackground.
     EnsureOpaqueBackground(tr, space, frame, writtenTexts);
     tr.Commit();
     string sourceNote = "";
     if (sources.Contains("block") || sources.Contains("v1") || sources.Contains("default") || sources.Contains("seed")) {
      sourceNote = " (một số ô dùng vị trí dự phòng — gõ TENBVCAL trên layout \"" + layoutName + "\" để chuẩn từng ô).";
     }
     ed.WriteMessage("\n[TGIRR] Đã điền " + written + " ô thông tin vào khung tên \"" + frame.BlockName + "\""
      + (missing > 0 ? " (còn " + missing + " trường chưa hiệu chỉnh vị trí)." : ".")
      + sourceNote);
    }
   }
  }

  /// <summary>MText / MTEXT cua khung ten do TGIRR ghi (co XData TGIRR_TB) trong cac space cho truoc.</summary>
  static void EraseOldTexts(Transaction tr, List<ObjectId> spaces) {
   foreach (ObjectId spaceId in spaces) {
    if (spaceId.IsNull) continue;
    var space = tr.GetObject(spaceId, OpenMode.ForRead, false) as BlockTableRecord;
    if (space == null) continue;
    var victims = new List<ObjectId>();
    foreach (ObjectId id in space) {
     var entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
     if (entity == null) continue;
     ResultBuffer data = null;
     try { data = entity.GetXDataForApplication(AppName); } catch { }
     if (data == null) continue;
     victims.Add(id);
    }
    foreach (ObjectId id in victims) {
     var entity = tr.GetObject(id, OpenMode.ForWrite, false) as Entity;
     if (entity != null) entity.Erase();
    }
   }
  }

  /// <summary>
  /// Dat mot nen dac phia SAU chu khung ten (chua trieu chung "chu bi chim trong nen").
  ///
  /// Vi sao can: TENBV chi tao MText, KHO chi chen block khung; khong cho nao dat draw order
  /// (truoc ban sua nay khong co DrawOrderTable o ca src), nen bat ky doi tuong co nen dac nao
  /// nam sau no (hatch/solid/wipeout do file mau hoac lenh khac tao ra) deu co the ve TRUOC khung
  /// va chu, che mat chu khi in.
  ///
  /// Cach lam: Wipeout la doi tuong CHE — no an moi thu NAM SAU no. Ta chen wipeout vao LUC SAU
  /// (cuoi danh sach) roi chuyen xuong CUOI draw order, nen moi doi tuong co san nam TRUOC nen
  /// (bi che, ke ca vat the nen), sau do dua cac MText vua ghi len TREN nen.
  /// Dung Wipeout thay vi MText.BackgroundFill: BackgroundFill la thuoc tinh cua rieng AutoCAD,
  /// con Wipeout co tren ca 3 host va khong phu thuoc cau hinh "Display/Plot background" cua chu.
  /// Body = 2x2 (CAL = 0..1); SetFrom(lopPolyline, ...) de clone hinh dang cua polyline vua dung.
  /// Toa do wipeout nam trong khong gian chua entity (paper space).
  /// Toan bo goi trong try/catch: host nao tu choi thi bo qua, khong lam hong page setup/chu.
  /// </summary>
  static void EnsureOpaqueBackground(Transaction tr, BlockTableRecord space, FrameCandidate frame,
   List<Entity> texts) {
   if (texts == null || texts.Count == 0) return;
   if (space == null || !space.IsWriteEnabled) return;
   try {
    // 1) Vung nen = khung ten + vat the text. GeometricExtents cua MText/BlockReference tra ve
    // toa do WORLD, con wipeout duoc ve trong he toa do cua space — voi layout thuong (block khong
    // xoay) hai he trung nhau; khung da bi xoay thi TENBV dung lai tu truoc (xem HasRotation).
    double minX = double.MaxValue, minY = double.MaxValue;
    double maxX = -double.MaxValue, maxY = -double.MaxValue;
    Extents3d blockExtents;
    try { blockExtents = frame.Block.GeometricExtents; } catch { return; }
    minX = Math.Min(minX, blockExtents.MinPoint.X); maxX = Math.Max(maxX, blockExtents.MaxPoint.X);
    minY = Math.Min(minY, blockExtents.MinPoint.Y); maxY = Math.Max(maxY, blockExtents.MaxPoint.Y);
    foreach (Entity text in texts) {
     Extents3d ext;
     try { ext = text.GeometricExtents; } catch { continue; }
     minX = Math.Min(minX, ext.MinPoint.X); maxX = Math.Max(maxX, ext.MaxPoint.X);
     minY = Math.Min(minY, ext.MinPoint.Y); maxY = Math.Max(maxY, ext.MaxPoint.Y);
    }
    if (maxX <= minX || maxY <= minY) return;
    // Le 1% chieu cao khung ten: vat the text co the nho hon da tinh (font/giac).
    double pad = Math.Max(0.5, (maxY - minY) * 0.01);
    minX -= pad; minY -= pad; maxX += pad; maxY += pad;

    var order = (DrawOrderTable)tr.GetObject(space.DrawOrderTableId, OpenMode.ForWrite);
    // 2) Nen cu cua TGIRR (neu co): xoa han de khong chong nhieu nen len nhau.
    var stale = new List<ObjectId>();
    foreach (ObjectId id in space) {
     Wipeout old;
     try { old = tr.GetObject(id, OpenMode.ForRead, false) as Wipeout; } catch { continue; }
     if (old == null) continue;
     ResultBuffer tag = null;
     try { tag = old.GetXDataForApplication(AppName); } catch { }
     if (tag == null) continue;
     stale.Add(id);
    }
    foreach (ObjectId id in stale) {
     try {
      var old = (Wipeout)tr.GetObject(id, OpenMode.ForWrite, false);
      if (old != null) old.Erase();
     } catch { }
    }
    // Da Erase thi khong con trong loi lap; ban AutoCAD khong co DrawOrderTable.Remove
    // o bat ky phien ban nao, nen khong goi Remove o day (xem DrawOrderCompat.cs).

    // 3) Tao wipeout: 4 dinh khung chu -> Point2dCollection -> SetFrom(points, normal).
    //    Autodesk khong co overload SetFrom(polyline, normal, dir) tren ca 3 ban API.
    var wipeout = new Wipeout();
    bool shaped = false;
    try {
     wipeout.SetDatabaseDefaults();
     wipeout.Color = Color.FromColorIndex(ColorMethod.ByAci, 7);
     wipeout.Layer = LayerName;
     wipeout.SetFrom(DrawOrderCompat.ToPointCollection(minX, minY, maxX, maxY), new Vector3d(0.0, 0.0, 1.0));
     shaped = true;
    } catch {
     shaped = false;
    }
    if (!shaped) {
     wipeout.Dispose();
     return;
    }
    // Danh dau de lan chay TENBV sau go lai thay va thay the (SetFrom khong sao chep XData).
    wipeout.XData = new ResultBuffer(new TypedValue((int)DxfCode.ExtendedDataRegAppName, AppName));
    space.AppendEntity(wipeout);
    tr.AddNewlyCreatedDBObject(wipeout, true);

    // 4) Wipeout xuong CUOI draw order (che moi thu ve truoc no), roi chu len TREN wipeout.
    try { DrawOrderCompat.MoveToBottom(order, new List<ObjectId> { wipeout.ObjectId }); } catch { }
    var textIds = new List<ObjectId>();
    foreach (Entity text in texts) {
     try { if (!text.IsErased) textIds.Add(text.ObjectId); } catch { }
    }
    if (textIds.Count > 0) {
     try { DrawOrderCompat.MoveToTop(order, textIds); } catch { }
    }
   } catch (System.Exception) {
    // Host tu choi wipeout/draw order: giu nguyen hanh vi cu, khong bao loi cho nguoi dung.
   }
  }

  /// <summary>Mot khung ten TGIRR_TB* tim thay trong layout.</summary>
  sealed class FrameCandidate {
   internal ObjectId Id;
   internal ObjectId SpaceId;
   internal string BlockName;
   internal BlockReference Block;
  }

  /// <summary>
  /// Liet ke khung ten TGIRR_TB* trong KHONG GIAN CUA LAYOUT (paper space), khong lay block dau tien
  /// bat ky. Nhan dien layout bang BlockTableRecord.LayoutId (co tren ca 3 host; khong dung IsModelSpace).
  /// </summary>
  static List<FrameCandidate> FindFrames(Transaction tr, Database db) {
   var result = new List<FrameCandidate>();
   var spaces = new List<ObjectId>();
   ObjectId currentId = db.CurrentSpaceId;
   if (currentId.IsNull) return result;
   // Du lieu hien hanh chi nam trong layout cua CurrentSpaceId (khong bao gio la model space khi co LayoutId).
   var current = tr.GetObject(currentId, OpenMode.ForRead, false) as BlockTableRecord;
   if (current != null && !current.LayoutId.IsNull && !current.IsAnonymous && !current.IsFromExternalReference) {
    spaces.Add(currentId);
   } else {
    var table = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    foreach (ObjectId btrId in table) {
     var btr = tr.GetObject(btrId, OpenMode.ForRead, false) as BlockTableRecord;
     if (btr == null || btr.LayoutId.IsNull || btr.IsAnonymous || btr.IsFromExternalReference) continue;
     spaces.Add(btrId);
    }
   }
   foreach (ObjectId spaceId in spaces) {
    var space = tr.GetObject(spaceId, OpenMode.ForRead, false) as BlockTableRecord;
    if (space == null) continue;
    foreach (ObjectId id in space) {
     var block = tr.GetObject(id, OpenMode.ForRead, false) as BlockReference;
     if (block == null) continue;
     string name = SafeName(block);
     if (!name.ToUpperInvariant().StartsWith("TGIRR_TB", StringComparison.Ordinal)) continue;
     var candidate = new FrameCandidate { Id = id, SpaceId = spaceId, BlockName = name, Block = block };
     result.Add(candidate);
    }
   }
   return result;
  }

  static string SafeName(BlockReference block) {
   try { return block.Name ?? ""; } catch { return ""; }
  }

  /// <summary>Chon khung ten: tu chon khi chi co 1, hoi khi co nhieu.</summary>
  static bool PickFrame(Editor ed, List<FrameCandidate> frames, string layoutName, out FrameCandidate frame) {
   frame = frames[0];
   if (frames.Count <= 1) return true;
   ed.WriteMessage("\n[TGIRR] Layout \"" + layoutName + "\" có " + frames.Count + " khung tên:");
   for (int i = 0; i < frames.Count; i++) {
    Point3d p = frames[i].Block.Position;
    ed.WriteMessage("\n  [" + (i + 1) + "] " + frames[i].BlockName + " @ "
     + p.X.ToString("0.###", CultureInfo.InvariantCulture) + ", " + p.Y.ToString("0.###", CultureInfo.InvariantCulture));
   }
   var options = new PromptIntegerOptions("\nChọn khung tên để hiệu chỉnh <1>: ");
   options.DefaultValue = 1;
   options.LowerLimit = 1;
   options.UpperLimit = frames.Count;
   options.AllowNone = true;
   PromptIntegerResult result = ed.GetInteger(options);
   if (result.Status == PromptStatus.Cancel) return false;
   int index = (result.Status == PromptStatus.OK || result.Status == PromptStatus.None) ? result.Value : 1;
   if (index < 1 || index > frames.Count) index = 1;
   frame = frames[index - 1];
   return true;
  }

  /// <summary>Pick 2 goc doi dien cua vung khung ten (co hien thi khung chu nhat tam bang DrawVector).</summary>
  static bool PickRegionCorners(Editor ed, FrameCandidate frame, string layoutName, out Point3d corner1, out Point3d corner2) {
   corner1 = Point3d.Origin;
   corner2 = Point3d.Origin;

   var options = new PromptPointOptions("\nChọn góc thứ nhất của VÙNG KHUNG TÊN (góc khung tên, không phải cả tờ giấy): ");
   options.AllowNone = false;
   PromptPointResult first = ed.GetPoint(options);
   if (first.Status == PromptStatus.Cancel) return false;
   if (first.Status != PromptStatus.OK) {
    ed.WriteMessage("\n[TGIRR] Chưa chọn được góc — thôi hiệu chỉnh.");
    return false;
   }
   corner1 = first.Value;

   // Goc thu hai: kieu PromptPointOptions co UseBasePoint tren ca 3 host (PromptCornerOptions khac
   // ten property giua cac host nen khong dung). Muon rubber-band thi dung BasePoint cua PromptPointOptions.
   var second = new PromptPointOptions("\nChọn góc đối diện của VÙNG KHUNG TÊN: ");
   second.AllowNone = false;
   PromptPointResult result = ed.GetPoint(second);
   if (result.Status == PromptStatus.Cancel) return false;
   if (result.Status != PromptStatus.OK) {
    ed.WriteMessage("\n[TGIRR] Chưa chọn được góc đối diện — thôi hiệu chỉnh.");
    return false;
   }
   corner2 = result.Value;

   // Khung chu nhat tam de nguoi dung thay vung vua khoanh (DrawVector khong them entity vao ban ve).
   try {
    double minX = Math.Min(corner1.X, corner2.X), maxX = Math.Max(corner1.X, corner2.X);
    double minY = Math.Min(corner1.Y, corner2.Y), maxY = Math.Max(corner1.Y, corner2.Y);
    DrawPreview(ed, new Point3d(minX, minY, 0), new Point3d(maxX, minY, 0));
    DrawPreview(ed, new Point3d(maxX, minY, 0), new Point3d(maxX, maxY, 0));
    DrawPreview(ed, new Point3d(maxX, maxY, 0), new Point3d(minX, maxY, 0));
    DrawPreview(ed, new Point3d(minX, maxY, 0), new Point3d(minX, minY, 0));
    ed.UpdateScreen();
   } catch { }

   TitleBlockRegion check = LocalRegion(frame, corner1, corner2);
   if (!check.IsValid) {
    ed.WriteMessage("\n[TGIRR] Vùng khung tên quá nhỏ — thôi hiệu chỉnh.");
    return false;
   }
   double scale = BlockScale(frame.Block);
   ed.WriteMessage("\n[TGIRR] Vùng khung tên đã chọn: "
    + (check.Width * scale).ToString("0.##", CultureInfo.InvariantCulture) + " x "
    + (check.Height * scale).ToString("0.##", CultureInfo.InvariantCulture) + " (đơn vị layout), layout \""
    + layoutName + "\".");
   return true;
  }

  static void DrawPreview(Editor ed, Point3d a, Point3d b) {
   ed.DrawVector(a, b, 1, false);
  }

  /// <summary>Doi 2 diem world (nhap tu ed.GetPoint) ve vung trong he local cua block.</summary>
  static TitleBlockRegion LocalRegion(FrameCandidate frame, Point3d corner1, Point3d corner2) {
   return new TitleBlockRegion(
    LocalX(frame, corner1.X), LocalY(frame, corner1.Y),
    LocalX(frame, corner2.X), LocalY(frame, corner2.Y));
  }

  static double LocalX(FrameCandidate frame, double worldX) {
   double sx = Math.Abs(frame.Block.ScaleFactors.X) > 1e-9 ? frame.Block.ScaleFactors.X : 1.0;
   return (worldX - frame.Block.Position.X) / sx;
  }

  static double LocalY(FrameCandidate frame, double worldY) {
   double sy = Math.Abs(frame.Block.ScaleFactors.Y) > 1e-9 ? frame.Block.ScaleFactors.Y : 1.0;
   return (worldY - frame.Block.Position.Y) / sy;
  }

  /// <summary>
  /// He so scale cua block khung ten (dung ScaleFactors.X — anchor chi dung khi block chua xoay).
  /// </summary>
  static double BlockScale(BlockReference block) {
   Scale3d scale = block.ScaleFactors;
   return Math.Abs(scale.X) > 1e-9 ? Math.Abs(scale.X) : 1.0;
  }

  /// <summary>Block da xoay: khong ap duoc cong thuc anchor Position + local*Scale -> bao thay vi ghi lech o.</summary>
  static bool HasRotation(BlockReference block) {
   return Math.Abs(block.Rotation) > 1e-6;
  }

  /// <summary>
  /// Layout hien hanh (paper space) + ten. Tra ve false khi dang o model space.
  /// Model space khong co LayoutId -> cung la cach kiem tra model chuan xac cho ca 3 host.
  /// </summary>
  static bool TryCurrentLayout(Transaction tr, Document doc, out string layoutName) {
   layoutName = "";
   if (doc.Database.CurrentSpaceId.IsNull) return false;
   BlockTableRecord space = tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForRead, false) as BlockTableRecord;
   if (space == null) return false;
   if (space.LayoutId.IsNull) return false;
   var layout = tr.GetObject(space.LayoutId, OpenMode.ForRead, false) as Layout;
   if (layout == null) return false;
   try { layoutName = layout.LayoutName ?? ""; } catch { layoutName = ""; }
   return layoutName.Length > 0;
  }

  /// <summary>Chan model space (TILEMODE=1) giong KHO.lsp: khung ten chi nam trong Layout.</summary>
  static bool RequireLayout(Document doc, string command) {
   Editor ed = doc.Editor;
   string layoutName;
   bool inside = false;
   using (var tr = doc.TransactionManager.StartTransaction()) {
    inside = TryCurrentLayout(tr, doc, out layoutName);
    tr.Commit();
   }
   if (inside) return true;
   ed.WriteMessage("\n[TGIRR] " + command + ": khung tên phải nằm trong Layout (paper space)."
    + " Đang ở Model — chuyển sang tab Layout rồi chạy lại.");
   return false;
  }

  /// <summary>Dong thong tin dua vao hop thoai: layout hien hanh da hieu chinh hay chua.</summary>
  static string LayoutHint(Document doc) {
   try {
    using (var tr = doc.TransactionManager.StartTransaction()) {
     string layoutName;
     if (!TryCurrentLayout(tr, doc, out layoutName)) return "";
     var map = TitleBlockMap.Load(TitleBlockStore.MapFile);
     List<FrameCandidate> frames = FindFrames(tr, doc.Database);
     if (frames.Count == 0) return "Layout \"" + layoutName + "\": chưa có khung tên — gõ KHO để chèn.";
     foreach (var frame in frames) {
      TitleBlockEntry entry = map.Find(layoutName, frame.BlockName);
      if (entry != null && entry.Count > 0) {
       return "Layout \"" + layoutName + "\": đã hiệu chỉnh " + entry.Count + " ô cho khung \"" + frame.BlockName + "\".";
      }
     }
     return "Layout \"" + layoutName + "\": chưa hiệu chỉnh — bấm \"Hiệu chỉnh vị trí\" một lần cho layout này.";
    }
   } catch { return ""; }
  }

  static void EnsureLayer(Transaction tr, Database db) {
   var table = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
   if (table.Has(LayerName)) return;
   table.UpgradeOpen();
   var record = new LayerTableRecord {
    Name = LayerName,
    Color = Color.FromColorIndex(ColorMethod.ByAci, 7)
   };
   table.Add(record);
   tr.AddNewlyCreatedDBObject(record, true);
  }

  static ObjectId EnsureStyle(Transaction tr, Database db) {
   var table = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
   if (!table.Has(StyleName)) {
    table.UpgradeOpen();
    var record = new TextStyleTableRecord { Name = StyleName, FileName = "arial.ttf" };
    table.Add(record);
    tr.AddNewlyCreatedDBObject(record, true);
   }
   return table[StyleName];
  }

  static void EnsureRegApp(Transaction tr, Database db) {
   var table = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
   if (table.Has(AppName)) return;
   table.UpgradeOpen();
   var record = new RegAppTableRecord { Name = AppName };
   table.Add(record);
   tr.AddNewlyCreatedDBObject(record, true);
  }

  /// <summary>MText: escape ky tu dieu khien va xuong dong thanh \P.</summary>
  static string Escape(string value) {
   if (string.IsNullOrEmpty(value)) return "";
   var sb = new StringBuilder(value.Length + 8);
   foreach (char c in value.Replace("\r\n", "\n").Replace('\r', '\n')) {
    if (c == '\n') sb.Append("\\P");
    else if (c == '\\') sb.Append("\\\\");
    else if (c == '{') sb.Append("\\{");
    else if (c == '}') sb.Append("\\}");
    else sb.Append(c);
   }
   return sb.ToString();
  }
 }
}
