using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Mot dong cua danh muc = MOT layout, voi gia tri cac truong khung ten do TENBV ghi
 /// (MText co XData TGIRR_TB). Do TitleBlockIndexCommands doc khi quet ban ve.
 /// </summary>
 internal sealed class TitleBlockIndexRecord {
  /// <summary>Ten layout (hien thi) — cot "Layout" cua bang.</summary>
  internal string LayoutName;
  /// <summary>Thu tu tab cua layout; null khi khong doc duoc (host khong cho mo doi tuong Layout).</summary>
  internal int? TabOrder;
  /// <summary>Key truong khung ten -> gia tri. Cap trung key: ban ghi doc sau thang (dung nghia TENBV).</summary>
  internal readonly Dictionary<string, string> Values =
   new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

  internal TitleBlockIndexRecord() { }

  internal TitleBlockIndexRecord(string layoutName) {
   LayoutName = layoutName ?? "";
  }

  internal string Get(string key) {
   if (string.IsNullOrEmpty(key) || Values.Count == 0) return "";
   string value;
   return Values.TryGetValue(key, out value) && value != null ? value : "";
  }

  internal void Set(string key, string value) {
   if (string.IsNullOrEmpty(key)) return;
   Values[key] = value ?? "";
  }

  /// <summary>Gop gia tri 1 truong, tra ve true khi da ghi (ban sau thay ban truoc).</summary>
  internal bool Put(string key, string value) {
   if (TitleBlockFields.Find(key) == null) return false;
   Set(key, value);
   return true;
  }
 }

 /// <summary>Mot cot cua danh muc: Key truong khung ten; rong = cot "Layout".</summary>
 internal sealed class TitleBlockIndexColumn {
  internal readonly string Key, Header;
  internal TitleBlockIndexColumn(string key, string header) {
   Key = key ?? "";
   Header = header ?? "";
  }
 }

 /// <summary>Bang danh muc da dung san: tieu de cot + cac dong (moi dong la mang chuoi) + do rong cot.</summary>
 internal sealed class TitleBlockIndexTable {
  internal readonly string[] Headers;
  internal readonly string[][] Rows;
  internal readonly double[] ColumnWidths;
  internal TitleBlockIndexTable(string[] headers, string[][] rows, double[] columnWidths) {
   Headers = headers ?? new string[0];
   Rows = rows ?? new string[0][];
   ColumnWidths = columnWidths ?? new double[0];
  }
  internal int ColumnCount { get { return Headers.Length; } }
  internal int RowCount { get { return Rows.Length; } }
 }

 /// <summary>
 /// THUAN (khong API CAD): cac hang so + ham dung danh muc ban ve. Command chi quet layout,
 /// MText, XData roi goi cac ham o day — vay test console duoc va port nguyen van sang 3 host.
 ///
 /// Quy uoc CSV: UTF-8 co BOM (Excel doc dung tieng Viet), CRLF, phan cach ";" (Excel khu vuc
 /// dung dau phay thap phan van hieu), o co ";", nhay kep, xuong dong hoac khoang trang dau/cuoi
 /// duoc boc nhay kep, nhay kep ben trong nhan doi. Ma hoa kieu "\\m+..." cua MText KHONG xuat hien
 /// o day vi XData chi luu gia tri chu thuong (do Escape cua TENBV da giai ma truoc khi luu).
 /// </summary>
 internal static class TitleBlockIndexService {
  /// <summary>Key cua truong "So ban ve" trong TitleBlockFields (nhan: Ky hieu / so ban ve).</summary>
  internal const string DrawingNoKey = "KY_HIEU";
  /// <summary>Tieu de cot So ban ve, dung khi TitleBlockFields khong con Key do.</summary>
  internal const string DrawingNoHeader = "So ban ve";

  /// <summary>Dau phan cach cot CSV.</summary>
  internal const char Delimiter = ';';
  /// <summary>Duoi file CSV mac dinh (canh file DWG).</summary>
  internal const string DefaultFileSuffix = "-danhmuc.csv";

  /// <summary>
  /// Cot mac dinh cho danh muc: So ban ve, Ten ban ve, Ty le, Kho giay, Ngay.
  /// Cot "STT" va "Layout" do TitleBlockIndexBuilder tu chen (khong phai truong khung ten).
  /// </summary>
  internal static readonly string[] DefaultKeys = new[] {
   DrawingNoKey, "TEN_BV", "TY_LE", "KHO_GIAY", "NGAY"
  };

  /// <summary>Nhan cua mot truong khung ten; Key la nhan du phong khi khong tim thay.</summary>
  internal static string LabelOf(string key) {
   TitleBlockField field = TitleBlockFields.Find(key);
   if (field != null) return field.Label;
   return key == null ? "" : key;
  }

  /// <summary>Tieu de cot "So ban ve" (do theo Key KY_HIEU cua TitleBlockFields).</summary>
  internal static string DrawingNoHeaderText() {
   TitleBlockField field = TitleBlockFields.Find(DrawingNoKey);
   if (field != null && !string.IsNullOrEmpty(field.Label)) return field.Label;
   return DrawingNoHeader;
  }

  /// <summary>Tieu de cot cho mot Key truong khung ten.</summary>
  internal static string HeaderOf(string key) {
   if (string.IsNullOrEmpty(key)) return "";
   if (string.Equals(key, DrawingNoKey, StringComparison.OrdinalIgnoreCase)) return DrawingNoHeaderText();
   return LabelOf(key);
  }

  /// <summary>Chia danh sach Key (luu cai dat) — giu thu tu, bo trung, bo Key la.</summary>
  internal static string[] ReadKeys(string settings) {
   if (string.IsNullOrEmpty(settings)) return new string[0];
   var list = new List<string>();
   foreach (string part in settings.Split(new[] { ',', ';' })) {
    string key = (part ?? "").Trim().TrimStart('\uFEFF');
    if (key.Length == 0) continue;
    bool seen = false;
    foreach (string existing in list) if (string.Equals(existing, key, StringComparison.OrdinalIgnoreCase)) seen = true;
    if (!seen) list.Add(key);
   }
   return list.ToArray();
  }

  /// <summary>
  /// Bo chon cot: chi giu Key co that trong TitleBlockFields, giu thu tu chuan (DU_AN -> SO_TO).
  /// Danh sach rong/khong hop le -> ve fallback (mac dinh la DefaultKeys), khong bao gio bang rong.
  /// </summary>
  internal static string[] Selection(IEnumerable<string> selectedKeys, IEnumerable<string> fallback) {
   var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   if (selectedKeys != null) {
    foreach (string key in selectedKeys) {
     if (string.IsNullOrEmpty(key) || key.IndexOf(',') >= 0 || key.IndexOf(';') >= 0) continue;
     if (TitleBlockFields.Find(key) != null) wanted.Add(key);
    }
   }
   if (wanted.Count == 0 && fallback != null) {
    foreach (string key in fallback) {
     if (key == null || TitleBlockFields.Find(key) == null) continue;
     wanted.Add(key);
    }
   }
   if (wanted.Count == 0) {
    foreach (TitleBlockField field in TitleBlockFields.All) {
     if (!field.IsPaperSize) wanted.Add(field.Key);
    }
   }
   var result = new List<string>();
   foreach (TitleBlockField field in TitleBlockFields.All) {
    if (wanted.Contains(field.Key)) result.Add(field.Key);
   }
   return result.ToArray();
  }

  /// <summary>Do dai hien thi cua chuoi (bo CR, tab va khoang trang tinh nhu 1 ky tu).</summary>
  internal static int VisibleLength(string text) {
   if (string.IsNullOrEmpty(text)) return 0;
   int count = 0;
   foreach (char c in text) {
    if (c == '\r') continue;
    count++;
   }
   return count;
  }

  /// <summary>
  /// Do rong cot (don vi ve cua layout) theo noi dung: dai nhat giua tieu de va cac gia tri,
  /// nhan he so charWidth, cong le, kep trong [minWidth, maxWidth]. maxWidth &lt;= 0 = khong gioi han.
  /// </summary>
  internal static double ColumnWidth(string header, IEnumerable<string> values, double charWidth,
   double pad, double minWidth, double maxWidth) {
   double factor = charWidth > 1e-9 ? charWidth : 1.0;
   double longest = VisibleLength(header);
   if (values != null) {
    foreach (string value in values) {
     double length = VisibleLength(value);
     if (length > longest) longest = length;
    }
   }
   double width = longest * factor + (pad > 0 ? pad : 0.0);
   if (width < minWidth) width = minWidth;
   if (maxWidth > 0 && width > maxWidth) width = maxWidth;
   return width;
  }

  /// <summary>
  /// Duong dan CSV mac dinh: cung thu muc file DWG, &lt;ten-dwg&gt;-danhmuc.csv. Ban ve chua luu
  /// (Drawing1, khong co duong dan) -> thu muc Documents: danh-muc-ban-ve.csv.
  /// </summary>
  internal static string DefaultCsvPath(string dwgPath) {
   string name = "";
   string dir = "";
   if (!string.IsNullOrEmpty(dwgPath)) {
    dir = Path.GetDirectoryName(dwgPath) ?? "";
    name = Path.GetFileNameWithoutExtension(dwgPath) ?? "";
   }
   if (string.IsNullOrEmpty(name) || string.Equals(name, "Drawing1", StringComparison.OrdinalIgnoreCase)) {
    dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    name = "danh-muc-ban-ve";
   }
   string file = name + DefaultFileSuffix;
   return string.IsNullOrEmpty(dir) ? file : Path.Combine(dir, file);
  }

  /// <summary>Ten file goi y trong hop thoai luu CSV.</summary>
  internal static string SuggestedFileName(string dwgPath) {
   string path = DefaultCsvPath(dwgPath);
   string name = string.IsNullOrEmpty(path) ? "" : Path.GetFileName(path);
   return string.IsNullOrEmpty(name) ? "danh-muc-ban-ve.csv" : name;
  }

  /// <summary>Dong trang thai "n dong / k layout" cho dong lenh.</summary>
  internal static string Summary(int rowCount, int layoutCount) {
   return rowCount.ToString(CultureInfo.InvariantCulture) + " dong ("
    + layoutCount.ToString(CultureInfo.InvariantCulture) + " layout)";
  }
 }

 /// <summary>
 /// Xep hang dong + dung bang danh muc (tieu de, dong, do rong cot) va sinh CSV. THUAN, khong API CAD.
 /// </summary>
 internal static class TitleBlockIndexBuilder {
  /// <summary>Key cua cot STT tren bang (cot he thong, khong phai truong khung ten).</summary>
  internal const string IndexColumnKey = "STT";
  /// <summary>Key cua cot Layout tren bang (cot he thong).</summary>
  internal const string LayoutColumnKey = "Layout";
  internal const string IndexHeader = "STT";
  internal const string LayoutHeader = "Layout (ten tab)";

  /// <summary>Be rong trung binh 1 ky tu (don vi ve) khi uoc luong do rong cot.</summary>
  internal const double CharWidth = 2.0;
  internal const double MinColumnWidth = 18.0;
  internal const double MaxColumnWidth = 220.0;
  internal const double ColumnWidthPad = 6.0;

  /// <summary>Tuy chon dung bang: cot nao, STT/Layout co hien khong, be rong chuoi de tinh do rong.</summary>
  internal sealed class Options {
   internal string[] Keys = TitleBlockIndexService.DefaultKeys;
   internal bool IncludeIndex = true;
   internal bool IncludeLayout = true;
   internal double CharWidth = TitleBlockIndexBuilder.CharWidth;
   internal double MinColumnWidth = TitleBlockIndexBuilder.MinColumnWidth;
   internal double MaxColumnWidth = TitleBlockIndexBuilder.MaxColumnWidth;
   internal double ColumnWidthPad = TitleBlockIndexBuilder.ColumnWidthPad;
  }

  /// <summary>
  /// So sanh 2 dong: theo TabOrder khi ca hai deu biet (layout khong biet xuong cuoi), roi theo
  /// ten kieu TU NHIEN (Layout2 &lt; Layout10), cuoi cung theo thu tu chuoi de xac dinh.
  /// </summary>
  internal static int CompareRecords(TitleBlockIndexRecord a, TitleBlockIndexRecord b) {
   if (a == null && b == null) return 0;
   if (a == null) return -1;
   if (b == null) return 1;
   bool hasA = a.TabOrder.HasValue, hasB = b.TabOrder.HasValue;
   if (hasA && hasB) {
    int byTab = a.TabOrder.Value.CompareTo(b.TabOrder.Value);
    if (byTab != 0) return byTab;
   } else if (hasA != hasB) {
    return hasA ? -1 : 1;
   }
   int byName = CompareNatural(a.LayoutName, b.LayoutName);
   if (byName != 0) return byName;
   return string.Compare(a.LayoutName ?? "", b.LayoutName ?? "", StringComparison.Ordinal);
  }

  /// <summary>
  /// So sanh ten kieu "natural": cum chu so so sanh theo GIA TRI (Layout2 &lt; Layout10),
  /// cac cum chu so sanh khong phan biet hoa thuong. So co it so 0 dung truoc hon dung truoc
  /// (Layout2 &lt; Layout02) de thu tu luon xac dinh.
  /// </summary>
  internal static int CompareNatural(string a, string b) {
   if (string.IsNullOrEmpty(a)) return string.IsNullOrEmpty(b) ? 0 : -1;
   if (string.IsNullOrEmpty(b)) return 1;
   int i = 0, j = 0;
   while (i < a.Length && j < b.Length) {
    if (char.IsDigit(a[i]) && char.IsDigit(b[j])) {
     int startI = i, startJ = j;
     // Bo so 0 dau de so sanh theo gia tri, nhung phai nho lai de pha bang nhau.
     while (i < a.Length - 1 && a[i] == '0' && char.IsDigit(a[i + 1])) i++;
     while (j < b.Length - 1 && b[j] == '0' && char.IsDigit(b[j + 1])) j++;
     int endI = i, endJ = j;
     while (endI < a.Length && char.IsDigit(a[endI])) endI++;
     while (endJ < b.Length && char.IsDigit(b[endJ])) endJ++;
     int lenI = endI - i, lenJ = endJ - j;
     if (lenI != lenJ) return lenI < lenJ ? -1 : 1;
     for (int k = 0; k < lenI; k++) {
      if (a[i + k] != b[j + k]) return a[i + k] < b[j + k] ? -1 : 1;
     }
     int zerosI = i - startI, zerosJ = j - startJ;
     if (zerosI != zerosJ) return zerosI < zerosJ ? -1 : 1;
     i = endI;
     j = endJ;
     continue;
    }
    char la = char.ToLowerInvariant(a[i]), lb = char.ToLowerInvariant(b[j]);
    if (la != lb) return la < lb ? -1 : 1;
    i++;
    j++;
   }
   return i < a.Length ? 1 : (j < b.Length ? -1 : 0);
  }

  /// <summary>Xep hang dong theo CompareRecords (tra ve danh sach moi, khong sua dau vao).</summary>
  internal static List<TitleBlockIndexRecord> Sort(IEnumerable<TitleBlockIndexRecord> records) {
   var list = new List<TitleBlockIndexRecord>();
   if (records != null) {
    foreach (TitleBlockIndexRecord record in records) if (record != null) list.Add(record);
   }
   list.Sort(CompareRecords);
   return list;
  }

  /// <summary>Dung bang danh muc tu cac dong: tu xep hang roi tao tieu de, dong va do rong cot.</summary>
  internal static TitleBlockIndexTable BuildTable(IEnumerable<TitleBlockIndexRecord> records, Options options) {
   return BuildTableSorted(Sort(records), options);
  }

  /// <summary>Dung bang tu danh sach da xep san (STT = thu tu trong danh sach).</summary>
  internal static TitleBlockIndexTable BuildTableSorted(List<TitleBlockIndexRecord> sortedRecords, Options options) {
   if (options == null) options = new Options();
   string[] keys = options.Keys != null ? options.Keys : new string[0];
   var headers = new List<string>();
   if (options.IncludeIndex) headers.Add(IndexHeader);
   if (options.IncludeLayout) headers.Add(LayoutHeader);
   foreach (string key in keys) headers.Add(TitleBlockIndexService.HeaderOf(key));

   var rows = new List<string[]>();
   int index = 0;
   if (sortedRecords != null) {
    foreach (TitleBlockIndexRecord record in sortedRecords) {
     if (record == null) continue;
     index++;
     var cells = new List<string>();
     if (options.IncludeIndex) cells.Add(index.ToString(CultureInfo.InvariantCulture));
     if (options.IncludeLayout) cells.Add(record.LayoutName ?? "");
     foreach (string key in keys) cells.Add(record.Get(key));
     rows.Add(cells.ToArray());
    }
   }

   var widths = new double[headers.Count];
   for (int column = 0; column < headers.Count; column++) {
    var values = new List<string>();
    foreach (string[] row in rows) if (column < row.Length) values.Add(row[column]);
    widths[column] = TitleBlockIndexService.ColumnWidth(headers[column], values, options.CharWidth,
     options.ColumnWidthPad, options.MinColumnWidth, options.MaxColumnWidth);
   }
   return new TitleBlockIndexTable(headers.ToArray(), rows.ToArray(), widths);
  }

  /// <summary>
  /// Chuan hoa 1 o CSV: bo ky tu NUL (Excel tu choi), doi xuong dong thanh LF, boc nhay kep khi o
  /// chua dau phan cach / nhay kep / xuong dong / khoang trang dau-cuoi, nhan doi nhay kep ben trong.
  /// </summary>
  internal static string CsvCell(string value) {
   if (value == null) return "";
   string text = value.Replace("\0", "").Replace("\r\n", "\n").Replace('\r', '\n');
   bool quote = text.Length > 0
    && (text.IndexOf(TitleBlockIndexService.Delimiter) >= 0
     || text.IndexOf('"') >= 0
     || text.IndexOf('\n') >= 0
     || char.IsWhiteSpace(text[0])
     || char.IsWhiteSpace(text[text.Length - 1]));
   if (!quote) return text;
   return "\"" + text.Replace("\"", "\"\"") + "\"";
  }

  /// <summary>Mot dong CSV (khong kem xuong dong).</summary>
  internal static string CsvLine(IEnumerable<string> cells) {
   if (cells == null) return "";
   var sb = new StringBuilder();
   bool first = true;
   foreach (string cell in cells) {
    if (!first) sb.Append(TitleBlockIndexService.Delimiter);
    sb.Append(CsvCell(cell));
    first = false;
   }
   return sb.ToString();
  }

  /// <summary>
  /// Toan bo CSV: dong tieu de + cac dong, MOI dong (ke ca dong cuoi) ket thuc bang CRLF — chuan
  /// CSV Windows de Excel khong canh bao dong cuoi va khi noi file khong bi dinh dong.
  /// </summary>
  internal static string Csv(TitleBlockIndexTable table) {
   if (table == null) return "";
   var sb = new StringBuilder();
   sb.Append(CsvLine(table.Headers)).Append("\r\n");
   foreach (string[] row in table.Rows) sb.Append(CsvLine(row)).Append("\r\n");
   return sb.ToString();
  }

  /// <summary>UTF-8 co BOM + CSV (Excel 2016+ nhan dien dung tieng Viet khi co BOM).</summary>
  internal static byte[] CsvBytes(TitleBlockIndexTable table) {
   string text = Csv(table);
   if (text.Length == 0) return new byte[0]; // khong co gi de xuat -> file rong, khong BOM
   byte[] body = new UTF8Encoding(true).GetBytes(text);
   var all = new byte[3 + body.Length];
   all[0] = 0xEF;
   all[1] = 0xBB;
   all[2] = 0xBF;
   Buffer.BlockCopy(body, 0, all, 3, body.Length);
   return all;
  }

  /// <summary>Ghi file CSV (UTF-8 BOM), tu tao thu muc. Nem IOException khi khong ghi duoc.</summary>
  internal static string WriteCsv(string path, TitleBlockIndexTable table) {
   if (string.IsNullOrEmpty(path)) throw new ArgumentException("Duong dan CSV rong.", "path");
   string dir = Path.GetDirectoryName(path);
   if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
   File.WriteAllBytes(path, CsvBytes(table));
   return path;
  }
 }
}
