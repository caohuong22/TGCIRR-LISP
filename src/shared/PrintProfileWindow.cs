using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Hop thoai IN THEO LAYOUT (TGIRRIN): bang moi dong la MOT layout voi cau hinh in (page setup)
 /// hien hanh, o chon profile in va form sua/luu profile.
 /// Chi dung WPF + System.* (khong API CAD) -> dung chung ca 3 host.
 /// </summary>
 internal sealed partial class PrintProfileWindow : Window {
  const string InlineProfileName = "Sửa trực tiếp";

  readonly List<PrintLayoutRow> rows = new List<PrintLayoutRow>();
  readonly List<PrintProfile> profiles = new List<PrintProfile>();
  readonly List<string> layoutNames = new List<string>();
  readonly string storePath;

  readonly DataGrid grid = new DataGrid();
  readonly ComboBox profileBox = new ComboBox();
  readonly ComboBox sourceLayoutBox = new ComboBox();
  readonly ComboBox rotationBox = new ComboBox();
  readonly ComboBox plotTypeBox = new ComboBox();
  readonly ComboBox unitsBox = new ComboBox();
  readonly CheckBox centerBox = new CheckBox();
  readonly TextBox nameBox = new TextBox();
  readonly TextBox deviceBox = new TextBox();
  readonly TextBox mediaBox = new TextBox();
  readonly TextBox paperBox = new TextBox();
  readonly TextBox ratioBox = new TextBox();
  readonly TextBox styleBox = new TextBox();
  readonly CheckBox standardScaleBox = new CheckBox();
  readonly TextBlock status = new TextBlock {
   FontSize = 11,
   Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
   TextWrapping = TextWrapping.Wrap,
   Margin = new Thickness(0, 8, 0, 0)
  };

  /// <summary>Danh sach profile sau khi nguoi dung sua (command ghi lai kho khi ProfilesSaved).</summary>
  public List<PrintProfile> Profiles { get; private set; }
  /// <summary>Kho profile da thay doi trong hop thoai -> command ghi file.</summary>
  public bool ProfilesSaved { get; private set; }
  /// <summary>Bam "Ap": dong hop thoai de command dat page setup.</summary>
  public bool ApplyRequested { get; private set; }
  /// <summary>Profile duoc chon de ap (ten, da luu trong kho).</summary>
  public string SelectedProfile { get; private set; }
  /// <summary>Cac layout duoc ap (ten layout).</summary>
  public List<string> TargetLayouts { get; private set; }
  /// <summary>true = ap cho TAT CA layout da tick / tat ca layout cua ban ve.</summary>
  public bool ApplyAll { get; private set; }

  /// <summary>Mot yeu cau sua truc tiep tren luoi: layout nao + profile da sua tu dong hien hanh.</summary>
  public sealed class LayoutEditRequest {
   public string LayoutName = "";
   public PrintProfile Profile;
   /// <summary>true khi nguoi dung sua chinh o "Vung in" (chi khi do moi dat lai PlotType/WindowArea).</summary>
   public bool PlotTypeEdited;
  }

  /// <summary>Ket qua ghi page setup cua mot sua truc tiep: Ok + dong da doc lai tu ban ve.</summary>
  public sealed class LayoutEditResult {
   public bool Ok;
   public string Message = "";
   /// <summary>Dong doc lai tu page setup sau khi ghi (null khi loi) — luoi hien thi dung du lieu that.</summary>
   public PrintLayoutRow Row;
  }

  /// <summary>Command gan khi mo hop thoai: ghi page setup cua MOT layout trong transaction rieng.</summary>
  public Func<LayoutEditRequest, LayoutEditResult> ApplyLayoutEdit { get; set; }

  /// <param name="rows">Cac dong layout + cau hinh in hien hanh (command da quet san).</param>
  /// <param name="profiles">Kho profile in dang dung (co the rong).</param>
  /// <param name="storePath">Duong dan file kho profile (chi de hien thi).</param>
  public PrintProfileWindow(List<PrintLayoutRow> rows, List<PrintProfile> profiles, string storePath) {
   if (rows != null) this.rows.AddRange(rows);
   if (profiles != null) this.profiles.AddRange(profiles);
   this.storePath = storePath ?? "";
   Profiles = this.profiles;
   TargetLayouts = new List<string>();
   SelectedProfile = "";
   foreach (PrintLayoutRow row in this.rows) layoutNames.Add(row.LayoutName ?? "");

   Title = "TGIRR - In theo Layout (profile in)";
   Width = 1060;
   Height = 720;
   MinWidth = 860;
   MinHeight = 560;
   WindowStartupLocation = WindowStartupLocation.CenterScreen;
   PaletteTheme.ApplyDialogTheme(this);

   var root = new Grid { Margin = new Thickness(16) };
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   Content = new Border { Background = PaletteTheme.Brush(PaletteTheme.CardBg), Child = root };

   root.Children.Add(BuildHeader());

   var gridBox = new GroupBox {
    Header = new TextBlock { Text = "Layout của bản vẽ và page setup hiện hành", Foreground = PaletteTheme.Brush(PaletteTheme.Cyan), FontSize = 11.5 },
    Padding = new Thickness(8, 4, 8, 6),
    Content = BuildGrid()
   };
   Grid.SetRow(gridBox, 1);
   root.Children.Add(gridBox);

   var actionRow = BuildActionRow();
   Grid.SetRow(actionRow, 2);
   root.Children.Add(actionRow);

   var editorBox = new GroupBox {
    Header = new TextBlock { Text = "Profile in (lưu ở " + this.storePath + ")", Foreground = PaletteTheme.Brush(PaletteTheme.Cyan), FontSize = 11.5 },
    Padding = new Thickness(8, 4, 8, 6),
    Content = BuildEditor()
   };
   Grid.SetRow(editorBox, 3);
   root.Children.Add(editorBox);

   var bottom = new StackPanel();
   bottom.Children.Add(BuildBottomRow());
   bottom.Children.Add(status);
   Grid.SetRow(bottom, 4);
   root.Children.Add(bottom);

   RefreshProfileBoxes();
   SelectProfile(this.profiles.Count > 0 ? this.profiles[0].Name : "");
   UpdateStatus();
  }

  FrameworkElement BuildHeader() {
   var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
   panel.Children.Add(PaletteTheme.MakeTitle("IN THEO LAYOUT — BẢNG QUẢN LÝ PROFILE IN"));
   panel.Children.Add(PaletteTheme.MakeSubtitle(
    "Mỗi dòng là một layout: bảng đọc page setup đang dùng (máy in, khổ giấy, vùng in, tỷ lệ,"
     + " xoay, kiểu in theo màu). Chọn profile in rồi áp cho dòng đang chọn hoặc cho tất cả layout."
     + " Lệnh chỉ ĐẶT page setup, KHÔNG in và KHÔNG đụng nhiều bản vẽ.",
    new Thickness(0)));
   return panel;
  }

  FrameworkElement BuildActionRow() {
   var panel = new Grid { Margin = new Thickness(0, 10, 0, 10) };
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

   panel.Children.Add(Label("Profile in:", 0, 0));
   foreach (PrintProfile profile in profiles) profileBox.Items.Add(BoxText(profile));
   profileBox.FontSize = 12;
   profileBox.Margin = new Thickness(0, 0, 10, 0);
   StyleBox(profileBox);
   profileBox.SelectionChanged += delegate {
    PrintProfile profile = CurrentProfile();
    if (profile != null) FillEditor(profile);
    UpdateStatus();
   };
   Grid.SetColumn(profileBox, 1);
   panel.Children.Add(profileBox);

   var buttons = new StackPanel { Orientation = Orientation.Horizontal };
   var applySelected = Button("Áp cho dòng chọn", false);
   applySelected.Click += delegate { RequestApply(false); };
   var applyAll = Button("Áp cho TẤT CẢ layout", true);
   applyAll.Click += delegate { RequestApply(true); };
   buttons.Children.Add(applySelected);
   buttons.Children.Add(applyAll);
   Grid.SetColumn(buttons, 2);
   panel.Children.Add(buttons);
   return panel;
  }

  FrameworkElement BuildBottomRow() {
   var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
   var reload = Button("Tải lại kho profile", false);
   reload.Click += delegate { ReloadStore(); };
   var close = Button("Đóng", false);
   close.Click += delegate { DialogResult = false; Close(); };
   panel.Children.Add(reload);
   panel.Children.Add(close);
   return panel;
  }

  /// <summary>Ap profile cho dong dang chon (false) hoac tat ca layout (true).</summary>
  void RequestApply(bool all) {
   PrintProfile profile = CurrentProfile();
   if (profile == null) {
    SetStatus("Chưa chọn profile in: chọn một profile trong danh sách (hoặc tạo mới ở phần dưới).");
    return;
   }
   string problem = PrintProfileService.FirstMessage(profile);
   if (problem.Length > 0) {
    SetStatus("Profile \"" + profile.Name + "\" chưa dùng được: " + problem);
    return;
   }
   var targets = new List<string>();
   if (all) {
    foreach (string name in layoutNames) if (!PrintProfileService.IsBlank(name)) targets.Add(name);
   } else {
    foreach (object item in grid.SelectedItems) {
     var rowItem = item as PrintRowItem;
     if (rowItem != null) targets.Add(rowItem.Name);
    }
    if (targets.Count == 0 && layoutNames.Count > 0) targets.Add(layoutNames[0]);
   }
   if (targets.Count == 0) {
    SetStatus("Bản vẽ chưa có layout nào để áp profile.");
    return;
   }
   SelectedProfile = profile.Name;
   TargetLayouts = targets;
   ApplyAll = all;
   ApplyRequested = true;
   DialogResult = true;
   Close();
  }

  void UpdateStatus() {
   var missing = new List<string>();
   int unreadable = 0;
   foreach (PrintLayoutRow row in rows) {
    if (!PrintProfileService.IsBlank(row.SetupError)) unreadable++;
    else if (!row.HasSetup) missing.Add(PrintProfileService.LayoutLabel(row.LayoutName));
   }
   string text = rows.Count.ToString(CultureInfo.InvariantCulture) + " layout; "
    + profiles.Count.ToString(CultureInfo.InvariantCulture) + " profile in sẵn có.";
   if (missing.Count > 0) {
    text += " " + missing.Count.ToString(CultureInfo.InvariantCulture) + " layout chưa cài page setup: "
     + JoinNames(missing) + ".";
   }
   if (unreadable > 0) {
    text += " " + unreadable.ToString(CultureInfo.InvariantCulture)
     + " layout không đọc được page setup (host không cho đọc đối tượng Layout).";
   }
   PrintProfile profile = CurrentProfile();
   if (profile != null) {
    string problem = PrintProfileService.FirstMessage(profile);
    text += problem.Length > 0 ? " Profile đang chọn: " + problem : "";
   }
   SetStatus(text);
  }

  void SetStatus(string text) { status.Text = text ?? ""; }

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

  static TextBlock Label(string text, int column, int row) {
   var block = new TextBlock {
    Text = text,
    FontSize = 11.5,
    Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
    VerticalAlignment = VerticalAlignment.Center,
    Margin = new Thickness(0, 4, 6, 4)
   };
   Grid.SetColumn(block, column);
   Grid.SetRow(block, row);
   return block;
  }

  static void StyleBox(Control control) {
   control.Background = PaletteTheme.Brush(PaletteTheme.BoxBg);
   control.Foreground = PaletteTheme.Brush(PaletteTheme.MainText);
   control.BorderBrush = PaletteTheme.Brush(PaletteTheme.BoxBorder);
   control.BorderThickness = new Thickness(1);
   control.Margin = new Thickness(0, 3, 10, 3);
   var text = control as TextBox;
   if (text != null) {
    text.Padding = new Thickness(4, 2, 4, 2);
    text.CaretBrush = PaletteTheme.Brush(PaletteTheme.MainText);
   }
  }

  static Button Button(string text, bool accent) {
   var b = PaletteTheme.MakeButton(text, accent);
   b.MinWidth = 92;
   return b;
  }

  /// <summary>Mot dong tren luoi: phai PUBLIC de WPF Binding phan chieu duoc.</summary>
  public sealed class PrintRowItem : INotifyPropertyChanged {
   internal PrintLayoutRow Row;
   internal PrintRowItem(PrintLayoutRow row) { Row = row; }

   public event PropertyChangedEventHandler PropertyChanged;

   internal void RaiseChanged() {
    PropertyChangedEventHandler handler = PropertyChanged;
    if (handler == null) return;
    string[] names = { "LayoutName", "StatusDisplay", "Device", "MediaText", "PlotTypeText", "ScaleText", "RotationText", "StyleText" };
    foreach (string name in names) handler(this, new PropertyChangedEventArgs(name));
   }
   internal string Name { get { return Row != null ? Row.LayoutName ?? "" : ""; } }
   public string LayoutName { get { return PrintProfileService.LayoutLabel(Name); } }
   public string StatusDisplay { get { return Row != null ? Row.StatusText() : ""; } }
   public string Device {
    get { return Row != null ? Row.Device ?? "" : ""; }
    set { if (Row != null) Row.Device = value ?? ""; }
   }
   public string MediaText {
    get { return Row != null ? Row.MediaText() : ""; }
    set {
     if (Row == null || IsPlaceholder(value)) return;
     Row.Media = (value ?? "").Trim();
    }
   }
   public string PlotTypeText {
    get { return Row != null ? PrintProfileService.PlotTypeLabel(Row.PlotType) : ""; }
    set {
     PrintPlotType type;
     if (Row != null && TryParsePlotType(value, out type)) Row.PlotType = type;
    }
   }
   public string ScaleText {
    get { return Row != null ? Row.ScaleText() : ""; }
    set {
     double scale;
     if (Row == null || !PrintProfileService.TryParseRatio(value, out scale) || scale <= 0.0) return;
     Row.StdScale = scale;
     Row.UseStandardScale = PrintProfileService.StdScaleTypeOf(scale) >= 0;
    }
   }
   public string RotationText {
    get { return Row != null ? Row.PlotRotationDeg.ToString(CultureInfo.InvariantCulture) + "°" : ""; }
    set {
     int deg;
     if (Row != null && TryParseRotation(value, out deg)) Row.PlotRotationDeg = deg;
    }
   }
   public string StyleText {
    get { return Row != null ? Row.StyleText() : ""; }
    set {
     if (Row == null) return;
     Row.StyleSheet = IsPlaceholder(value) ? "" : (value ?? "").Trim();
    }
   }
  }
 }
}
