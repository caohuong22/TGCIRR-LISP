using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Hop thoai DANH MUC BAN VE (TGIRRDANHMUC): xem truoc bang trich tu khung ten cua MOI layout,
 /// chon cot can dua vao, chon layout dich de chen bang AcDbTable, chon noi luu CSV.
 /// Chi dung WPF + System.* (khong API CAD) -> dung chung ca 3 host (port nguyen van).
 /// </summary>
 internal sealed class TitleBlockIndexWindow : Window {
  static readonly Color PanelBg = Color.FromRgb(30, 41, 54);
  static readonly Color TextMain = Color.FromRgb(232, 240, 248);
  static readonly Color TextDim = Color.FromRgb(178, 194, 210);
  static readonly Color AccentCyan = Color.FromRgb(86, 190, 232);
  static readonly Color BoxBg = Color.FromRgb(22, 30, 41);
  static readonly Color BoxBorder = Color.FromRgb(96, 118, 145);
  static readonly Color GridLines = Color.FromRgb(52, 66, 86);

  const double DefaultTextHeightMm = 2.5;

  readonly List<TitleBlockIndexColumn> columns = new List<TitleBlockIndexColumn>();
  readonly List<CheckBox> columnBoxes = new List<CheckBox>();
  readonly DataGrid grid = new DataGrid();
  readonly ComboBox layoutBox = new ComboBox();
  readonly TextBox targetBox = new TextBox();
  readonly TextBox csvBox = new TextBox();
  readonly TextBox heightBox = new TextBox();
  readonly TextBlock status = new TextBlock {
   FontSize = 11,
   Foreground = Fill(TextDim),
   TextWrapping = TextWrapping.Wrap,
   Margin = new Thickness(0, 8, 0, 0)
  };
  readonly string suggestedCsv;

  /// <summary>Du lieu goc: moi dong la mot layout voi day du truong khung ten.</summary>
  public List<TitleBlockIndexRecord> Records { get; private set; }
  /// <summary>Cac cot duoc chon dua vao bang/CSV (theo thu tu chuan cua TitleBlockFields).</summary>
  public List<string> SelectedKeys { get; private set; }
  /// <summary>Layout dich de chen bang (ten layout, da chon trong danh sach hoac go tay).</summary>
  public string TargetLayout { get; private set; }
  /// <summary>Noi luu CSV.</summary>
  public string CsvPath { get; private set; }
  /// <summary>Chieu cao chu (mm giay), do nguoi dung chinh trong hop thoai.</summary>
  public double TextHeightMm { get; private set; }
  /// <summary>Bam "Chen bang": dong hop thoai de ve pick diem dat bang.</summary>
  public bool InsertTable { get; private set; }
  /// <summary>Bam "Xuat CSV": dong hop thoai de command ghi file.</summary>
  public bool ExportCsv { get; private set; }

  /// <param name="records">Cac dong danh muc (day du truong), da xep hang san theo layout.</param>
  /// <param name="selectedKeys">Cot dang chon (thuong tu lan chay truoc hoac DefaultKeys).</param>
  /// <param name="layoutNames">Danh sach ten layout de chon layout dich.</param>
  /// <param name="currentLayout">Layout hien hanh (mac dinh cua layout dich).</param>
  /// <param name="dwgPath">Duong dan file DWG (de goi y ten file CSV).</param>
  public TitleBlockIndexWindow(List<TitleBlockIndexRecord> records, IEnumerable<string> selectedKeys,
   IEnumerable<string> layoutNames, string currentLayout, string dwgPath) {
   Records = records != null ? records : new List<TitleBlockIndexRecord>();
   suggestedCsv = TitleBlockIndexService.DefaultCsvPath(dwgPath);
   CsvPath = suggestedCsv;
   TextHeightMm = DefaultTextHeightMm;
   TargetLayout = string.IsNullOrEmpty(currentLayout) ? "" : currentLayout;
   SelectedKeys = new List<string>();

   Title = "TGIRR - Danh muc ban ve theo Layout";
   Width = 980;
   Height = 700;
   MinWidth = 760;
   MinHeight = 520;
   WindowStartupLocation = WindowStartupLocation.CenterScreen;
   Background = Fill(PanelBg);
   Foreground = Fill(TextMain);
   FontFamily = new FontFamily("Segoe UI");

   var root = new Grid { Margin = new Thickness(16) };
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   Content = new Border { Background = Fill(PanelBg), Child = root };

   var title = new TextBlock {
    Text = "DANH MUC BAN VE THEO LAYOUT",
    FontSize = 14,
    FontWeight = FontWeights.SemiBold,
    Foreground = Fill(AccentCyan),
    Margin = new Thickness(0, 0, 0, 4)
   };
   var intro = new TextBlock {
    Text = "Doc thong tin khung ten (do TENBV ghi, XData TGIRR_TB) trong MOI layout roi lap danh muc. "
     + "Chon cot can dua vao, chon layout dich de chen bang AcDbTable; CSV mo duoc bang Excel (UTF-8 co BOM, phan cach \";\").",
    FontSize = 11,
    Foreground = Fill(TextDim),
    TextWrapping = TextWrapping.Wrap,
    Margin = new Thickness(0, 0, 0, 8)
   };
   var head = new StackPanel();
   head.Children.Add(title);
   head.Children.Add(intro);
   Grid.SetRow(head, 0);
   root.Children.Add(head);

   // ---- Chon cot -----------------------------------------------------------
   var columnPanel = new WrapPanel { Orientation = Orientation.Horizontal };
   var allKeys = new List<string>();
   foreach (string key in TitleBlockIndexService.Selection(selectedKeys, TitleBlockIndexService.DefaultKeys)) allKeys.Add(key);
   // Hien thi du moi truong de nguoi dung them cot ngoai mac dinh khi can.
   foreach (TitleBlockField field in TitleBlockFields.All) {
    if (allKeys.Contains(field.Key)) continue;
    allKeys.Add(field.Key);
   }
   var chosen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach (string key in TitleBlockIndexService.Selection(selectedKeys, TitleBlockIndexService.DefaultKeys)) chosen.Add(key);
   columns.Add(new TitleBlockIndexColumn(TitleBlockIndexBuilder.LayoutColumnKey, TitleBlockIndexBuilder.LayoutHeader));
   foreach (string key in allKeys) columns.Add(new TitleBlockIndexColumn(key, TitleBlockIndexService.HeaderOf(key)));

   foreach (TitleBlockIndexColumn column in columns) {
    var isLayout = string.Equals(column.Key, TitleBlockIndexBuilder.LayoutColumnKey, StringComparison.OrdinalIgnoreCase);
    var box = new CheckBox {
     Content = column.Header,
     IsChecked = isLayout || chosen.Contains(column.Key),
     IsEnabled = !isLayout,
     Foreground = Fill(TextMain),
     FontSize = 11,
     Margin = new Thickness(0, 2, 14, 2)
    };
    box.Checked += (s, e) => RefreshPreview();
    box.Unchecked += (s, e) => RefreshPreview();
    columnBoxes.Add(box);
    columnPanel.Children.Add(box);
   }
   var columnBox = new GroupBox {
    Header = new TextBlock { Text = "Cot dua vao danh muc", Foreground = Fill(AccentCyan), FontSize = 11.5 },
    Foreground = Fill(TextMain),
    BorderBrush = Fill(GridLines),
    Padding = new Thickness(8, 4, 8, 4),
    Content = columnPanel,
    Margin = new Thickness(0, 0, 0, 8)
   };
   Grid.SetRow(columnBox, 1);
   root.Children.Add(columnBox);

   // ---- Xem truoc ----------------------------------------------------------
   grid.AutoGenerateColumns = false;
   grid.IsReadOnly = true;
   grid.CanUserAddRows = false;
   grid.HeadersVisibility = DataGridHeadersVisibility.Column;
   grid.GridLinesVisibility = DataGridGridLinesVisibility.All;
   grid.Background = Fill(BoxBg);
   grid.Foreground = Fill(TextMain);
   grid.RowBackground = Fill(BoxBg);
   grid.AlternatingRowBackground = Fill(Color.FromRgb(27, 36, 48));
   grid.HorizontalGridLinesBrush = Fill(GridLines);
   grid.VerticalGridLinesBrush = Fill(GridLines);
   grid.FontSize = 11.5;
   grid.RowHeight = 20;
   Grid.SetRow(grid, 2);
   root.Children.Add(new Border {
    BorderBrush = Fill(GridLines),
    BorderThickness = new Thickness(1),
    Child = grid,
    Margin = new Thickness(0, 0, 0, 8)
   });

   // ---- Layout dich + dong dat bang ----
   var targetRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
   targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
   targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
   targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
   targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
   targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
   targetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
   targetRow.Children.Add(Label("Layout chen bang:", 0, 0));
   foreach (string name in layoutNames) layoutBox.Items.Add(name);
   layoutBox.SelectedItem = TargetLayout;
   if (layoutBox.SelectedItem == null && layoutBox.Items.Count > 0) layoutBox.SelectedIndex = 0;
   layoutBox.FontSize = 12;
   layoutBox.Margin = new Thickness(0, 0, 14, 0);
   StyleBox(layoutBox);
   Grid.SetColumn(layoutBox, 1);
   targetRow.Children.Add(layoutBox);
   targetRow.Children.Add(Label("hoac go ten:", 2, 0));
   targetBox.Text = TargetLayout;
   targetBox.FontSize = 12;
   targetBox.Width = 160;
   targetBox.Margin = new Thickness(0, 0, 14, 0);
   StyleBox(targetBox);
   Grid.SetColumn(targetBox, 3);
   targetRow.Children.Add(targetBox);
   targetRow.Children.Add(Label("Chieu cao chu (mm):", 4, 0));
   heightBox.Text = TextHeightMm.ToString("0.##", CultureInfo.InvariantCulture);
   heightBox.FontSize = 12;
   heightBox.Width = 70;
   StyleBox(heightBox);
   Grid.SetColumn(heightBox, 5);
   targetRow.Children.Add(heightBox);
   layoutBox.SelectionChanged += (s, e) => {
    string picked = layoutBox.SelectedItem as string;
    if (!string.IsNullOrEmpty(picked)) targetBox.Text = picked;
   };
   Grid.SetRow(targetRow, 3);
   root.Children.Add(targetRow);

   // ---- Duong dan CSV ----
   var csvRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
   csvRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
   csvRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
   csvRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
   csvRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
   csvRow.Children.Add(Label("File CSV:", 0, 0));
   csvBox.Text = CsvPath;
   csvBox.FontSize = 12;
   csvBox.Margin = new Thickness(0, 0, 8, 0);
   csvBox.MinWidth = 320;
   StyleBox(csvBox);
   Grid.SetColumn(csvBox, 1);
   csvRow.Children.Add(csvBox);
   var browse = Button("Chon noi luu...", false);
   browse.Click += (s, e) => BrowseCsv();
   Grid.SetColumn(browse, 2);
   csvRow.Children.Add(browse);
   var reset = Button("Mac dinh", false);
   reset.Margin = new Thickness(0, 0, 0, 0);
   reset.Click += (s, e) => {
    CsvPath = suggestedCsv;
    csvBox.Text = suggestedCsv;
   };
   Grid.SetColumn(reset, 3);
   csvRow.Children.Add(reset);
   Grid.SetRow(csvRow, 4);
   root.Children.Add(csvRow);

   // ---- Nut ----
   var buttons = new StackPanel {
    Orientation = Orientation.Horizontal,
    HorizontalAlignment = HorizontalAlignment.Right
   };
   var insert = Button("Chen bang vao layout", true);
   insert.Click += (s, e) => Finish(true);
   var export = Button("Xuat CSV", false);
   export.Click += (s, e) => { InsertTable = false; ExportCsv = true; Finish(false); };
   var both = Button("Chen bang + Xuat CSV", false);
   both.Click += (s, e) => { InsertTable = true; ExportCsv = true; Finish(false); };
   var close = Button("Dong", false);
   close.Click += (s, e) => { DialogResult = false; Close(); };
   buttons.Children.Add(both);
   buttons.Children.Add(export);
   buttons.Children.Add(insert);
   buttons.Children.Add(close);
   var bottom = new StackPanel();
   bottom.Children.Add(buttons);
   bottom.Children.Add(status);
   Grid.SetRow(bottom, 5);
   root.Children.Add(bottom);

   RefreshPreview();
   Loaded += (s, e) => insert.Focus();
  }

  /// <summary>Cot dang duoc tich (Key truong khung ten, khong gom "Layout").</summary>
  List<string> CheckedKeys() {
   var keys = new List<string>();
   for (int i = 0; i < columns.Count; i++) {
    if (!columnBoxes[i].IsChecked.HasValue || !columnBoxes[i].IsChecked.Value) continue;
    if (string.Equals(columns[i].Key, TitleBlockIndexBuilder.LayoutColumnKey, StringComparison.OrdinalIgnoreCase)) continue;
    keys.Add(columns[i].Key);
   }
   return keys;
  }

  /// <summary>Doi dong xem truoc theo cot dang tich (khong sinh CSV, khong luu cai dat).</summary>
  void RefreshPreview() {
   var keys = CheckedKeys();
   var options = new TitleBlockIndexBuilder.Options { Keys = keys.ToArray() };
   if (keys.Count == 0) {
    grid.ItemsSource = new List<object>();
    status.Text = "Chua chon cot nao - hay tich it nhat 1 cot.";
    return;
   }
   TitleBlockIndexTable table = TitleBlockIndexBuilder.BuildTable(Records, options);
   grid.Columns.Clear();
   for (int c = 0; c < table.Headers.Length; c++) {
    var binding = new System.Windows.Data.Binding("[" + c.ToString(CultureInfo.InvariantCulture) + "]");
    var column = new DataGridTextColumn {
     Header = table.Headers[c],
     Binding = binding,
     Width = new DataGridLength(table.ColumnWidths[c] * 5.2),
     IsReadOnly = true
    };
    grid.Columns.Add(column);
   }
   var items = new List<string[]>();
   foreach (string[] row in table.Rows) items.Add(row);
   grid.ItemsSource = items;

   var missing = new List<string>();
   foreach (TitleBlockIndexRecord record in Records) {
    bool empty = true;
    foreach (string key in keys) if (record.Get(key).Trim().Length > 0) empty = false;
    if (empty) missing.Add(record.LayoutName);
   }
   status.Text = TitleBlockIndexService.Summary(table.RowCount, Records.Count) + "."
    + (missing.Count == 0 ? "" : " " + missing.Count.ToString(CultureInfo.InvariantCulture)
     + " layout chua co thong tin khung ten (se de trong o): " + JoinNames(missing));
  }

  static string JoinNames(List<string> names) {
   string text = "";
   int limit = names.Count > 4 ? 4 : names.Count;
   for (int i = 0; i < limit; i++) {
    if (text.Length > 0) text += ", ";
    text += "\"" + names[i] + "\"";
   }
   if (names.Count > limit) text += ", ...";
   return text;
  }

  void BrowseCsv() {
   var dialog = new Microsoft.Win32.SaveFileDialog {
    Title = "Luu danh muc ban ve",
    Filter = "CSV (mo duoc bang Excel) (*.csv)|*.csv|Tat ca (*.*)|*.*",
    FileName = string.IsNullOrEmpty(csvBox.Text) ? "danh-muc-ban-ve.csv" : System.IO.Path.GetFileName(csvBox.Text),
    InitialDirectory = Directory.Exists(Path.GetDirectoryName(csvBox.Text) ?? "")
     ? Path.GetDirectoryName(csvBox.Text) : null
   };
   if (dialog.ShowDialog(this) == true) csvBox.Text = dialog.FileName;
  }

  /// <summary>Chuan hoa danh sach cot theo thu tu chuan + bo Key khong hop le.</summary>
  List<string> NormalizeKeys(List<string> keys) {
   return new List<string>(TitleBlockIndexService.Selection(keys, TitleBlockIndexService.DefaultKeys));
  }

  void Finish(bool insertFirst) {
   var keys = NormalizeKeys(CheckedKeys());
   if (keys.Count == 0) {
    status.Text = "Chua chon cot nao - hay tich it nhat 1 cot truoc khi xuat.";
    return;
   }
   SelectedKeys = keys;
   string target = (targetBox.Text ?? "").Trim();
   if (target.Length == 0) target = layoutBox.SelectedItem as string ?? TargetLayout;
   TargetLayout = target ?? "";
   CsvPath = (csvBox.Text ?? "").Trim();
   double height = TextHeightMm;
   if (double.TryParse((heightBox.Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out height)) {
    if (height < 0.5) height = 0.5;
    if (height > 20.0) height = 20.0;
    TextHeightMm = height;
   }
   if (insertFirst) {
    if (TargetLayout.Length == 0) {
     status.Text = "Chua chon layout dich: hay chon layout trong danh sach hoac go ten layout.";
     return;
    }
    InsertTable = true;
    ExportCsv = false;
   } else if (!InsertTable && !ExportCsv) {
    // Nut nao cung phai co viec de lam: khong dong hop thoai ma khong lam gi.
    status.Text = "Chua chon thao tac nao (chen bang vao layout / xuat CSV).";
    return;
   }
   if (ExportCsv && CsvPath.Length == 0) {
    status.Text = "Chua co duong dan CSV: bam \"Chon noi luu...\" hoac \"Mac dinh\" de chon lai.";
    return;
   }
   DialogResult = true;
   Close();
  }

  static TextBlock Label(string text, int column, int row) {
   var block = new TextBlock {
    Text = text,
    FontSize = 11.5,
    Foreground = Fill(TextDim),
    VerticalAlignment = VerticalAlignment.Center,
    Margin = new Thickness(0, 0, 6, 0)
   };
   Grid.SetColumn(block, column);
   Grid.SetRow(block, row);
   return block;
  }

  static void StyleBox(Control control) {
   control.Background = Fill(BoxBg);
   control.Foreground = Fill(TextMain);
   control.BorderBrush = Fill(BoxBorder);
   control.BorderThickness = new Thickness(1);
   if (control is TextBox) ((TextBox)control).Padding = new Thickness(4, 2, 4, 2);
   if (control is TextBox) ((TextBox)control).CaretBrush = Fill(TextMain);
  }

  static SolidColorBrush Fill(Color c) {
   var b = new SolidColorBrush(c);
   b.Freeze();
   return b;
  }

  static Button Button(string text, bool accent) {
   return new Button {
    Content = text,
    MinWidth = 92,
    Padding = new Thickness(10, 5, 10, 5),
    Margin = new Thickness(0, 0, 8, 0),
    FontSize = 12,
    Background = Fill(accent ? AccentCyan : Color.FromRgb(52, 66, 86)),
    Foreground = Fill(accent ? Color.FromRgb(15, 23, 42) : Colors.White),
    BorderThickness = new Thickness(0),
    Cursor = System.Windows.Input.Cursors.Hand,
    FontWeight = accent ? FontWeights.SemiBold : FontWeights.Normal
   };
  }
 }
}
