using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tgirrr.CadLisp;

/// <summary>
/// Regression cho DANH MUC BAN VE (TGIRRDANHMUC): phan THUAN cua tinh nang —
/// chuan hoa o CSV (dau phan cach, nhay kep, xuong dong, tieng Viet), BOM UTF-8,
/// chon cot, xep hang layout tu nhien (Layout2 truoc Layout10), gop truong trung key,
/// ham quy doi ten/duong dan file. Khong cham API CAD (chi link src/shared/TitleBlockIndexService.cs
/// + TitleBlockData.cs).
/// </summary>
class IndexTests {
 static int passed;
 static void Check(string name, bool ok) { if (!ok) throw new Exception("FAILED: " + name); Console.WriteLine("PASS: " + name); passed++; }
 static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

 static TitleBlockIndexRecord Rec(string layout, params string[] pairs) {
  var record = new TitleBlockIndexRecord(layout);
  for (int i = 0; i + 1 < pairs.Length; i += 2) record.Set(pairs[i], pairs[i + 1]);
  return record;
 }

 internal static void Main() {
  Console.OutputEncoding = Encoding.UTF8;
  // ---------- CSV: chuan hoa mot o ----------
  Check("csv: o thuong giu nguyen", TitleBlockIndexBuilder.CsvCell("Ban do tong the") == "Ban do tong the");
  Check("csv: o rong -> chuoi rong", TitleBlockIndexBuilder.CsvCell(null) == "" && TitleBlockIndexBuilder.CsvCell("") == "");
  Check("csv: co dau ';' -> boc nhay kep", TitleBlockIndexBuilder.CsvCell("A;B") == "\"A;B\"");
  Check("csv: co nhay kep -> nhan doi nhay kep", TitleBlockIndexBuilder.CsvCell("Ong 2\"") == "\"Ong 2\"\"\"");
  Check("csv: co nhay kep + ';' cung luc", TitleBlockIndexBuilder.CsvCell("A;\"B\"") == "\"A;\"\"B\"\"\"");
  Check("csv: xuong dong -> boc nhay kep, giu xuong dong",
   TitleBlockIndexBuilder.CsvCell("Dong 1\nDong 2") == "\"Dong 1\nDong 2\"");
  Check("csv: CRLF -> LF ben trong o (Excel van hieu)",
   TitleBlockIndexBuilder.CsvCell("a\r\nb") == "\"a\nb\"");
  Check("csv: CR don le -> LF", TitleBlockIndexBuilder.CsvCell("a\rb") == "\"a\nb\"");
  Check("csv: khoang trang dau bi boc nhay kep", TitleBlockIndexBuilder.CsvCell(" a") == "\" a\"");
  Check("csv: khoang trang cuoi bi boc nhay kep", TitleBlockIndexBuilder.CsvCell("a ") == "\"a \"");
  Check("csv: khoang trang giua khong can boc", TitleBlockIndexBuilder.CsvCell("a b") == "a b");
  Check("csv: dau phay KHONG phai dau phan cach -> khong boc", TitleBlockIndexBuilder.CsvCell("1,5") == "1,5");
  Check("csv: ky tu NUL bi loai bo", TitleBlockIndexBuilder.CsvCell("a\0b") == "ab");
  Check("csv: giu nguyen chu Viet co dau", TitleBlockIndexBuilder.CsvCell("Tưới nhỏ giọt") == "Tưới nhỏ giọt");

  // ---------- CSV: dong ----------
  Check("csv: dong noi bang ';'", TitleBlockIndexBuilder.CsvLine(new[] { "a", "b", "c" }) == "a;b;c");
  Check("csv: dong chi mot o",
   TitleBlockIndexBuilder.CsvLine(new[] { "a;b" }) == "\"a;b\"");
  Check("csv: dong rong", TitleBlockIndexBuilder.CsvLine(new string[0]) == "");

  // ---------- CSV: bang day du ----------
  var table = new TitleBlockIndexTable(
   new[] { "STT", "Layout (ten tab)", "So ban ve", "Ten ban ve" },
   new[] {
    new[] { "1", "Layout1", "KT-01", "Mat bang\nthu tu" },
    new[] { "2", "Layout2", "KT-02", "Mat cat; A-A" }
   },
   new[] { 10.0, 20.0, 26.0, 40.0 });
  string csv = TitleBlockIndexBuilder.Csv(table);
  Check("csv: dong tieu de dung dau", csv.StartsWith("STT;Layout (ten tab);So ban ve;Ten ban ve\r\n"));
  Check("csv: dong ket thuc bang CRLF", csv.EndsWith("\r\n") && !csv.Contains("\r\n\r\n"));
  Check("csv: giu xuong dong trong o duoi dang nhay kep", csv.Contains("\"Mat bang\nthu tu\""));
  Check("csv: o co ';' duoc boc", csv.Contains("\"Mat cat; A-A\""));
  Check("csv: khong BOM trong noi dung chuoi", csv.Length == 0 || csv[0] != '\uFEFF');

  byte[] bytes = TitleBlockIndexBuilder.CsvBytes(table);
  Check("csv bytes: bat dau bang BOM UTF-8 3 byte",
   bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
  string decoded = new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
  Check("csv bytes: noi dung sau BOM = chuoi CSV", decoded == csv);
  Check("csv bytes: khong co byte BOM thu hai", decoded.IndexOf('\uFEFF') < 0);
  Check("csv bytes: bang rong (khong co cot) -> file rong, khong BOM",
   TitleBlockIndexBuilder.CsvBytes(null).Length == 0);
  Check("csv bytes: bang chi co tieu de van co BOM + CRLF",
   TitleBlockIndexBuilder.CsvBytes(new TitleBlockIndexTable(new[] { "A" }, new string[0][], new[] { 5.0 })).Length == 3 + 1 + 2);

  // ---------- Xep hang layout TU NHIEN ----------
  Check("natural: Layout2 < Layout10", TitleBlockIndexBuilder.CompareNatural("Layout2", "Layout10") < 0);
  Check("natural: Layout10 > Layout2", TitleBlockIndexBuilder.CompareNatural("Layout10", "Layout2") > 0);
  Check("natural: Layout1 = Layout1", TitleBlockIndexBuilder.CompareNatural("Layout1", "Layout1") == 0);
  Check("natural: Layout2 < Layout02 (thu tu xac dinh)", TitleBlockIndexBuilder.CompareNatural("Layout2", "Layout02") < 0);
  Check("natural: A1-2 < A1-10", TitleBlockIndexBuilder.CompareNatural("A1-2", "A1-10") < 0);
  Check("natural: khong phan biet hoa thuong", TitleBlockIndexBuilder.CompareNatural("layout2", "LAYOUT10") < 0);
  Check("natural: chuoi rong dung truoc", TitleBlockIndexBuilder.CompareNatural("", "Layout1") < 0);
  Check("natural: Layout1 la tien to -> dung truoc", TitleBlockIndexBuilder.CompareNatural("Layout1", "Layout1A") < 0);
  Check("natural: so nhieu chu so", TitleBlockIndexBuilder.CompareNatural("Sheet5", "Sheet123") < 0);

  // Xep hang theo TabOrder (so do STT) khi layout khong co TabOrder.
  var r1 = Rec("Layout10", "TEN_BV", "BV 10");
  var r2 = Rec("Layout2", "TEN_BV", "BV 2");
  var r3 = Rec("Layout1", "TEN_BV", "BV 1");
  List<TitleBlockIndexRecord> sorted = TitleBlockIndexBuilder.Sort(new[] { r1, r2, r3 });
  Check("sort: khong co TabOrder -> ten tu nhien",
   sorted[0].LayoutName == "Layout1" && sorted[1].LayoutName == "Layout2" && sorted[2].LayoutName == "Layout10");

  var t2 = Rec("Zeta"); t2.TabOrder = 2;
  var t1 = Rec("Alpha"); t1.TabOrder = 1;
  var t3 = Rec("Beta"); t3.TabOrder = 3;
  var t0 = Rec("A0");  // khong doc duoc TabOrder
  List<TitleBlockIndexRecord> byTab = TitleBlockIndexBuilder.Sort(new[] { t2, t0, t1, t3 });
  Check("sort: co TabOrder -> theo thu tu tab",
   byTab[0].TabOrder == 1 && byTab[1].TabOrder == 2 && byTab[2].TabOrder == 3);
  Check("sort: layout khong ro TabOrder xuong cuoi", byTab[3].LayoutName == "A0" && byTab[3].TabOrder == null);
  Check("sort: khong bo mat dong nao", byTab.Count == 4);
  Check("sort: bo qua null", TitleBlockIndexBuilder.Sort(new TitleBlockIndexRecord[] { null, r1 }).Count == 1);

  // ---------- Bang: tieu de / STT / do rong cot ----------
  var options = new TitleBlockIndexBuilder.Options {
   Keys = new[] { TitleBlockIndexService.DrawingNoKey, "TEN_BV", "TY_LE" }
  };
  TitleBlockIndexTable built = TitleBlockIndexBuilder.BuildTable(new[] { r1, r2, r3 }, options);
  Check("bang: tieu de = label TitleBlockFields",
   built.Headers[0] == "STT" && built.Headers[1] == TitleBlockIndexBuilder.LayoutHeader
   && built.Headers[2] == TitleBlockIndexService.DrawingNoHeaderText()
   && built.Headers[3] == "Tên bản vẽ" && built.Headers[4] == "Tỷ lệ");
  Check("bang: 3 dong, 5 cot", built.RowCount == 3 && built.ColumnCount == 5);
  Check("bang: STT 1..n theo thu tu tu nhien",
   built.Rows[0][0] == "1" && built.Rows[0][1] == "Layout1" && built.Rows[1][1] == "Layout2" && built.Rows[2][1] == "Layout10");
  Check("bang: cot vang mat -> o rong", built.Rows[0][4] == "");
  Check("bang: so dong rong cot = so cot", built.ColumnWidths.Length == 5);
  Check("bang: do rong cot >= toi thieu", built.ColumnWidths.All(w => w >= TitleBlockIndexBuilder.MinColumnWidth));
  Check("bang: cot Ten ban ve rong hon cot Ty le", built.ColumnWidths[3] > built.ColumnWidths[4]);
  Check("bang: cot dai bi gioi han (maxWidth)",
   TitleBlockIndexBuilder.BuildTable(new[] { Rec("L1", "TEN_BV", new string('X', 400)) }, options)
    .ColumnWidths.Max() <= TitleBlockIndexBuilder.MaxColumnWidth);

  var noSystem = TitleBlockIndexBuilder.BuildTable(new[] { r1 }, new TitleBlockIndexBuilder.Options {
   Keys = new[] { "TEN_BV" }, IncludeIndex = false, IncludeLayout = false
  });
  Check("bang: tat STT/Layout -> chi con cot truong",
   noSystem.ColumnCount == 1 && noSystem.Headers[0] == "Tên bản vẽ" && noSystem.Rows[0][0] == "BV 10");

  Check("bang: danh sach rong -> chi tieu de", TitleBlockIndexBuilder.BuildTable(new TitleBlockIndexRecord[0], options).RowCount == 0);
  Check("bang: options null dung mac dinh", TitleBlockIndexBuilder.BuildTable(new[] { r1 }, null).Headers.Length >= 3);

  // ---------- Chon cot ----------
  var selected = TitleBlockIndexService.Selection(new[] { "TY_LE", "TEN_BV", "Khac" }, null);
  Check("cot: giu Key hop le theo thu tu chuan", selected.Length == 2 && selected[0] == "TEN_BV" && selected[1] == "TY_LE");
  var fallback = TitleBlockIndexService.Selection(new string[0], new[] { "NGAY", "TY_LE" });
  Check("cot: danh sach rong -> fallback", fallback.Length == 2 && fallback[0] == "TY_LE" && fallback[1] == "NGAY");
  var all = TitleBlockIndexService.Selection(null, null);
  Check("cot: khong chon gi -> toan bo truong (tru kho giay)", all.Length == TitleBlockFields.All.Count(f => !f.IsPaperSize));
  var dup = TitleBlockIndexService.Selection(new[] { "TEN_BV", "ten_bv", "TEN_BV" }, null);
  Check("cot: bo trung khong phan biet hoa thuong", dup.Length == 1);
  var keysFromSettings = TitleBlockIndexService.ReadKeys(" KY_HIEU , TEN_BV ;; ");
  Check("cot: doc lai cai dat bo khoang trang + token rong", keysFromSettings.Length == 2 && keysFromSettings[0] == "KY_HIEU");
  Check("cot: cai dat rong", TitleBlockIndexService.ReadKeys("").Length == 0 && TitleBlockIndexService.ReadKeys(null).Length == 0);

  // ---------- Gop truong trung Key (MText lap trong cung layout) ----------
  var merge = new TitleBlockIndexRecord("Layout1");
  Check("gop: ghi lan dau", merge.Put("TEN_BV", "Ban do 1"));
  Check("gop: ghi lan sau GHI DE (ban doc sau thang)", merge.Put("TEN_BV", "Ban do 2") && merge.Get("TEN_BV") == "Ban do 2");
  Check("gop: dic vu 1 key", merge.Values.Count == 1);
  Check("gop: Key khong co trong TitleBlockFields bi bo", !merge.Put("RAC", "x") && merge.Get("RAC") == "");
  Check("gop: Get key null -> rong", merge.Get(null) == "" && merge.Get("CHUA_CO") == "");
  Check("gop: hoa thuong khong phan biet", merge.Get("ten_bv") == "Ban do 2");
  Check("gop: gia tri null thanh rong", Rec("L", "TY_LE", null).Get("TY_LE") == "");

  // ---------- Tieu de cot ----------
  Check("tieu de: KY_HIEU = label cua TitleBlockFields", TitleBlockIndexService.HeaderOf("KY_HIEU") == TitleBlockServiceDrawingNo());
  Check("tieu de: Key la -> chinh no", TitleBlockIndexService.HeaderOf("KHONGCO") == "KHONGCO");
  Check("tieu de: HeaderText co nhan STT/Layout",
   TitleBlockIndexService.HeaderOf(null) == "" && TitleBlockIndexBuilder.IndexHeader == "STT");

  // ---------- Do rong cot ----------
  double w = TitleBlockIndexService.ColumnWidth("abc", new[] { "12345", "1" }, 1.0, 0.0, 0.0, 0.0);
  Check("do rong: theo noi dung dai nhat", Near(w, 5.0));
  Check("do rong: toi thieu", Near(TitleBlockIndexService.ColumnWidth("a", new string[0], 1.0, 0.0, 10.0, 0.0), 10.0));
  Check("do rong: toi da", Near(TitleBlockIndexService.ColumnWidth("a", new[] { new string('x', 100) }, 1.0, 0.0, 0.0, 20.0), 20.0));
  Check("do rong: cong le", Near(TitleBlockIndexService.ColumnWidth("abc", new string[0], 2.0, 6.0, 0.0, 0.0), 12.0));
  Check("do rong: maxWidth <= 0 = khong gioi han",
   Near(TitleBlockIndexService.ColumnWidth("a", new[] { new string('x', 50) }, 1.0, 0.0, 0.0, 0.0), 50.0));

  // ---------- Duong dan CSV ----------
  Check("duong dan: canh file DWG",
   TitleBlockIndexService.DefaultCsvPath(@"D:\Cong trinh\Buoi 2\banve.dwg")
    == Path.Combine(@"D:\Cong trinh\Buoi 2", "banve" + TitleBlockIndexService.DefaultFileSuffix));
  Check("duong dan: duoi file dung quy uoc", TitleBlockIndexService.DefaultCsvPath("x.dwg").EndsWith("-danhmuc.csv"));
  string unsaved = TitleBlockIndexService.DefaultCsvPath("");
  Check("duong dan: ban ve chua luu -> thu muc Documents",
   unsaved.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)) && !unsaved.Contains("Drawing1"));
  Check("duong dan: Drawing1 cung coi la chua luu",
   TitleBlockIndexService.DefaultCsvPath(@"C:\Temp\Drawing1.dwg").IndexOf("Drawing1", StringComparison.Ordinal) < 0);
  Check("ten file goi y: lay tu duong dan",
   TitleBlockIndexService.SuggestedFileName(@"D:\A\banve.dwg") == "banve-danhmuc.csv");

