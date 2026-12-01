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
 /// DANHMUC: quet MOI layout cua ban ve, doc thong tin khung ten do TENBV ghi (MText + XData TGIRR_TB,
 /// TypedValue thu 2 = KEY truong) roi lap danh muc ban ve: chen bang AcDbTable vao layout nguoi dung
 /// chon va/hoac xuat file CSV (mo duoc bang Excel).
 ///
 /// Chi dung API co tren ca 3 host (da kiem tra metadata assembly AutoCAD 2023 / ZWCAD / GstarCAD):
 ///   Transaction, BlockTable, BlockTableRecord.LayoutId, MText, Table, Cell, CellRange,
 ///   DBText, Line, BlockReference, Editor.GetPoint.
 /// KHONG dung: LayoutManager.Current, Layout.ModelType, GeometricExtents, PromptCornerOptions,
 ///   CellRange.Parent (ZWCAD khac), ColumnWidth/RowHeight cua Table (khong co tren ca 3 host).
 /// </summary>
 public sealed class TitleBlockIndexCommands {
  /// <summary>Ten ung dung XData ma TENBV ghi kem KEY truong vao MText cua khung ten.</summary>
  const string AppName = "TGIRR_TB";
  /// <summary>Layer cua bang danh muc + tieu de (bang AcDbTable nam tren layer nay).</summary>
  const string LayerName = "TG-KHUNG";
  /// <summary>Kieu chu dung cho cac o cua bang danh muc.</summary>
  const string StyleName = "TG-TITLE";

  /// <summary>Ten Model space (bo qua khi liet ke: LayoutId = Null la model space, day la len bao hiem).</summary>
  const string ModelSpaceName = "*Model_Space";

  /// <summary>Chieu cao hang (mm giay) theo chieu cao chu: chu 2.5mm -> hang 6mm, co gian theo chu.</summary>
  const double RowHeightFactor = 2.6;
  /// <summary>Hang toi thieu (mm giay) — de chu Viet hoa (co dau) khong bi de len nhau.</summary>
  const double MinRowHeightMm = 4.0;
  /// <summary>Le trong cua o (mm giay).</summary>
  const double CellMarginMm = 0.8;
  /// <summary>Toi da so dong chen vao layout de bang khong vuot to giay (350mm A4 doc) — con lai chi o CSV.</summary>
  const int MaxInsertRows = 120;
  /// <summary>He so "mm giay -> don vi ve layout": phuong an 1 khi khong doc duoc khung ten.</summary>
  const double DefaultLayoutUnitMm = 1.0;
  /// <summary>Chieu cao chu chuan (mm) cua khung ten — dung doi chieu de suy ra scale layout.</summary>
  const double ReferenceTextHeightMm = 3.2;

  /// <summary>Thu tu tab layout theo Layout.TabOrder (co tren ca 3 host).</summary>
  static int? LayoutTabOrder(Transaction tr, ObjectId layoutId) {
   if (layoutId.IsNull) return null;
   try {
    var layout = tr.GetObject(layoutId, OpenMode.ForRead, false) as Layout;
    if (layout != null) return layout.TabOrder;
   } catch { }
   return null;
  }

  /// <summary>Mot layout cua ban ve: BlockTableRecord (paper space), ten hien thi, thu tu tab.</summary>
  sealed class LayoutEntry {
   internal ObjectId SpaceId;
   internal string Name;
   internal int? TabOrder;
  }

  [CommandMethod("TGIRRDANHMUC")]
  public void Run() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   Editor ed = doc.Editor;
   try {
    string dwgPath = "";
    string currentLayout = "";
    List<LayoutEntry> layouts;
    List<TitleBlockIndexRecord> records;
    // Transaction doc quet xong lai de hop thoai khong giu transaction (nguoi dung doi tab duoc).
    using (var tr = doc.TransactionManager.StartTransaction()) {
     try { dwgPath = doc.Name ?? ""; } catch { dwgPath = ""; }
     layouts = ListLayouts(tr, doc.Database);
     if (layouts.Count == 0) {
      ed.WriteMessage("\n[TGIRR] Bản vẽ chưa có Layout nào (paper space) — thêm Layout rồi chạy lại.");
      return;
     }
     currentLayout = Convert.ToString(Application.GetSystemVariable("CTAB"));
     if (FindLayout(layouts, currentLayout) == null) currentLayout = "";
     records = ScanLayouts(tr, layouts);
     tr.Commit();
    }

    var window = new TitleBlockIndexWindow(records, TitleBlockIndexSettings.LoadKeys(),
     LayoutNames(layouts), currentLayout, dwgPath);
    if (CadApp.ShowModalWindow(window) != true) return;
    if (window.SelectedKeys.Count > 0) TitleBlockIndexSettings.SaveKeys(window.SelectedKeys);

    if (window.ExportCsv) WriteCsv(ed, window.CsvPath, records, window.SelectedKeys);
    if (window.InsertTable) InsertTableCommand(doc, window, layouts, records);
   } catch (System.Exception ex) {
    ed.WriteMessage("\nTGIRR DANHMUC: " + ex.Message);
   }
  }

  /// <summary>Quet lai roi chen bang danh muc vao layout dich (doc du lieu tu khung ten, khong dua vao bo nho hop thoai).</summary>
  static void InsertTableCommand(Document doc, TitleBlockIndexWindow window, List<LayoutEntry> layouts,
   List<TitleBlockIndexRecord> records) {
   Editor ed = doc.Editor;
   LayoutEntry target = FindLayout(layouts, window.TargetLayout);
   if (target == null) {
    ed.WriteMessage("\n[TGIRR] Không tìm thấy layout \"" + window.TargetLayout
     + "\" — chọn lại trong danh sách (tên phải trùng cả chữ hoa/thường).");
    return;
   }
   // Diem dat bang: goc tren - trai (cac o nam ben phai vao duoi).
   if (!string.Equals(Convert.ToString(Application.GetSystemVariable("CTAB")), target.Name, StringComparison.OrdinalIgnoreCase))
    Application.SetSystemVariable("CTAB", target.Name);
   if (Convert.ToInt32(Application.GetSystemVariable("CVPORT")) > 1) ed.SwitchToPaperSpace();
   var pointOptions = new PromptPointOptions("\nChọn điểm đặt bảng danh mục (góc trên - trái) trong layout \""
    + target.Name + "\": ");
   PromptPointResult point = ed.GetPoint(pointOptions);
   if (point.Status != PromptStatus.OK) {
    ed.WriteMessage("\n[TGIRR] Không chọn điểm — thôi chèn bảng.");
    return;
   }
   double unitPerMm = 1.0;
   int written = 0;
   using (doc.LockDocument()) {
    using (var tr = doc.TransactionManager.StartTransaction()) {
     var db = doc.Database;
     EnsureLayer(tr, db);
     ObjectId styleId = EnsureStyle(tr, db);
     unitPerMm = LayoutUnitPerMm(tr, target.SpaceId);
     var space = (BlockTableRecord)tr.GetObject(target.SpaceId, OpenMode.ForWrite);
     var options = new TitleBlockIndexBuilder.Options { Keys = window.SelectedKeys.ToArray() };
     List<TitleBlockIndexRecord> sorted = TitleBlockIndexBuilder.Sort(records);
     written = InsertTable(tr, space, styleId, point.Value.TransformBy(ed.CurrentUserCoordinateSystem), sorted, options, window.TextHeightMm, unitPerMm);
     tr.Commit();
    }
   }
   if (written > 0) {
    ed.WriteMessage("\n[TGIRR] Đã chèn bảng danh mục (" + written + " dòng) vào layout \"" + target.Name
     + "\" tại gốc trên-trái. Bảng nằm trên layer " + LayerName + "; sửa nội dung bằng lệnh TABLE của CAD.");
    if (written < records.Count)
     ed.WriteMessage("\n[TGIRR] Bảng chỉ chứa " + written + "/" + records.Count + " layout. Xuất CSV để xem đầy đủ.");
   }
  }

  /// <summary>Raw input -> cac dong danh muc: moi layout mot dong, gop moi MText co XData TGIRR_TB cua layout.</summary>
  static List<TitleBlockIndexRecord> ScanLayouts(Transaction tr, List<LayoutEntry> layouts) {
   var records = new List<TitleBlockIndexRecord>();
   foreach (LayoutEntry entry in layouts) {
    var record = new TitleBlockIndexRecord(entry.Name) { TabOrder = entry.TabOrder };
    var space = tr.GetObject(entry.SpaceId, OpenMode.ForRead, false) as BlockTableRecord;
    if (space != null) {
     foreach (ObjectId id in space) {
      var entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
      if (entity == null) continue;
      ResultBuffer data;
      try { data = entity.GetXDataForApplication(AppName); } catch { continue; }
      if (data == null) continue;
      string key = ReadKey(data);
      if (key.Length == 0) continue;
      // Gia tri: chu cua MText (TENBV luon ghi MText), ho tro them DBText; MText.Contents da bi
      // Escape luc ghi nen phai giai ma lai truoc khi dua vao danh muc.
      string value = ReadValue(entity);
      record.Put(key, Unescape(value));
     }
    }
    records.Add(record);
   }
   return records;
  }

  /// <summary>MText la (TypedValue thu 2 sau ten RegApp) = KEY truong. Rong khi XData cu/khong hop le.</summary>
  static string ReadKey(ResultBuffer data) {
   int seenApp = 0;
   foreach (TypedValue value in data) {
    if (value.TypeCode == (int)DxfCode.ExtendedDataRegAppName) {
     seenApp++;
     if (seenApp >= 2) return "";
     continue;
    }
    if (seenApp == 1) return value.Value as string ?? "";
   }
   return "";
  }

  /// <summary>Chu cua doi tuong mang XData TGIRR_TB: MText.Contents (TENBV luon ghi MText), DBText.TextString.</summary>
  static string ReadValue(Entity entity) {
   var mtext = entity as MText;
   if (mtext != null) {
    try { return mtext.Contents ?? ""; } catch { return ""; }
   }
   var text = entity as DBText;
   if (text != null) {
    try { return text.TextString ?? ""; } catch { return ""; }
   }
   return "";
  }

  /// <summary>Dao nguoc Escape cua TENBV (MText: "\\P" = xuong dong, "\\\\" = "\", "\\{" = "{", "\\}" = "}").
  /// XData chi luu KEY nen gia tri phai doc tu Contents roi giai ma lai cho dung.
  /// </summary>
  static string Unescape(string contents) {
   if (string.IsNullOrEmpty(contents)) return "";
   var sb = new System.Text.StringBuilder(contents.Length);
   for (int i = 0; i < contents.Length; i++) {
    char c = contents[i];
    if (c != '\\' || i + 1 >= contents.Length) { sb.Append(c); continue; }
    char next = contents[++i];
    if (next == 'P') sb.Append('\n');
    else if (next == 'p') sb.Append('\n');
    else if (next == '~') sb.Append(' ');
    else if (next == '\\' || next == '{' || next == '}') sb.Append(next);
    else sb.Append('\\').Append(next);
   }
   return sb.ToString();
  }

  /// <summary>
  /// Chen bang AcDbTable tai goc tren-trai cho truoc. Tra ve so dong du lieu da ghi.
  /// Be rong cot: chia theo ti le be rong uoc luong bang Table.Width; chieu cao hang = chieu cao chu * he so.
  /// </summary>
  static int InsertTable(Transaction tr, BlockTableRecord space, ObjectId styleId, Point3d corner,
   List<TitleBlockIndexRecord> sorted, TitleBlockIndexBuilder.Options options, double textHeightMm,
   double unitPerMm) {
   // Gioi han so dong theo layout: bang lon hon to giay se tran (nguoi dung van co CSV day du).
   var data = new List<string[]>();
   data.Add(null); // cho header
   for (int i = 0; i < sorted.Count && i < MaxInsertRows; i++) {
    var cells = new List<string>();
    cells.Add((i + 1).ToString(CultureInfo.InvariantCulture));
    cells.Add(sorted[i].LayoutName ?? "");
    foreach (string key in options.Keys) cells.Add(sorted[i].Get(key));
    data.Add(cells.ToArray());
   }
   if (data.Count <= 1) return 0;

   double textHeight = Math.Max(0.5, textHeightMm) * unitPerMm;
   var table = new Table();
   table.SetDatabaseDefaults(space.Database);
   table.TableStyle = space.Database.Tablestyle;
   table.Layer = LayerName;
   table.Position = corner;
   // SetSize co tren ca 3 host (AutoCAD 2023 / ZWCAD / GstarCAD) va khong bi danh dau obsolete
   // nhu NumRows/NumColumns -> it lua chon API nhat.
   table.SetSize(data.Count, data[1].Length);
   table.SetRowHeight(Math.Max(MinRowHeightMm, Math.Max(0.5, textHeightMm) * RowHeightFactor) * unitPerMm);

   // Be rong cot: Header + gia tri (du lieu thuc, khong phai phu thuoc do dai).
   var widths = new double[data[1].Length];
   for (int c = 0; c < widths.Length; c++) {
    var values = new List<string>();
    string header = c == 0 ? TitleBlockIndexBuilder.IndexHeader
     : c == 1 ? TitleBlockIndexBuilder.LayoutHeader : TitleBlockIndexService.HeaderOf(options.Keys[c - 2]);
    for (int r = 1; r < data.Count; r++) values.Add(data[r][c]);
    widths[c] = TitleBlockIndexService.ColumnWidth(header, values, TitleBlockIndexBuilder.CharWidth * 1.6,
     CellMarginMm * 3.0, TitleBlockIndexBuilder.MinColumnWidth, TitleBlockIndexBuilder.MaxColumnWidth);
   }
   for (int c = 0; c < widths.Length; c++)
    table.Columns[c].Width = widths[c] * unitPerMm;
   if (table.Cells[0, 0].IsMerged.HasValue && table.Cells[0, 0].IsMerged.Value)
    table.UnmergeCells(CellRange.Create(table, 0, 0, 0, widths.Length - 1));

   int written = 0;
   for (int r = 0; r < data.Count; r++) {
    string[] row = r == 0 ? BuildHeaderCells(options) : data[r];
    for (int c = 0; c < widths.Length; c++) {
     Cell cell = table.Cells[r, c];
     cell.TextString = row[c] ?? "";
     CellRange range = CellRange.Create(table, r, c, r, c);
     // Host nao tu choi thuoc tinh o (khong co / khac kieu) thi van giu du lieu chu: chi bo qua thuoc tinh.
     try { range.TextStyleId = styleId; } catch { }
     try { range.TextHeight = textHeight; } catch { }
     try { range.Alignment = CellAlignment.MiddleLeft; } catch { }
    }
    written++;
   }
   table.GenerateLayout();
   space.AppendEntity(table);
   tr.AddNewlyCreatedDBObject(table, true);
   // Tra ve so dong du lieu (khong tinh dong tieu de).
   return written - 1;
  }

  /// <summary>Dong tieu de cua bang: STT, Layout, va tieu de tung cot truong khung ten.</summary>
  static string[] BuildHeaderCells(TitleBlockIndexBuilder.Options options) {
   var cells = new List<string>();
   cells.Add(TitleBlockIndexBuilder.IndexHeader);
   cells.Add(TitleBlockIndexBuilder.LayoutHeader);
   foreach (string key in options.Keys) cells.Add(TitleBlockIndexService.HeaderOf(key));
   return cells.ToArray();
  }

  /// <summary>Ghi file CSV tu cac dong danh muc (File ghi + thong bao ra dong lenh).</summary>
  static void WriteCsv(Editor ed, string path, List<TitleBlockIndexRecord> records, List<string> keys) {
   if (string.IsNullOrEmpty(path)) {
    ed.WriteMessage("\n[TGIRR] Chưa có đường dẫn CSV — bấm \"Xuất CSV\" sau khi chọn nơi lưu.");
    return;
   }
   var options = new TitleBlockIndexBuilder.Options { Keys = keys.ToArray() };
   TitleBlockIndexTable table = TitleBlockIndexBuilder.BuildTable(records, options);
   try {
    TitleBlockIndexBuilder.WriteCsv(path, table);
    ed.WriteMessage("\n[TGIRR] Đã xuất CSV: " + path + " (" + TitleBlockIndexService.Summary(table.RowCount, records.Count)
     + "). Mở bằng Excel; file UTF-8 có BOM nên tiếng Việt hiển thị đúng.");
   } catch (System.Exception ex) {
    ed.WriteMessage("\n[TGIRR] Không ghi được CSV (" + path + "): " + ex.Message
     + " — nếu file đang mở trong Excel, hãy đóng lại rồi thử lần nữa.");
   }
  }

  static List<string> LayoutNames(List<LayoutEntry> layouts) {
   var names = new List<string>();
   foreach (LayoutEntry entry in layouts) names.Add(entry.Name);
   return names;
  }

  /// <summary>
  /// Liet ke MOI layout (paper space) cua Database: duyet BlockTable, giu record co LayoutId != Null
  /// (dau hieu chac chan cua paper space tren ca 3 host; model space co LayoutId = Null).
  /// Ten layout lay tu Layout.LayoutName; TabOrder mo trong
  /// try/catch (host khong cho mo thi de null). Sap xep theo TabOrder, roi theo thu tu BlockTable
  /// (thu tu tao layout).
  /// </summary>
  static List<LayoutEntry> ListLayouts(Transaction tr, Database db) {
   var entries = new List<LayoutEntry>();
   var table = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
   foreach (ObjectId btrId in table) {
    var btr = tr.GetObject(btrId, OpenMode.ForRead, false) as BlockTableRecord;
    if (btr == null || btr.LayoutId.IsNull) continue;
    if (btr.IsAnonymous || btr.IsFromExternalReference) continue;
    if (string.Equals(btr.Name, ModelSpaceName, StringComparison.OrdinalIgnoreCase)) continue;
    var layout = (Layout)tr.GetObject(btr.LayoutId, OpenMode.ForRead);
    string name = layout.LayoutName;
    if (name.Length == 0 || string.Equals(name, ModelSpaceName, StringComparison.OrdinalIgnoreCase)) continue;
    entries.Add(new LayoutEntry {
     SpaceId = btrId,
     Name = name,
     TabOrder = LayoutTabOrder(tr, btr.LayoutId)
    });
   }
   // Sap xep: co TabOrder truoc (theo TabOrder), roi theo thu tu BlockTable (BlockTableRecord tao theo
   // thu tu tao layout nen thu tu duyet la thu tu dao tao), nho vay ket qua luon xac dinh.
   var indexed = new List<KeyValuePair<int, LayoutEntry>>();
   for (int i = 0; i < entries.Count; i++) indexed.Add(new KeyValuePair<int, LayoutEntry>(i, entries[i]));
   indexed.Sort((a, b) => {
    bool hasA = a.Value.TabOrder.HasValue, hasB = b.Value.TabOrder.HasValue;
    if (hasA && hasB) {
     int byTab = a.Value.TabOrder.Value.CompareTo(b.Value.TabOrder.Value);
     if (byTab != 0) return byTab;
    } else if (hasA != hasB) return hasA ? -1 : 1;
    return a.Key.CompareTo(b.Key);
   });
   var result = new List<LayoutEntry>();
   foreach (var pair in indexed) result.Add(pair.Value);
   return result;
  }

  static LayoutEntry FindLayout(List<LayoutEntry> layouts, string name) {
   if (string.IsNullOrEmpty(name)) return null;
   foreach (LayoutEntry entry in layouts) {
    if (string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)) return entry;
   }
   return null;
  }

  /// <summary>
  /// He so "mm giay -> don vi ve" cua layout: trung binh (chieu cao chu MText khung ten / 3.2mm).
  /// TENBV ghi chu moi truong voi chieu cao rieng (3.2 - 4.2mm) — lay trung binh de bang danh muc
  /// cung scale voi khung ten cua layout; layout chua co khung ten -> 1.0.
  /// </summary>
  static double LayoutUnitPerMm(Transaction tr, ObjectId spaceId) {
   try {
    var space = tr.GetObject(spaceId, OpenMode.ForRead, false) as BlockTableRecord;
    if (space == null) return DefaultLayoutUnitMm;
    int count = 0;
    double sumUnit = 0.0;
    foreach (ObjectId id in space) {
     var text = tr.GetObject(id, OpenMode.ForRead, false) as MText;
     if (text == null) continue;
     if (text.GetXDataForApplication(AppName) == null) continue;
     double height = text.TextHeight;
     if (height <= 1e-6) continue;
     double unit = height / ReferenceTextHeightMm;
     if (unit < 0.05) unit = 0.05;
     if (unit > 100.0) unit = 100.0;
     sumUnit += unit;
     count++;
    }
    if (count == 0) return DefaultLayoutUnitMm;
    return sumUnit / count;
   } catch { }
   return DefaultLayoutUnitMm;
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
 }
}
