using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tgirrr.CadLisp {
 /// <summary>Mot truong trong khung ten. IsPaperSize = truong dieu khien kho giay, khong dien vao o.</summary>
 internal sealed class TitleBlockField {
  internal readonly string Key, Label;
  internal readonly double Height;
  internal readonly bool IsPaperSize;
  internal TitleBlockField(string key, string label, double height, bool isPaperSize) {
   Key = key; Label = label; Height = height; IsPaperSize = isPaperSize;
  }
 }

 /// <summary>Danh sach truong cua khung ten (thu tu hien trong hop thoai).</summary>
 internal static class TitleBlockFields {
  internal static readonly TitleBlockField[] All = new[] {
   new TitleBlockField("DU_AN", "Dự án / Tên công trình", 4.2, false),
   new TitleBlockField("DIA_DIEM", "Địa điểm xây dựng", 3.2, false),
   new TitleBlockField("CHU_DAU_TU", "Chủ đầu tư", 3.2, false),
   new TitleBlockField("DON_VI_TK", "Đơn vị tư vấn thiết kế", 3.2, false),
   new TitleBlockField("TVGS", "Tư vấn giám sát (TVGS)", 3.2, false),
   new TitleBlockField("NHA_THAU", "Nhà thầu thi công", 3.2, false),
   new TitleBlockField("HANG_MUC", "Hạng mục", 3.4, false),
   new TitleBlockField("TEN_BV", "Tên bản vẽ", 3.6, false),
   new TitleBlockField("KY_HIEU", "Ký hiệu / số bản vẽ", 3.5, false),
   new TitleBlockField("LOAI_BV", "Loại bản vẽ (hoàn công/thiết kế)", 3.5, false),
   new TitleBlockField("KHO_GIAY", "Khổ giấy", 3.5, true),
   new TitleBlockField("TY_LE", "Tỷ lệ", 3.5, false),
   new TitleBlockField("NGAY", "Ngày tháng", 3.2, false),
   new TitleBlockField("NGUOI_VE", "Người vẽ", 3.2, false),
   new TitleBlockField("KIEM_TRA", "Kiểm tra", 3.2, false),
   new TitleBlockField("CHU_TRI", "Chủ trì / ký duyệt", 3.2, false),
   new TitleBlockField("PHIEN_BAN", "Phiên bản", 3.2, false),
   new TitleBlockField("SO_TO", "Số tờ", 3.2, false)
  };

  internal static readonly string[] Papers = new[] { "A4", "A3", "A2", "A1" };

  internal static TitleBlockField Find(string key) {
   foreach (var f in All) if (string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase)) return f;
   return null;
  }
 }

 /// <summary>Ho so thong tin du an/ban ve. Luu dang key=value (UTF-8), xuong dong ghi \n.</summary>
 internal sealed class TitleBlockProfile {
  internal string Paper = "A3";
  internal readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

  internal string Get(string key) {
   string value;
   return Values.TryGetValue(key, out value) && value != null ? value : "";
  }

  internal void Set(string key, string value) {
   if (key == null) return;
   Values[key] = value ?? "";
  }

  internal TitleBlockProfile Clone() {
   var copy = new TitleBlockProfile { Paper = Paper };
   foreach (var pair in Values) copy.Values[pair.Key] = pair.Value;
   return copy;
  }

  internal static TitleBlockProfile Load(string path) {
   var profile = new TitleBlockProfile();
   if (string.IsNullOrEmpty(path) || !File.Exists(path)) return profile;
   foreach (string raw in File.ReadAllLines(path, Encoding.UTF8)) {
    string line = raw;
    if (line == null) continue;
    if (line.StartsWith("v1")) continue;
    int eq = line.IndexOf('=');
    if (eq <= 0) continue;
    string key = line.Substring(0, eq).Trim();
    string value = Unescape(line.Substring(eq + 1));
    if (string.Equals(key, "paper", StringComparison.OrdinalIgnoreCase)) profile.Paper = string.IsNullOrEmpty(value) ? "A3" : value.ToUpperInvariant();
    else profile.Set(key, value);
   }
   return profile;
  }

  internal void Save(string path) {
   string dir = Path.GetDirectoryName(path);
   if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
   var lines = new List<string> { "v1", "paper=" + Paper };
   foreach (var f in TitleBlockFields.All) lines.Add(f.Key + "=" + Escape(Get(f.Key)));
   File.WriteAllLines(path, lines, new UTF8Encoding(false));
  }

  static string Escape(string value) {
   if (value == null) return "";
   return value.Replace("\\", "\\\\").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");
  }

  static string Unescape(string value) {
   if (value == null) return "";
   var sb = new StringBuilder(value.Length);
   for (int i = 0; i < value.Length; i++) {
    char c = value[i];
    if (c == '\\' && i + 1 < value.Length) {
     char next = value[++i];
     if (next == 'n') sb.Append('\n');
     else sb.Append(next);
    } else sb.Append(c);
   }
   return sb.ToString();
  }
 }

 /// <summary>
 /// Vung khung ten trong he toa do LOCAL cua block (toa do ve cua file mau, truoc khi INSERT scale).
 /// Moi o chu duoc chuan hoa theo vung nay chu khong theo ca to giay.
 /// </summary>
 internal sealed class TitleBlockRegion {
  internal double MinX, MinY, MaxX, MaxY;

  internal TitleBlockRegion() { }

  internal TitleBlockRegion(double minX, double minY, double maxX, double maxY) {
   MinX = Math.Min(minX, maxX); MaxX = Math.Max(minX, maxX);
   MinY = Math.Min(minY, maxY); MaxY = Math.Max(minY, maxY);
  }

  internal double Width { get { return MaxX - MinX; } }
  internal double Height { get { return MaxY - MinY; } }

  internal bool IsValid { get { return Width > 1e-6 && Height > 1e-6; } }

  internal TitleBlockRegion Clone() { return new TitleBlockRegion(MinX, MinY, MaxX, MaxY); }

  /// <summary>Chuan hoa mot diem trong vung (0..1 theo chieu rong / chieu cao).</summary>
  internal void ToUnit(double x, double y, out double u, out double v) {
   u = Width > 1e-9 ? (x - MinX) / Width : 0.0;
   v = Height > 1e-9 ? (y - MinY) / Height : 0.0;
  }

  /// <summary>Doi U,V (0..1 trong vung) thanh toa do local cua block.</summary>
  internal double LocalX(double u) { return MinX + u * Width; }
  internal double LocalY(double v) { return MinY + v * Height; }
 }

 /// <summary>
 /// Vi tri 1 o chu trong vung khung ten:
 ///   U,V   — toa do chuan hoa 0..1 theo vung khung ten;
 ///   TextHeight — chieu cao chu theo don vi giay (mm) sau khi nhan scale thuc cua block luc hieu chinh;
 ///   CellWidth — do rong o (mm, 0 = khong gioi han).
 /// </summary>
 internal sealed class TitleBlockPlacement {
  internal double U, V, TextHeight, CellWidth;
  internal TitleBlockPlacement(double u, double v, double textHeight, double cellWidth) {
   U = u; V = v; TextHeight = textHeight; CellWidth = cellWidth;
  }
  /// <summary>Truong chieu cao cu (API v1): chieu cao chu theo don vi giay (mm).</summary>
  internal double Height { get { return TextHeight; } }
  internal TitleBlockPlacement Clone() { return new TitleBlockPlacement(U, V, TextHeight, CellWidth); }
 }

 /// <summary>
 /// Mot entry cua ban do: vi tri cac o cho MOT cap (ten layout, ten block khung ten) + anchor vung khung ten
 /// trong toa do local cua block + scale cua block luc hieu chinh.
 /// </summary>
 internal sealed class TitleBlockEntry {
  /// <summary>Ten layout dac biet cho du lieu v1 cu (dung chung moi layout).</summary>
  internal const string GlobalLayout = "*";

  internal readonly string LayoutName;
  internal readonly string BlockName;
  internal readonly TitleBlockRegion Region;
  internal double Scale;
  /// <summary>Chieu cao chu (mm, don vi giay) khi block co scale = 1.</summary>
  internal double UnitHeight;
  internal readonly Dictionary<string, TitleBlockPlacement> Items =
   new Dictionary<string, TitleBlockPlacement>(StringComparer.OrdinalIgnoreCase);

  internal TitleBlockEntry(string layoutName, string blockName, TitleBlockRegion region, double scale, double unitHeight) {
   LayoutName = string.IsNullOrEmpty(layoutName) ? "" : layoutName;
   BlockName = string.IsNullOrEmpty(blockName) ? GlobalLayout : blockName;
   Region = region != null ? region.Clone() : new TitleBlockRegion();
   Scale = Math.Abs(scale) > 1e-9 ? Math.Abs(scale) : 1.0;
   UnitHeight = unitHeight > 1e-9 ? unitHeight : 1.0;
  }

  /// <summary>Du lieu v1 (khong co anchor / scale) — dung lam fallback chung.</summary>
  internal bool IsGlobal { get { return string.Equals(LayoutName, GlobalLayout, StringComparison.Ordinal); } }

  /// <summary>Entry v1: anchor roi ve ca to giay 0..1 va khong biet scale.</summary>
  internal bool IsLegacy { get { return Region.Width <= 1.0 + 1e-9 && Region.Height <= 1.0 + 1e-9; } }

  internal int Count { get { return Items.Count; } }

  /// <summary>Key nhan dien entry trong dictionary.</summary>
  internal static string MakeKey(string layoutName, string blockName) {
   return (string.IsNullOrEmpty(layoutName) ? GlobalLayout : layoutName) + "|"
    + (string.IsNullOrEmpty(blockName) ? GlobalLayout : blockName);
  }

  internal string Key { get { return MakeKey(LayoutName, BlockName); } }

  internal TitleBlockPlacement Get(string fieldKey) {
   TitleBlockPlacement p;
   return fieldKey != null && Items.TryGetValue(fieldKey, out p) ? p : null;
  }

  internal void Set(string fieldKey, double u, double v, double textHeight, double cellWidth) {
   if (fieldKey == null) return;
   Items[fieldKey] = new TitleBlockPlacement(u, v, textHeight > 1e-9 ? textHeight : 1.0, cellWidth > 1e-9 ? cellWidth : 0.0);
  }

  internal void Set(string fieldKey, TitleBlockPlacement place) {
   if (fieldKey == null || place == null) return;
   Set(fieldKey, place.U, place.V, place.TextHeight, place.CellWidth);
  }

  internal void Remove(string fieldKey) {
   if (fieldKey != null) Items.Remove(fieldKey);
  }

  /// <summary>
  /// He so doi chieu cao chu (mm giay) sang don vi ve cua block: chieu cao ki hieu = TextHeight * UnitHeightFor(s_fill).
  /// TextHeight da la don vi giay luc hieu chinh (h * s_cal) nen he so phai la s_fill / s_cal, tuc s_fill * UnitHeight
  /// khi UnitHeight = 1 / s_cal (TENBVCAL luu dung nhu vay). Don vi chuan hoa: nho vay scale block KHONG doi thi chu
  /// giu nguyen, block to gap 2 thi chu to gap 2.
  /// Du lieu khong biet scale luc hieu chinh (v1 cu, seed theo khung mau A2) co Scale = 1 nen he so = s_fill,
  /// giu dung hanh vi cu: chieu cao = Height * scale.
  /// </summary>
  internal double UnitHeightFor(double scaleFactor) {
   double scale = Math.Abs(scaleFactor) > 1e-9 ? Math.Abs(scaleFactor) : 1.0;
   // s_cal: dung UnitHeight khi no la nghich dao scale (entry da hieu chinh), con lai lay Scale cua entry.
   double inverse = UnitHeight > 1e-9 && Math.Abs(UnitHeight * Scale - 1.0) < 1e-6 ? UnitHeight : 1.0 / Scale;
   return scale * inverse;
  }
 }

 /// <summary>
 /// Ban do vi tri cac o chu khung ten, luu o %APPDATA%\TGIRR\title-map.txt.
 /// Format: header "v1" (file cu) hoac "v2" (them anchor vung khung ten, scale, ten layout, ten block, cell width).
 /// Moi entry: <![CDATA[@Layout|Block|minX,minY,maxX,maxY|scale|unitHeight]]> roi den cac dong "FIELD=U;V;TextHeight;CellWidth".
 /// File v1 chi co cac dong KEY=U;V;Height (chuan hoa theo CA to giay) -> nap thanh entry global "|*".
 /// </summary>
 internal sealed class TitleBlockMap {
  /// <summary>Be rong khung mau (don vi ve) cua v1 — chi dung khi nap du lieu cu.</summary>
  internal const double ReferenceWidth = 463.199;
  internal const string FormatVersion = "v2";
  const string LegacyVersion = "v1";
  /// <summary>Chieu cao chu co so (mm) cua du lieu v1 (chua biet scale block luc hieu chinh).</summary>
  const double LegacyUnitHeight = 3.2;
  /// <summary>Vung khung ten mac dinh (don vi ve cua TGIRR_TB_A2.dwg): 180 x 70 tai goc phai duoi (463.162 x 327.489).</summary>
  const double TemplatePaperWidth = 463.162;
  const double TemplatePaperHeight = 327.489;
  const double TemplateTitleWidth = 180.0;
  const double TemplateTitleHeight = 70.0;

  internal readonly List<TitleBlockEntry> Entries = new List<TitleBlockEntry>();

  /// <summary>So o chu co vi tri trong entry global (API cu) — doc lap voi so layout da hieu chinh.</summary>
  internal int Count { get { return FieldCount; } }

  /// <summary>Tong so o chu tren moi entry (de bao cao cho nguoi dung).</summary>
  internal int FieldCount {
   get {
    int total = 0;
    foreach (var entry in Entries) total += entry.Count;
    return total;
   }
  }

  /// <summary>Entry dung ten layout + ten block (khong phan biet hoa thuong).</summary>
  internal TitleBlockEntry Find(string layoutName, string blockName) {
   string key = TitleBlockEntry.MakeKey(layoutName, blockName);
   foreach (var entry in Entries) if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase)) return entry;
   return null;
  }

  /// <summary>Entry cua layout dang hieu chinh; tu tao (voi anchor cho truoc) neu chua co.</summary>
  internal TitleBlockEntry EntryFor(string layoutName, string blockName, TitleBlockRegion region, double scale, double unitHeight) {
   foreach (var entry in Entries) {
    if (!string.Equals(entry.Key, TitleBlockEntry.MakeKey(layoutName, blockName), StringComparison.OrdinalIgnoreCase)) continue;
    // Entry mac dinh dùng chung ("*|*") chi la diem xuat phat: layout that phai co ban ghi rieng,
    // neu khong hieu chinh layout se ghi de len vi tri mac dinh.
    if (!entry.IsGlobal || string.Equals(layoutName, TitleBlockEntry.GlobalLayout, StringComparison.Ordinal)) return entry;
   }
   var created = new TitleBlockEntry(layoutName, blockName, region, scale, unitHeight);
   Entries.Add(created);
   return created;
  }

  /// <summary>Bo entry cua (layout, block) roi them lai — dung khi hieu chinh lai tu dau.</summary>
  internal TitleBlockEntry Replace(string layoutName, string blockName, TitleBlockRegion region, double scale, double unitHeight) {
   Remove(layoutName, blockName);
   return EntryFor(layoutName, blockName, region, scale, unitHeight);
  }

  internal bool Remove(string layoutName, string blockName) {
   string key = TitleBlockEntry.MakeKey(layoutName, blockName);
   // Khong bao gio xoa entry mac dinh (seed) — no la goc cua fallback "Default()".
   int removed = Entries.RemoveAll(e => string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase) && !e.IsGlobal);
   return removed > 0;
  }

  /// <summary>Entry v1 cu (dung chung moi layout), neu con.</summary>
  internal TitleBlockEntry Global() {
   foreach (var entry in Entries) if (entry.IsGlobal) return entry;
   return null;
  }

  /// <summary>
  /// Vi tri 1 o chu (tuong thich API cu, khong chi ro layout): dung entry global / mac dinh.
  /// Code CAD nen goi ban co layoutName + blockName de lay dung ban do cua layout hien hanh.
  /// </summary>
  internal TitleBlockPlacement Get(string fieldKey) {
   return Get(fieldKey, TitleBlockEntry.GlobalLayout, TitleBlockEntry.GlobalLayout, out dummy);
  }

  static string dummy;

  /// <summary>Danh sach o cua entry global (API cu; entry global luon ton tai sau Load/Default).</summary>
  internal Dictionary<string, TitleBlockPlacement> Items {
   get {
    var map = Global();
    return map != null ? map.Items : new Dictionary<string, TitleBlockPlacement>(StringComparer.OrdinalIgnoreCase);
   }
  }

  /// <summary>Ghi vi tri 1 o vao entry global (duong tat tuong thich API cu; TENBVCAL dung entry theo layout).</summary>
  internal void Set(string fieldKey, double u, double v, double height) {
   TitleBlockEntry entry = Global();
   if (entry == null) {
    entry = new TitleBlockEntry(TitleBlockEntry.GlobalLayout, TitleBlockEntry.GlobalLayout,
     new TitleBlockRegion(0.0, 0.0, 1.0, 1.0), 1.0, LegacyUnitHeight);
    Entries.Insert(0, entry);
   }
   entry.Set(fieldKey, u, v, height, 0.0);
  }

  /// <summary>Vi tri 1 o chu: theo thu tu uu tien trung layout -> cung block o layout khac -> v1 -> mac dinh.</summary>
  internal TitleBlockPlacement Get(string fieldKey, string layoutName, string blockName, out string source) {
   TitleBlockPlacement place = Resolve(fieldKey, layoutName, blockName, out source);
   if (place != null) return place;
   place = DefaultPlacement(fieldKey);
   if (place != null) source = "default";
   return place;
  }

  TitleBlockPlacement Resolve(string fieldKey, string layoutName, string blockName, out string source) {
   source = "";
   if (fieldKey == null) return null;
   // 1. Dung layout + dung block.
   TitleBlockEntry entry = Find(layoutName, blockName);
   if (entry != null) {
    TitleBlockPlacement place = entry.Get(fieldKey);
    if (place != null) { source = entry.IsGlobal ? (entry.IsLegacy ? "v1" : "seed") : "layout"; return place; }
   }
   // 2. Cung block ten do nhung khac layout (vi tri chuan hoa theo vung khung ten nen dung lai duoc).
   if (!string.IsNullOrEmpty(blockName)) {
    foreach (var other in Entries) {
     if (other.IsGlobal || !string.Equals(other.BlockName, blockName, StringComparison.OrdinalIgnoreCase)) continue;
     TitleBlockPlacement place = other.Get(fieldKey);
     if (place != null) { source = "block"; return place; }
    }
   }
   // 3. Du lieu v1 cu / entry mac dinh (global "*|*" luon ton tai sau Load hoac Default).
   var legacy = Global();
   if (legacy != null) {
    TitleBlockPlacement place = legacy.Get(fieldKey);
    if (place != null) { source = legacy.IsLegacy ? "v1" : "seed"; return place; }
   }
   // 4. Mac dinh theo file mau A2.
   return null;
  }

  /// <summary>Ban do mac dinh (theo cac dong do duoc cua TGIRR_TB_A2.dwg + vung khung ten 180x70).</summary>
  internal static TitleBlockMap Default() {
   var map = new TitleBlockMap();
   var region = new TitleBlockRegion(TemplatePaperWidth - TemplateTitleWidth, 0.0, TemplatePaperWidth, TemplateTitleHeight);
   var entry = new TitleBlockEntry(TitleBlockEntry.GlobalLayout, "*", region, 1.0, LegacyUnitHeight);
   Add(entry, "DU_AN", 0.9092, 4.2);
   Add(entry, "DIA_DIEM", 0.8309, 3.2);
   Add(entry, "CHU_DAU_TU", 0.7237, 3.2);
   Add(entry, "DON_VI_TK", 0.6018, 3.2);
   Add(entry, "TVGS", 0.4998, 3.2);
   Add(entry, "NHA_THAU", 0.3852, 3.2);
   Add(entry, "KY_HIEU", 0.2844, 3.5);
   Add(entry, "LOAI_BV", 0.2513, 3.5);
   Add(entry, "TY_LE", 0.2188, 3.5);
   Add(entry, "HANG_MUC", 0.1805, 3.4);
   Add(entry, "TEN_BV", 0.1296, 3.6);
   map.Entries.Add(entry);
   return map;
  }

  static void Add(TitleBlockEntry entry, string key, double v, double height) {
   entry.Set(key, 0.87, v, height, 0.0);
  }

  /// <summary>Vi tri mac dinh cua 1 truong (null voi truong dieu khien kho giay).</summary>
  internal static TitleBlockPlacement DefaultPlacement(string fieldKey) {
   TitleBlockField field = TitleBlockFields.Find(fieldKey);
   if (field == null || field.IsPaperSize) return null;
   TitleBlockEntry entry = new TitleBlockEntry(TitleBlockEntry.GlobalLayout, "*", new TitleBlockRegion(), 1.0, LegacyUnitHeight);
   Add(entry, field.Key, 0.0, field.Height);
   return entry.Get(field.Key);
  }

  internal static TitleBlockMap Load(string path) {
   var map = Default();
   if (string.IsNullOrEmpty(path) || !File.Exists(path)) return map;
   string[] lines;
   try { lines = File.ReadAllLines(path, Encoding.UTF8); } catch { return map; }
   string header = "";
   var fileEntries = new List<TitleBlockEntry>();
   TitleBlockEntry current = null;
   foreach (string raw in lines) {
    if (raw == null) continue;
    // Bo BOM (co the lot vao neu nguoi dung sua file bang Notepad) truoc khi xet header.
    string line = raw.Trim().TrimStart('\uFEFF').Trim();
    if (line.Length == 0) continue;
    if (line.StartsWith("#")) continue;
    if (line.StartsWith(LegacyVersion, StringComparison.OrdinalIgnoreCase) || line.StartsWith(FormatVersion, StringComparison.OrdinalIgnoreCase)) {
     if (header.Length == 0) header = line.Substring(0, 2).ToLowerInvariant();
     continue;
    }
    if (line[0] == '@') {
     // Dong "@..." mo entry moi; cac dong "KEY=U;V;..." ngay sau do thuoc entry nay.
     current = ParseHeader(line);
     if (current != null) fileEntries.Add(current);
     continue;
    }
    if (current != null) ParseItem(current, line);
   }
   if (header == LegacyVersion) ParseLegacy(fileEntries, lines);
   // Ghep: entry trong file thay cho seed cung key; seed chi con khi file khong co entry global nao.
   var merged = new List<TitleBlockEntry>();
   bool fileHasGlobal = fileEntries.Exists(e => e.IsGlobal && e.Count > 0);
   foreach (var entry in fileEntries) {
    if (entry.IsGlobal && entry.Count == 0 && fileHasGlobal) continue;
    if (merged.Exists(e => string.Equals(e.Key, entry.Key, StringComparison.OrdinalIgnoreCase))) continue;
    merged.Add(entry);
   }
   if (!merged.Exists(e => e.IsGlobal)) merged.Insert(0, map.Entries[0]);
   map.Entries.Clear();
   map.Entries.AddRange(merged);
   return map;
  }

  /// <summary>Doc dong header "@Layout|Block|minX,minY,maxX,maxY|scale|unitHeight" -> entry rong (chua co o nao).</summary>
  static TitleBlockEntry ParseHeader(string line) {
   string[] parts = line.Substring(1).Split('|');
   if (parts.Length < 5) return null;
   string layoutName = Decode(parts[0]);
   string blockName = Decode(parts[1]);
   double scale, unitHeight;
   if (!TryNum(parts[3], out scale)) return null;
   if (!TryNum(parts[4], out unitHeight)) unitHeight = LegacyUnitHeight;
   TitleBlockRegion region = ParseRegion(parts[2]);
   if (region == null) return null;
   return new TitleBlockEntry(layoutName, blockName, region, scale, unitHeight);
  }

  /// <summary>Doc 1 dong "KEY=U;V;TextHeight;CellWidth" vao entry. Tra ve true khi doc duoc.</summary>
  static bool ParseItem(TitleBlockEntry entry, string line) {
   int eq = line.IndexOf('=');
   if (eq <= 0) return false;
   string key = line.Substring(0, eq).Trim();
   string[] parts = line.Substring(eq + 1).Split(';');
   if (parts.Length < 2) return false;
   double u, v, h, w;
   if (!TryNum(parts[0], out u)) return false;
   if (!TryNum(parts[1], out v)) return false;
   if (parts.Length < 3 || !TryNum(parts[2], out h) || h <= 1e-9) h = LegacyUnitHeight;
   if (parts.Length < 4 || !TryNum(parts[3], out w)) w = 0.0;
   entry.Set(key, u, v, h, w);
   return true;
  }

  static TitleBlockRegion ParseRegion(string text) {
   if (string.IsNullOrEmpty(text)) return null;
   string[] nums = text.Split(',');
   if (nums.Length < 4) return null;
   double minX, minY, maxX, maxY;
   if (!TryNum(nums[0], out minX)) return null;
   if (!TryNum(nums[1], out minY)) return null;
   if (!TryNum(nums[2], out maxX)) return null;
   if (!TryNum(nums[3], out maxY)) return null;
   return new TitleBlockRegion(minX, minY, maxX, maxY);
  }

  /// <summary>
  /// File v1: header "v1" + cac dong KEY=U;V;Height (chuan hoa theo ca to giay).
  /// Nap thanh entry global "*|*" de giu du lieu nguoi dung da hieu chinh tu truoc.
  /// </summary>
  static void ParseLegacy(List<TitleBlockEntry> entries, string[] lines) {
   var entry = new TitleBlockEntry(
    TitleBlockEntry.GlobalLayout, "*",
    new TitleBlockRegion(0.0, 0.0, 1.0, 1.0),
    1.0, LegacyUnitHeight);
   int count = 0;
   foreach (string raw in lines) {
    if (raw == null) continue;
    string line = raw.Trim().TrimStart('\uFEFF').Trim();
    if (line.Length == 0 || line.StartsWith("#")) continue;
    if (line.StartsWith("v1", StringComparison.OrdinalIgnoreCase)) continue;
    int eq = line.IndexOf('=');
    if (eq <= 0) continue;
    string key = line.Substring(0, eq).Trim();
    string[] parts = line.Substring(eq + 1).Split(';');
    if (parts.Length < 2) continue;
    double u, v, h;
    if (!TryNum(parts[0], out u)) continue;
    if (!TryNum(parts[1], out v)) continue;
    if (parts.Length < 3 || !TryNum(parts[2], out h) || h <= 1e-9) h = LegacyUnitHeight;
    entry.Set(key, u, v, h, 0.0);
    count++;
   }
   if (count == 0) return;
   entries.RemoveAll(e => e.IsGlobal);
   entries.Insert(0, entry);
  }

  /// <summary>Ghi lai toan bo ban do dang format v2 (luon gom entry mac dinh de khong mat du lieu goc).</summary>
  internal void Save(string path) {
   string dir = Path.GetDirectoryName(path);
   if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
   var lines = new List<string> { FormatVersion, "# TGIRR khung ten: moi entry = @Layout|Block|minX,minY,maxX,maxY|scale|unitHeight" };
   var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   // Entry global (du lieu v1 cu hoac seed) luon ghi truoc; seed chi ghi khi ban do chua co entry global nao.
   TitleBlockEntry seed = Default().Entries[0];
   if (Global() == null) {
    lines.Add(FormatEntry(seed));
    written.Add(seed.Key);
   }
   foreach (var entry in Entries) {
    if (written.Contains(entry.Key)) continue;
    written.Add(entry.Key);
    lines.Add(FormatEntry(entry));
   }
   File.WriteAllLines(path, lines, new UTF8Encoding(false));
  }

  static string FormatEntry(TitleBlockEntry entry) {
   var sb = new StringBuilder();
   sb.Append('@').Append(Encode(entry.LayoutName)).Append('|').Append(Encode(entry.BlockName)).Append('|');
   sb.Append(Num(entry.Region.MinX)).Append(',').Append(Num(entry.Region.MinY)).Append(',')
    .Append(Num(entry.Region.MaxX)).Append(',').Append(Num(entry.Region.MaxY));
   sb.Append('|').Append(Num(entry.Scale)).Append('|').Append(Num(entry.UnitHeight));
   foreach (var field in TitleBlockFields.All) {
    TitleBlockPlacement place = entry.Get(field.Key);
    if (place == null) continue;
    sb.Append('\n').Append(field.Key).Append('=')
     .Append(Num(place.U)).Append(';')
     .Append(Num(place.V)).Append(';')
     .Append(Num(place.TextHeight)).Append(';')
     .Append(Num(place.CellWidth));
   }
   return sb.ToString();
  }

  static string Num(double value) {
   return value.ToString("0.######", CultureInfo.InvariantCulture);
  }

  static bool TryNum(string text, out double value) {
   return double.TryParse((text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
  }

  /// <summary>Ky tu phan cach dong ('|', ',') trong ten layout/block duoc escape.</summary>
  static string Encode(string text) {
   if (string.IsNullOrEmpty(text)) return "";
   return text.Replace("\\", "\\\\").Replace("|", "\\p").Replace(",", "\\c").Replace("\n", "\\n").Replace("\r", "");
  }

  static string Decode(string text) {
   if (string.IsNullOrEmpty(text)) return "";
   var sb = new StringBuilder(text.Length);
   for (int i = 0; i < text.Length; i++) {
    char c = text[i];
    if (c == '\\' && i + 1 < text.Length) {
     char next = text[++i];
     if (next == 'p') sb.Append('|');
     else if (next == 'c') sb.Append(',');
     else if (next == 'n') sb.Append('\n');
     else sb.Append(next);
    } else sb.Append(c);
   }
   return sb.ToString();
  }
 }

 /// <summary>Duong dan + doc/ghi ho so. Ho so hien hanh: %APPDATA%\TGIRR\title-block.txt.</summary>
 internal static class TitleBlockStore {
  internal static string Root {
   get {
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    return Path.Combine(appData, "TGIRR");
   }
  }

  internal static string CurrentFile { get { return Path.Combine(Root, "title-block.txt"); } }
  internal static string MapFile { get { return Path.Combine(Root, "title-map.txt"); } }
  internal static string ProjectsDir { get { return Path.Combine(Root, "projects"); } }

  internal static TitleBlockProfile LoadCurrent() {
   try { return TitleBlockProfile.Load(CurrentFile); } catch { return new TitleBlockProfile(); }
  }

  internal static void SaveCurrent(TitleBlockProfile profile) {
   if (profile == null) return;
   profile.Save(CurrentFile);
   try {
    string name = SafeName(profile.Get("DU_AN"));
    profile.Save(Path.Combine(ProjectsDir, name + ".txt"));
   } catch { }
  }

  /// <summary>Ten file an toan tu ten du an (giu chu + so, thay con lai bang '-').</summary>
  internal static string SafeName(string text) {
   if (string.IsNullOrEmpty(text)) return "du-an";
   var sb = new StringBuilder();
   foreach (char c in text.Trim()) {
    if (char.IsLetterOrDigit(c)) sb.Append(c);
    else if (sb.Length == 0 || sb[sb.Length - 1] != '-') sb.Append('-');
   }
   string name = sb.ToString().Trim('-');
   if (name.Length == 0) name = "du-an";
   if (name.Length > 80) name = name.Substring(0, 80).Trim('-');
   return name;
  }
 }
}