  // ---------- Ghi file CSV thuc su ----------
  string dir = Path.Combine(Path.GetTempPath(), "TGIRR_DANHMUC_" + Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try {
   string path = Path.Combine(dir, "nhat-ky", "danhmuc.csv");
   TitleBlockIndexBuilder.WriteCsv(path, table);
   Check("ghi file: tu tao thu muc", File.Exists(path));
   byte[] onDisk = File.ReadAllBytes(path);
   Check("ghi file: 3 byte BOM dau", onDisk[0] == 0xEF && onDisk[1] == 0xBB && onDisk[2] == 0xBF);
   string text = File.ReadAllText(path, Encoding.UTF8);
   Check("ghi file: doc lai dung tieng Viet (co dau)", text.Contains("Mat bang") && (text.Length == 0 || text[0] != '\uFEFF'));
   Check("ghi file: noi dung = CSV sinh ra", text.Replace("\r\n", "\n") == csv.Replace("\r\n", "\n"));
  } finally {
   try { Directory.Delete(dir, true); } catch (Exception) { }
  }

  Console.WriteLine();
  Console.WriteLine("TitleBlockIndex.Regression: " + passed + " tests passed.");
 }

 /// <summary>Tieu de cot "So ban ve" lay tu TitleBlockFields (khong hard-code nhan).</summary>
 static string TitleBlockServiceDrawingNo() {
  TitleBlockField field = TitleBlockFields.Find(TitleBlockIndexService.DrawingNoKey);
  return field != null && !string.IsNullOrEmpty(field.Label) ? field.Label : TitleBlockIndexService.DrawingNoHeader;
 }
}
