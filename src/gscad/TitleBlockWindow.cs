using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Hop thoai nhap thong tin du an / ban ve cho khung ten (TENBV).
 /// Luu y: chi dung WPF + System.*, khong dung API CAD -> dung chung cho ca 3 host.
 /// </summary>
 internal sealed class TitleBlockWindow : Window {
  static readonly Color PanelBg = Color.FromRgb(30, 41, 54);
  static readonly Color TextMain = Color.FromRgb(232, 240, 248);
  static readonly Color TextDim = Color.FromRgb(178, 194, 210);
  static readonly Color AccentCyan = Color.FromRgb(86, 190, 232);
  static readonly Color BoxBg = Color.FromRgb(22, 30, 41);
  static readonly Color BoxBorder = Color.FromRgb(96, 118, 145);

  readonly Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>(StringComparer.OrdinalIgnoreCase);
  readonly ComboBox paper = new ComboBox();
  readonly TextBlock status = new TextBlock {
   FontSize = 11,
   Foreground = Fill(TextDim),
   TextWrapping = TextWrapping.Wrap,
   Margin = new Thickness(0, 8, 0, 0)
  };
  readonly TitleBlockProfile source;
  string mapHint = "";

  /// <summary>Thong tin nguoi dung vua nhap (sau khi bam Ap dung / Hieu chinh).</summary>
  public TitleBlockProfile Profile { get { return Collect(); } }
  /// <summary>Bam "Hieu chinh vi tri": dong hop thoai va chay hieu chinh o chu.</summary>
  public bool Calibrate { get; private set; }

  public TitleBlockWindow(TitleBlockProfile profile) : this(profile, "") { }

  /// <summary>mapHint: dong thong tin lấy từ TitleBlockCommands (layout hiện hành đã/chưa hiệu chỉnh).</summary>
  public TitleBlockWindow(TitleBlockProfile profile, string mapHint) {
   this.mapHint = mapHint ?? "";
   source = profile != null ? profile.Clone() : new TitleBlockProfile();
   Title = "TGIRR — Thông tin dự án / bản vẽ";
   Width = 780;
   SizeToContent = SizeToContent.Height;
   MaxHeight = 780;
   ResizeMode = ResizeMode.NoResize;
   WindowStartupLocation = WindowStartupLocation.CenterScreen;
   Background = Fill(PanelBg);
   Foreground = Fill(TextMain);
   FontFamily = new FontFamily("Segoe UI");

   var root = new StackPanel { Margin = new Thickness(16) };
   Content = new Border {
    Background = Fill(PanelBg),
    Child = new ScrollViewer {
     Background = Fill(PanelBg),
     Content = root,
     VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
     HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
     MaxHeight = 720
    }
   };

   root.Children.Add(new TextBlock {
    Text = "THÔNG TIN DỰ ÁN / BẢN VẼ",
    FontSize = 14,
    FontWeight = FontWeights.SemiBold,
    Foreground = Fill(AccentCyan),
    Margin = new Thickness(0, 0, 0, 4)
   });
   root.Children.Add(new TextBlock {
    Text = "Điền thông tin rồi bấm Áp dụng để điền vào khung tên. Bản đồ vị trí ô được lưu "
     + "riêng cho từng Layout: mỗi Layout cần bấm \"Hiệu chỉnh vị trí\" (hoặc gõ TENBVCAL) "
     + "một lần — chọn khung tên, khoanh vùng khung tên rồi click vị trí từng ô; sau mỗi ô "
     + "click thêm cạnh phải của ô để chuỗi dài tự xuống dòng (Enter/Esc = không giới hạn).",
    FontSize = 11,
    Foreground = Fill(TextDim),
    TextWrapping = TextWrapping.Wrap,
    Margin = new Thickness(0, 0, 0, 10)
   });
   if (!string.IsNullOrEmpty(mapHint)) {
    root.Children.Add(new TextBlock {
     Text = mapHint,
     FontSize = 11,
     Foreground = Fill(AccentCyan),
     TextWrapping = TextWrapping.Wrap,
     Margin = new Thickness(0, 0, 0, 10)
    });
   }

   var columns = new Grid();
   columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
   columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
   columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
   var left = new StackPanel();
   var right = new StackPanel();
   Grid.SetColumn(left, 0);
   Grid.SetColumn(right, 2);
   columns.Children.Add(left);
   columns.Children.Add(right);
   root.Children.Add(columns);

   int index = 0;
   foreach (TitleBlockField field in TitleBlockFields.All) {
    if (field.IsPaperSize) continue;
    AddField(index < 9 ? left : right, field);
    index++;
   }

   var paperRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
   paperRow.Children.Add(new TextBlock {
    Text = "Khổ giấy:",
    Width = 120,
    FontSize = 12,
    VerticalAlignment = VerticalAlignment.Center,
    Foreground = Fill(TextDim)
   });
   foreach (string size in TitleBlockFields.Papers) paper.Items.Add(size);
   paper.SelectedItem = Array.IndexOf(TitleBlockFields.Papers, (source.Paper ?? "A3").ToUpperInvariant()) >= 0
    ? source.Paper.ToUpperInvariant() : "A3";
   paper.Width = 110;
   paper.FontSize = 12;
   paper.Background = Fill(BoxBg);
   paper.Foreground = Fill(TextMain);
   paper.BorderBrush = Fill(BoxBorder);
   paperRow.Children.Add(paper);
   paperRow.Children.Add(new TextBlock {
    Text = "  (KHO dùng khổ này làm mặc định)",
    FontSize = 11,
    Foreground = Fill(TextDim),
    VerticalAlignment = VerticalAlignment.Center
   });
   root.Children.Add(paperRow);

   var buttons = new StackPanel {
    Orientation = Orientation.Horizontal,
    HorizontalAlignment = HorizontalAlignment.Right,
    Margin = new Thickness(0, 14, 0, 0)
   };
   var import = Button("Nhập hồ sơ…", false);
   import.Click += (s, e) => Import();
   var export = Button("Xuất hồ sơ…", false);
   export.Click += (s, e) => Export();
   var calibrate = Button("Hiệu chỉnh vị trí", false);
   calibrate.Click += (s, e) => { Calibrate = true; DialogResult = true; Close(); };
   var apply = Button("Áp dụng", true);
   apply.Click += (s, e) => { DialogResult = true; Close(); };
   var close = Button("Đóng", false);
   close.Click += (s, e) => { DialogResult = false; Close(); };
   buttons.Children.Add(import);
   buttons.Children.Add(export);
   buttons.Children.Add(calibrate);
   buttons.Children.Add(apply);
   buttons.Children.Add(close);
   root.Children.Add(buttons);

   root.Children.Add(status);
   Loaded += (s, e) => apply.Focus();
  }

  void AddField(Panel parent, TitleBlockField field) {
   parent.Children.Add(new TextBlock {
    Text = field.Label,
    FontSize = 10.5,
    Foreground = Fill(TextDim),
    Margin = new Thickness(0, 6, 0, 2)
   });
   var box = new TextBox {
    Text = source.Get(field.Key),
    FontSize = 12,
    Padding = new Thickness(4, 3, 4, 3),
    Background = Fill(BoxBg),
    Foreground = Fill(TextMain),
    BorderBrush = Fill(BoxBorder),
    BorderThickness = new Thickness(1),
    CaretBrush = Fill(TextMain)
   };
   boxes[field.Key] = box;
   parent.Children.Add(box);
  }

  TitleBlockProfile Collect() {
   var profile = new TitleBlockProfile { Paper = paper.SelectedItem as string ?? "A3" };
   foreach (var pair in boxes) profile.Set(pair.Key, pair.Value.Text);
   return profile;
  }

  void Import() {
   var dialog = new Microsoft.Win32.OpenFileDialog {
    Title = "Nhập hồ sơ dự án",
    Filter = "Hồ sơ TGIRR (*.txt)|*.txt|Tất cả (*.*)|*.*"
   };
   if (dialog.ShowDialog(this) != true) return;
   var loaded = TitleBlockProfile.Load(dialog.FileName);
   foreach (var pair in boxes) pair.Value.Text = loaded.Get(pair.Key);
   paper.SelectedItem = loaded.Paper;
   status.Text = "Đã nhập: " + dialog.FileName;
  }

  void Export() {
   var dialog = new Microsoft.Win32.SaveFileDialog {
    Title = "Xuất hồ sơ dự án",
    Filter = "Hồ sơ TGIRR (*.txt)|*.txt",
    FileName = TitleBlockStore.SafeName(Collect().Get("DU_AN")) + ".txt"
   };
   if (dialog.ShowDialog(this) != true) return;
   Collect().Save(dialog.FileName);
   status.Text = "Đã xuất: " + dialog.FileName;
  }

  static SolidColorBrush Fill(Color c) {
   var b = new SolidColorBrush(c);
   b.Freeze();
   return b;
  }

  static Button Button(string text, bool accent) {
   return new Button {
    Content = text,
    MinWidth = 96,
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
