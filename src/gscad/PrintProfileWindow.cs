using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Tgirrr.CadLisp;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Hop thoai IN THEO LAYOUT (TGIRRIN): bang moi dong la MOT layout voi cau hinh in (page setup)
 /// hien hanh, cot "Profile in" de chon profile da luu; nut ap cho dong dang chon / tat ca layout;
 /// form sua profile va "Luu tu layout" (lay cau hinh 1 layout thanh profile moi).
 /// Chi dung WPF + System.* (khong API CAD) -> dung chung ca 3 host (port nguyen van).
 /// Kieu chu giong TitleBlockIndexWindow: chuoi duoi bang plain ASCII khong dau lay tu catalog,
 /// chuoi day du tieng Viet co dau nam trong ResourceDictionary (embedding).
 /// </summary>
 internal sealed class PrintProfileWindow : Window {
  static readonly Color PanelBg = Color.FromRgb(30, 41, 54);
  static readonly Color TextMain = Color.FromRgb(232, 240, 248);
  static readonly Color TextDim = Color.FromRgb(178, 194, 210);
  static readonly Color AccentCyan = Color.FromRgb(86, 190, 232);
  static readonly Color BoxBg = Color.FromRgb(22, 30, 41);
  static readonly Color BoxBorder = Color.FromRgb(96, 118, 145);
  static readonly Color GridLines = Color.FromRgb(52, 66, 86);
  // Hai mau dan xuat cho phan "chrome" cua dieu khien (tieu de cot + dong dang chon): theme he dieu
  // hanh to mau xanh duong + chu trang de len chu cua bang, nen phai tu dat mau de doc duoc.
  static readonly Color HeaderBg = Color.FromRgb(38, 50, 66);
  static readonly Color SelectionBg = Color.FromRgb(38, 79, 120);

  const string FontUi = "Segoe UI";

  readonly List<PrintLayoutRow> rows = new List<PrintLayoutRow>();
  readonly List<PrintProfile> profiles = new List<PrintProfile>();
  readonly List<string> layoutNames = new List<string>();
  readonly string storePath;

  readonly DataGrid grid = new DataGrid();
  readonly ComboBox profileColumnBox = new ComboBox();
  readonly ComboBox profileBox = new ComboBox();
  readonly ComboBox sourceLayoutBox = new ComboBox();
  readonly ComboBox rotationBox = new ComboBox();
  readonly ComboBox plotTypeBox = new ComboBox();
  readonly ComboBox unitsBox = new ComboBox();
  readonly TextBox nameBox = new TextBox();
  readonly TextBox deviceBox = new TextBox();
  readonly TextBox mediaBox = new TextBox();
  readonly TextBox paperBox = new TextBox();
  readonly TextBox ratioBox = new TextBox();
  readonly TextBox styleBox = new TextBox();
  readonly CheckBox standardScaleBox = new CheckBox();
  readonly TextBlock status = new TextBlock {
   FontSize = 11,
   Foreground = Fill(TextDim),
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

  /// <summary>
  /// Command gan khi mo hop thoai: ghi page setup cua MOT layout trong transaction rieng va tra ve
  /// dong vua doc lai. Khong gan handler (hop thoai dung ngoai lenh) thi luoi chi hien thi.
  /// </summary>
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
   Background = Fill(PanelBg);
   Foreground = Fill(TextMain);
   FontFamily = new FontFamily(FontUi);
   // Style theme scoped cho RIENG cua so nay (xem AddThemeStyles): khong dung Application.Resources.
   AddThemeStyles();

   var root = new Grid { Margin = new Thickness(16) };
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
   root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
   Content = new Border { Background = Fill(PanelBg), Child = root };

   root.Children.Add(BuildHeader());

   var gridBox = new GroupBox {
    Header = new TextBlock { Text = "Layout của bản vẽ và page setup hiện hành", Foreground = Fill(AccentCyan), FontSize = 11.5 },
    Foreground = Fill(TextMain),
    BorderBrush = Fill(GridLines),
    Padding = new Thickness(8, 4, 8, 6),
    Content = BuildGrid()
   };
   Grid.SetRow(gridBox, 1);
   root.Children.Add(gridBox);

   var actionRow = BuildActionRow();
   Grid.SetRow(actionRow, 2);
   root.Children.Add(actionRow);

   var editorBox = new GroupBox {
    Header = new TextBlock { Text = "Profile in (lưu ở " + this.storePath + ")", Foreground = Fill(AccentCyan), FontSize = 11.5 },
    Foreground = Fill(TextMain),
    BorderBrush = Fill(GridLines),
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
   SelectProfile(profiles.Count > 0 ? profiles[0].Name : "");
   UpdateStatus();
  }

  // ------------------------------------------------------------------ dung giao dien

  FrameworkElement BuildHeader() {
   var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
   panel.Children.Add(new TextBlock {
    Text = "IN THEO LAYOUT — BẢNG QUẢN LÝ PROFILE IN",
    FontSize = 14,
    FontWeight = FontWeights.SemiBold,
    Foreground = Fill(AccentCyan),
    Margin = new Thickness(0, 0, 0, 4)
   });
   panel.Children.Add(new TextBlock {
    Text = "Mỗi dòng là một layout: bảng đọc page setup đang dùng (máy in, khổ giấy, vùng in, tỷ lệ,"
     + " xoay, kiểu in theo màu). Chọn profile in rồi áp cho dòng đang chọn hoặc cho tất cả layout."
     + " Lệnh chỉ ĐẶT page setup, KHÔNG in và KHÔNG đụng nhiều bản vẽ.",
    FontSize = 11,
    Foreground = Fill(TextDim),
    TextWrapping = TextWrapping.Wrap
   });
   return panel;
  }

  FrameworkElement BuildGrid() {
   grid.AutoGenerateColumns = false;
   // Sua truc tiep tren luoi: tung cot tu quyet dinh read-only (xem ApplyInlineEdit).
   grid.IsReadOnly = false;
   grid.CanUserAddRows = false;
   grid.CanUserDeleteRows = false;
   grid.SelectionMode = DataGridSelectionMode.Extended;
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
   grid.MinHeight = 140;
   grid.Columns.Add(TextColumn("Layout", "LayoutName", 150, false));
   grid.Columns.Add(TextColumn("Kiểu in hiện hành", "StatusDisplay", 110, false));
   grid.Columns.Add(TextColumn("Máy in", "Device", 200, true));
   grid.Columns.Add(TextColumn("Khổ giấy", "MediaText", 190, true));
   grid.Columns.Add(TextColumn("Vùng in", "PlotTypeText", 110, true));
   grid.Columns.Add(TextColumn("Tỷ lệ", "ScaleText", 70, true));
   grid.Columns.Add(TextColumn("Xoay", "RotationText", 50, true));
   grid.Columns.Add(TextColumn("Kiểu in theo màu", "StyleText", 130, true));
   grid.CellEditEnding += OnCellEditEnding;
   grid.PreparingCellForEdit += OnPreparingCellForEdit;
   grid.PreviewMouseLeftButtonUp += OnGridCellMouseUp;
   grid.SelectionChanged += delegate { UpdateStatus(); };
   var items = new List<PrintRowItem>();
   foreach (PrintLayoutRow row in rows) items.Add(new PrintRowItem(row));
   grid.ItemsSource = items;
   return new Border {
    BorderBrush = Fill(GridLines),
    BorderThickness = new Thickness(1),
    Child = grid
   };
  }

  static DataGridTextColumn TextColumn(string header, string path, double width, bool editable) {
   var column = new DataGridTextColumn {
    Header = header,
    Binding = new Binding(path),
    Width = new DataGridLength(width),
    IsReadOnly = !editable
   };
   return column;
  }

  // ------------------------------------------------------------------ sua truc tiep tren luoi

  /// <summary>
  /// Vao che do sua ngay khi bam MOT lan vao o (DataGrid mac dinh phai bam dup hoac F2). Chi vao o
  /// sua duoc; loi gi thi bo qua, khong lam hong thao tac chon dong.
  /// </summary>
  void OnGridCellMouseUp(object sender, MouseButtonEventArgs e) {
   if (e.ChangedButton != MouseButton.Left) return;
   var cell = HitCell(e.OriginalSource as DependencyObject);
   if (cell == null || cell.IsEditing || cell.IsReadOnly) return;
   try {
    grid.CurrentCell = new DataGridCellInfo(cell);
    grid.BeginEdit();
   } catch (System.Exception) { }
  }

  static DataGridCell HitCell(DependencyObject node) {
   while (node != null && !(node is DataGridCell)) node = VisualTreeHelper.GetParent(node);
   return node as DataGridCell;
  }

  /// <summary>Chuan bi chu trong o sua: bo hao tu '°' cua goc xoay, bo cac chu ghi thay the.</summary>
  void OnPreparingCellForEdit(object sender, DataGridPreparingCellForEditEventArgs e) {
   var box = e.EditingElement as TextBox;
   if (box == null) return;
   string path = SourcePath(e.Column as DataGridBoundColumn);
   if (path == "RotationText") {
    string text = (box.Text ?? "").Trim();
    if (text.EndsWith("°", StringComparison.Ordinal)) text = text.Substring(0, text.Length - 1).Trim();
    box.Text = text;
   } else if (IsPlaceholder(box.Text)) {
    box.Text = "";
   }
   box.SelectAll();
  }

  /// <summary>Chu ghi thay the trong o (khong phai gia tri that) — khi sua thi de trong.</summary>
  static bool IsPlaceholder(string text) {
   string value = (text ?? "").Trim();
   return value.Length == 0 || value == "(giữ khổ)" || value == "(không)" || value == "?" || value == "tự chọn";
  }

  /// <summary>
  /// Dang chay mot lan sua tren luoi (chan lan ban thu hai khi DataGrid con giu o trong che do sua).
  /// </summary>
  bool inlineEditBusy;

  /// <summary>
  /// Ket thuc sua mot o: KHONG cho DataGrid tu ghi gia tri vao dong (e.Cancel = true). Dong chi duoc
  /// cap nhat khi ban ve da nhan gia tri moi — nho vay o sai khong bao gio hien gia tri "nua voi".
  ///
  /// Vi sao cac setter cua PrintRowItem van ton tai du khong dung: WPF bat buoc property Binding hai
  /// chieu phai co setter moi cho mo o sua (thieu setter thi nem "A TwoWay or OneWayToSource binding
  /// cannot work on the read-only property"). Chinh e.Cancel o day + CancelEdit trong callback moi la
  /// thu giu cho cac setter do KHONG BAO GIO duoc ghi: duong sua duy nhat la di qua ban ve.
  /// </summary>
  void OnCellEditEnding(object sender, DataGridCellEditEndingEventArgs e) {
   if (e.EditAction != DataGridEditAction.Commit) return;
   var item = e.Row == null ? null : e.Row.Item as PrintRowItem;
   var box = e.EditingElement as TextBox;
   string path = SourcePath(e.Column as DataGridBoundColumn);
   if (item == null || box == null || path.Length == 0) return;
   if (inlineEditBusy) { e.Cancel = true; return; }
   string text = (box.Text ?? "").Trim();
   e.Cancel = true;
   inlineEditBusy = true;
   Dispatcher.BeginInvoke(new Action(delegate {
    try {
     ApplyInlineEdit(item, path, text);
    } finally {
     // DataGrid da huy ban ghi nhung VAN giu o o trang thai sua: phai ket thuc tuong minh, neu khong
     // o con mo (ban thu hai khi bam Enter tiep) va khong repaint duoc gia tri doc lai.
     if (!grid.CancelEdit(DataGridEditingUnit.Row)) grid.CancelEdit(DataGridEditingUnit.Cell);
     inlineEditBusy = false;
    }
   }));
  }

  /// <summary>Ten property ma cot dang Binding (dung de biet nguoi dung sua o nao).</summary>
  static string SourcePath(DataGridBoundColumn column) {
   if (column == null) return "";
   var binding = column.Binding as Binding;
   if (binding == null || binding.Path == null) return "";
   return binding.Path.Path ?? "";
  }

  /// <summary>Ten profile gia cho ban sua truc tiep: chi qua buoc kiem tra, khong ghi vao kho.</summary>
  const string InlineProfileName = "Sửa trực tiếp";

  /// <summary>
  /// Mot o vua sua: doc gia tri -> ghep thanh PrintProfile (tu dong hien hanh cua layout) -> giao cho
  /// command ghi page setup -> hien thi lai dung dong vua doc tu ban ve. Loi o bat ky buoc nao thi
  /// dong giu nguyen gia tri cu va chi bao o status.
  /// </summary>
  void ApplyInlineEdit(PrintRowItem item, string path, string text) {
   if (item == null || item.Row == null) return;
   string layoutLabel = PrintProfileService.LayoutLabel(item.Name);
   PrintProfile profile = item.Row.ToProfile(InlineProfileName);
   string problem = ApplyFieldToProfile(profile, path, text);
   if (problem.Length > 0) {
    SetStatus(problem);
    return;
   }
   // Bam Enter lai dung gia tri dang co: khong mo transaction, khong bao "da cap nhat" — chi bao
   // "khong doi" (tranh mot transaction rong cho moi lan sua lai).
   if (SameAsRow(item, path, profile)) {
    SetStatus("Giá trị không đổi — không ghi page setup của layout \"" + layoutLabel + "\".");
    return;
   }
   Func<LayoutEditRequest, LayoutEditResult> handler = ApplyLayoutEdit;
   if (handler == null) {
    SetStatus("Chưa nối được chức năng ghi page setup — hãy mở lại hộp thoại bằng lệnh TGIRRIN.");
    return;
   }
   var request = new LayoutEditRequest {
    LayoutName = item.Name,
    Profile = profile,
    PlotTypeEdited = path == "PlotTypeText"
   };
   LayoutEditResult result;
   try {
    result = handler(request);
   } catch (System.Exception ex) {
    SetStatus("Không ghi được page setup của layout \"" + layoutLabel + "\": " + ex.Message);
    return;
   }
   if (result == null || !result.Ok) {
    string message = result == null ? "" : (result.Message ?? "").Trim();
    SetStatus(message.Length > 0 ? message
     : "Không ghi được page setup của layout \"" + layoutLabel + "\" — dòng giữ nguyên giá trị cũ.");
    return;
   }
   if (result.Row != null) item.Row = result.Row;
   // Bao cho luoi doc lai dung dong vua duoc thay bang du lieu doc tu ban ve (khong dung
   // Items.Refresh: DataGrid dang trong mot lan sua nen Refresh co the bi chan).
   item.RaiseChanged();
   SetStatus("Đã cập nhật page setup của layout \"" + layoutLabel + "\": "
    + FieldLabel(path) + " = " + FieldDisplay(item, path) + ".");
  }

  /// <summary>
  /// Doc gia tri nguoi dung go thanh mot truong cua profile. Tra "" khi doc duoc, nguoc lai la cau
  /// thong bao tieng Viet. Loi nghiep vu (may in khong co, ty le ngoai bang chuan...) do
  /// PrintProfileService/PlotSettingsValidator quyet dinh o buoc ghi, khong lap lai o day.
  /// </summary>
  static string ApplyFieldToProfile(PrintProfile profile, string path, string text) {
   switch (path) {
    case "Device":
     profile.PlotConfigurationName = text;
     return "";
    case "MediaText":
     profile.CanonicalMediaName = text;
     return "";
    case "StyleText":
     if (text.Length == 0) {
      return "Kiểu in theo màu không được để trống — gõ tên file .ctb hoặc .stb (ví dụ monochrome.ctb).";
     }
     profile.StyleSheet = text;
     return "";
    case "PlotTypeText": {
     PrintPlotType type;
     if (!TryParsePlotType(text, out type)) {
      return "Vùng in chỉ nhận: Cả tờ giấy / Phạm vi bản vẽ / Cửa sổ hiện hành / Cửa sổ chọn.";
     }
     profile.PlotType = type;
     return "";
    }
    case "ScaleText": {
     double scale;
     if (!PrintProfileService.TryParseRatio(text, out scale) || scale <= 0.0) {
      return "Tỷ lệ in không đọc được: gõ \"1:100\", \"1=100\" hoặc số chia \"0.01\".";
     }
     profile.StdScaleRatio = PrintProfileService.NormalizeRatio(text);
     return "";
    }
    case "RotationText": {
     int deg;
     if (!TryParseRotation(text, out deg)) {
      return "Góc xoay chỉ nhận 0 / 90 / 180 / 270 (gõ số, có thể kèm dấu °).";
     }
     profile.PlotRotationDeg = deg;
     return "";
    }
   }
   return "Ô này không sửa trực tiếp được — sửa trong form \"Profile in\" ở dưới rồi bấm Áp.";
  }

  /// <summary>
  /// Doc "Vung in" theo dung 4 nhan dang hien thi (khong phan biet hoa/thuong va dau: go khong dau
  /// "pham vi ban ve" van nhan). Khong nhan ma so: PrintPlotType cua repo (Layout=1, Extents=2,
  /// Display=3, Window=5) khac bang ma cua CAD va con thieu gia tri 4 — nhan so se de lot gia tri sai.
  /// </summary>
  static bool TryParsePlotType(string text, out PrintPlotType type) {
   string value = StripDiacritics((text ?? "").Trim());
   foreach (PrintPlotType candidate in new[] {
    PrintPlotType.Layout, PrintPlotType.Extents, PrintPlotType.Display, PrintPlotType.Window }) {
    if (string.Equals(StripDiacritics(PrintProfileService.PlotTypeLabel(candidate)), value,
     StringComparison.OrdinalIgnoreCase)) {
     type = candidate;
     return true;
    }
   }
   type = PrintPlotType.Layout;
   return false;
  }

  /// <summary>Bo dau tieng Viet de so sanh chu nguoi dung go voi nhan hien thi (FormD + bo dau thanh).</summary>
  static string StripDiacritics(string text) {
   if (string.IsNullOrEmpty(text)) return "";
   string decomposed = text.Normalize(NormalizationForm.FormD);
   var builder = new StringBuilder(decomposed.Length);
   foreach (char c in decomposed) {
    if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
   }
   return builder.ToString().Normalize(NormalizationForm.FormC);
  }

  static bool TryParseRotation(string text, out int deg) {
   string value = (text ?? "").Trim();
   if (value.EndsWith("°", StringComparison.Ordinal)) value = value.Substring(0, value.Length - 1).Trim();
   int angle;
   if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out angle)) {
    deg = 0;
    return false;
   }
   angle %= 360;
   if (angle < 0) angle += 360;
   if (angle != 0 && angle != 90 && angle != 180 && angle != 270) {
    deg = 0;
    return false;
   }
   deg = angle;
   return true;
  }

  /// <summary>Nhan cot theo duong Binding (dung cho thong bao o status).</summary>
  static string FieldLabel(string path) {
   switch (path) {
    case "Device": return "máy in";
    case "MediaText": return "khổ giấy";
    case "PlotTypeText": return "vùng in";
    case "ScaleText": return "tỷ lệ";
    case "RotationText": return "xoay";
    case "StyleText": return "kiểu in theo màu";
   }
   return path;
  }

  /// <summary>Gia tri hien tai cua cot (sau khi da doc lai tu ban ve) de ghi vao thong bao.</summary>
  static string FieldDisplay(PrintRowItem item, string path) {
   if (item == null) return "";
   switch (path) {
    case "Device": return ShowOrEmpty(item.Device, "(giữ nguyên)");
    case "MediaText": return ShowOrEmpty(item.MediaText, "(giữ khổ)");
    case "PlotTypeText": return ShowOrEmpty(item.PlotTypeText, "(giữ nguyên)");
    case "ScaleText": return ShowOrEmpty(item.ScaleText, "(giữ nguyên)");
    case "RotationText": return ShowOrEmpty(item.RotationText, "(giữ nguyên)");
    case "StyleText": return ShowOrEmpty(item.StyleText, "(không đặt)");
   }
   return "";
  }

  static string ShowOrEmpty(string value, string empty) {
   string text = (value ?? "").Trim();
   return text.Length == 0 ? empty : text;
  }

  /// <summary>
  /// true khi gia tri vua nhap bang dung gia tri hien tai cua dong: khong mo transaction, khong bao
  /// "da cap nhat" (bam Enter lai o cu khong duoc tao ra mot transaction rong).
  /// </summary>
  static bool SameAsRow(PrintRowItem item, string path, PrintProfile candidate) {
   if (item == null || item.Row == null || candidate == null) return false;
   switch (path) {
    case "Device":
     return SameText(item.Row.Device, candidate.PlotConfigurationName);
    case "MediaText":
     return SameText(item.Row.Media, candidate.CanonicalMediaName);
    case "StyleText":
     return SameText(item.Row.StyleSheet, candidate.StyleSheet);
    case "PlotTypeText":
     return item.Row.PlotType == candidate.PlotType;
    case "ScaleText": {
     double scale;
     if (!PrintProfileService.TryParseRatio(candidate.StdScaleRatio, out scale)) return false;
     return item.Row.StdScale > 0.0 && Math.Abs(item.Row.StdScale - scale) <= 1e-9;
    }
    case "RotationText":
     return item.Row.PlotRotationDeg == candidate.PlotRotationDeg;
   }
   return false;
  }

  static bool SameText(string left, string right) {
   return string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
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
    // Item cua hop nay la CHUOI (BoxText, xem RefreshProfileBoxes) chu khong phai ComboBoxItem/
    // PrintProfile, nen phai hoi CurrentProfile() (no tra theo SelectedProfile) — truoc day chi
    // doc SelectedItem nen FillEditor KHONG BAO GIO chay: form duoi luon trong.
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

  FrameworkElement BuildEditor() {
   var panel = new Grid();
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
   panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
   for (int i = 0; i < 5; i++) panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

   panel.Children.Add(Label("Tên profile:", 0, 0));
   StyleBox(nameBox);
   nameBox.Text = "Profile in mới";
   Grid.SetColumn(nameBox, 1);
   panel.Children.Add(nameBox);

   panel.Children.Add(Label("Máy in (pc3):", 2, 0));
   StyleBox(deviceBox);
   Grid.SetColumn(deviceBox, 3);
   panel.Children.Add(deviceBox);

   var saveButton = Button("Lưu profile", true);
   saveButton.Margin = new Thickness(0, 0, 8, 0);
   saveButton.Click += delegate { SaveFromEditor(); };
   var deleteButton = Button("Xoá profile", false);
   deleteButton.Click += delegate { DeleteSelected(); };
   var copyButtons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
   copyButtons.Children.Add(saveButton);
   copyButtons.Children.Add(deleteButton);
   Grid.SetColumn(copyButtons, 4);
   panel.Children.Add(copyButtons);

   panel.Children.Add(Label("Khổ giấy (media):", 0, 1));
   StyleBox(mediaBox);
   Grid.SetColumn(mediaBox, 1);
   Grid.SetRow(mediaBox, 1);
   panel.Children.Add(mediaBox);
   panel.Children.Add(Label("Khổ giấy:", 2, 1));
   StyleBox(paperBox);
   Grid.SetColumn(paperBox, 3);
   Grid.SetRow(paperBox, 1);
   panel.Children.Add(paperBox);

   panel.Children.Add(Label("Vùng in:", 0, 2));
   foreach (PrintPlotType type in new[] { PrintPlotType.Layout, PrintPlotType.Extents, PrintPlotType.Display, PrintPlotType.Window }) {
    plotTypeBox.Items.Add(new ComboBoxItem { Content = PrintProfileService.PlotTypeLabel(type), Tag = type });
   }
   plotTypeBox.FontSize = 12;
   plotTypeBox.Margin = new Thickness(0, 2, 10, 2);
   StyleBox(plotTypeBox);
   Grid.SetColumn(plotTypeBox, 1);
   Grid.SetRow(plotTypeBox, 2);
   panel.Children.Add(plotTypeBox);
   panel.Children.Add(Label("Tỷ lệ in:", 2, 2));
   StyleBox(ratioBox);
   ratioBox.Text = "1:1";
   Grid.SetColumn(ratioBox, 3);
   Grid.SetRow(ratioBox, 2);
   panel.Children.Add(ratioBox);

   panel.Children.Add(Label("Đơn vị giấy:", 0, 3));
   unitsBox.Items.Add(new ComboBoxItem { Content = "mm", Tag = PrintPaperUnits.Millimet });
   unitsBox.Items.Add(new ComboBoxItem { Content = "Inch", Tag = PrintPaperUnits.Inch });
   unitsBox.FontSize = 12;
   unitsBox.Margin = new Thickness(0, 2, 10, 2);
   StyleBox(unitsBox);
   Grid.SetColumn(unitsBox, 1);
   Grid.SetRow(unitsBox, 3);
   panel.Children.Add(unitsBox);
   panel.Children.Add(Label("Xoay:", 2, 3));
   foreach (int deg in new[] { 0, 90, 180, 270 }) {
    rotationBox.Items.Add(new ComboBoxItem { Content = deg.ToString(CultureInfo.InvariantCulture) + "°", Tag = deg });
   }
   rotationBox.FontSize = 12;
   rotationBox.Margin = new Thickness(0, 2, 10, 2);
   StyleBox(rotationBox);
   Grid.SetColumn(rotationBox, 3);
   Grid.SetRow(rotationBox, 3);
   panel.Children.Add(rotationBox);
   var centerBox = new CheckBox {
    Content = "Canh giữa khổ giấy",
    IsChecked = true,
    Foreground = Fill(TextMain),
    FontSize = 11.5,
    VerticalAlignment = VerticalAlignment.Center,
    Margin = new Thickness(0, 4, 0, 0)
   };
   centerBox.Checked += delegate { };
   Grid.SetColumn(centerBox, 4);
   Grid.SetRow(centerBox, 3);
   panel.Children.Add(centerBox);

   panel.Children.Add(Label("Kiểu in màu:", 0, 4));
   StyleBox(styleBox);
   Grid.SetColumn(styleBox, 1);
   Grid.SetRow(styleBox, 4);
   panel.Children.Add(styleBox);

   var scaleBoxes = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
   standardScaleBox.Content = "Dùng bảng tỷ lệ chuẩn của CAD";
   standardScaleBox.IsChecked = true;
   standardScaleBox.Foreground = Fill(TextMain);
   standardScaleBox.FontSize = 11.5;
   scaleBoxes.Children.Add(standardScaleBox);
   Grid.SetColumn(scaleBoxes, 2);
   Grid.SetColumnSpan(scaleBoxes, 2);
   Grid.SetRow(scaleBoxes, 4);
   panel.Children.Add(scaleBoxes);

   var fromLayout = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
   sourceLayoutBox.Width = 150;
   sourceLayoutBox.FontSize = 12;
   sourceLayoutBox.Margin = new Thickness(0, 0, 8, 0);
   StyleBox(sourceLayoutBox);
   fromLayout.Children.Add(sourceLayoutBox);
   var loadButton = Button("Lưu profile mới từ layout...", false);
   loadButton.Click += delegate { LoadFromLayout(); };
   fromLayout.Children.Add(loadButton);
   Grid.SetColumn(fromLayout, 4);
   Grid.SetRow(fromLayout, 4);
   panel.Children.Add(fromLayout);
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

  // ------------------------------------------------------------------ hanh dong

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

  /// <summary>Luu profile dang sua (them moi / cap nhat theo ten) vao kho trong bo nho.</summary>
  void SaveFromEditor() {
   PrintProfile edited = ReadEditor();
   string problem = PrintProfileService.FirstMessage(edited);
   List<PrintProfileIssue> issues = PrintProfileService.Validate(edited);
   bool blocking = false;
   foreach (PrintProfileIssue issue in issues) if (!issue.IsWarning) blocking = true;
   if (blocking || problem.Length > 0 && !IsWarningOnly(issues)) {
    string first = "";
    foreach (PrintProfileIssue issue in issues) if (!issue.IsWarning && first.Length == 0) first = issue.Message;
    SetStatus("Chưa lưu được profile: " + (first.Length > 0 ? first : problem));
    return;
   }
   bool updated = PrintProfileService.Upsert(profiles, edited);
   ProfilesSaved = true;
   RefreshProfileBoxes();
   SelectProfile(edited.Name);
   FillEditor(PrintProfileService.Find(profiles, edited.Name));
   SetStatus((updated ? "Đã cập nhật profile \"" : "Đã thêm profile \"") + edited.Name.Trim()
    + "\" (" + PrintProfileService.Describe(edited) + "). Bấm Áp để đặt page setup cho layout.");
  }

  static bool IsWarningOnly(List<PrintProfileIssue> issues) {
   foreach (PrintProfileIssue issue in issues) if (!issue.IsWarning) return false;
   return true;
  }

  void DeleteSelected() {
   PrintProfile profile = CurrentProfile();
   if (profile == null) {
    SetStatus("Chưa chọn profile in nào để xoá.");
    return;
   }
   string name = profile.Name;
   if (!PrintProfileService.Remove(profiles, name)) {
    SetStatus("Không thấy profile \"" + name + "\" trong kho.");
    return;
   }
   ProfilesSaved = true;
   RefreshProfileBoxes();
   SelectProfile(profiles.Count > 0 ? profiles[0].Name : "");
   SetStatus("Đã xoá profile \"" + name + "\" (bấm Áp hoặc Đóng để ghi lại kho profile).");
  }

  /// <summary>"Lưu profile mới từ layout...": doc cau hinh in cua layout dang chon thanh profile moi.</summary>
  void LoadFromLayout() {
   string layoutName = sourceLayoutBox.SelectedItem as string;
   if (PrintProfileService.IsBlank(layoutName)) layoutName = grid.SelectedItems.Count > 0
    ? ((PrintRowItem)grid.SelectedItems[0]).Name : (layoutNames.Count > 0 ? layoutNames[0] : "");
   PrintLayoutRow row = PrintLayoutRows.Find(rows, layoutName);
   if (row == null) {
    SetStatus("Chưa chọn layout nguồn — chọn layout ở bảng bên trên hoặc trong hộp chọn cạnh nút này.");
    return;
   }
   string name = PrintProfileService.UniqueName(profiles,
    PrintProfileService.IsBlank(row.Device) ? "Profile từ " + PrintProfileService.LayoutLabel(row.LayoutName)
     : row.Device.Trim());
   PrintProfile imported = row.ToProfile(name);
   imported.PaperSize = PaperNameOf(row.Media);
   if (!PrintProfileService.Upsert(profiles, imported)) profiles.Add(imported);
   ProfilesSaved = true;
   RefreshProfileBoxes();
   SelectProfile(name);
   FillEditor(PrintProfileService.Find(profiles, name));
   SetStatus("Đã tạo profile \"" + name + "\" từ layout \"" + PrintProfileService.LayoutLabel(row.LayoutName)
    + "\": " + PrintProfileService.Describe(imported) + ".");
  }

  void ReloadStore() {
   List<PrintProfile> stored = PrintProfileService.LoadFromFile(storePath);
   if (stored.Count == 0) {
    SetStatus("Kho profile đang trống hoặc chưa có file \"" + storePath
     + "\" — bấm Lưu profile để tạo mới (bộ A1..A4 mẫu chỉ được ghi khi CAD chạy lệnh lần đầu).");
    return;
   }
   profiles.Clear();
   profiles.AddRange(stored);
   RefreshProfileBoxes();
   SelectProfile(profiles[0].Name);
   SetStatus("Đã tải lại " + profiles.Count.ToString(CultureInfo.InvariantCulture) + " profile từ \"" + storePath + "\".");
  }

  // ------------------------------------------------------------------ dieu khien

  /// <summary>Doi mot ComboBoxItem (tag) va cac o dang chon thanh PrintProfile de luu.</summary>
  PrintProfile ReadEditor() {
   var profile = new PrintProfile();
   profile.Name = (nameBox.Text ?? "").Trim();
   profile.PlotConfigurationName = (deviceBox.Text ?? "").Trim();
   profile.CanonicalMediaName = (mediaBox.Text ?? "").Trim();
   profile.PaperSize = (paperBox.Text ?? "").Trim();
   profile.StyleSheet = (styleBox.Text ?? "").Trim();
   profile.StdScaleRatio = PrintProfileService.NormalizeRatio((ratioBox.Text ?? "").Trim());
   profile.UseStandardScale = standardScaleBox.IsChecked == true;
   var typeItem = plotTypeBox.SelectedItem as ComboBoxItem;
   profile.PlotType = typeItem != null ? (PrintPlotType)typeItem.Tag : PrintPlotType.Layout;
   var unitsItem = unitsBox.SelectedItem as ComboBoxItem;
   profile.PaperUnits = unitsItem != null ? (PrintPaperUnits)unitsItem.Tag : PrintPaperUnits.Millimet;
   var rotationItem = rotationBox.SelectedItem as ComboBoxItem;
   profile.PlotRotationDeg = rotationItem != null ? (int)rotationItem.Tag : 0;
   PrintProfile source = CurrentProfile();
   profile.PlotCentered = source != null ? source.PlotCentered : true;
   return profile;
  }

  void FillEditor(PrintProfile profile) {
   if (profile == null) return;
   nameBox.Text = profile.Name ?? "";
   deviceBox.Text = profile.PlotConfigurationName ?? "";
   mediaBox.Text = profile.CanonicalMediaName ?? "";
   paperBox.Text = profile.PaperSize ?? "";
   styleBox.Text = profile.StyleSheet ?? "";
   ratioBox.Text = profile.StdScaleRatio ?? "1:1";
   standardScaleBox.IsChecked = profile.UseStandardScale;
   SelectTag(plotTypeBox, profile.PlotType);
   SelectTag(unitsBox, profile.PaperUnits);
   SelectTag(rotationBox, profile.PlotRotationDeg);
  }

  static void SelectTag(ComboBox box, object tag) {
   foreach (object item in box.Items) {
    var comboItem = item as ComboBoxItem;
    if (comboItem != null && comboItem.Tag != null && comboItem.Tag.Equals(tag)) {
     box.SelectedItem = comboItem;
     return;
    }
   }
   if (box.Items.Count > 0) box.SelectedIndex = 0;
  }

  void RefreshProfileBoxes() {
   profileBox.Items.Clear();
   var names = new List<string>();
   foreach (PrintProfile profile in profiles) {
    profileBox.Items.Add(BoxText(profile));
    names.Add(profile.Name);
   }
   sourceLayoutBox.Items.Clear();
   foreach (string name in layoutNames) sourceLayoutBox.Items.Add(name);
   if (sourceLayoutBox.Items.Count > 0) sourceLayoutBox.SelectedIndex = 0;
   if (profileBox.Items.Count > 0 && profileBox.SelectedIndex < 0) profileBox.SelectedIndex = 0;
  }

  static string BoxText(PrintProfile profile) {
   return profile.Name + " — " + PrintProfileService.Describe(profile);
  }

  void SelectProfile(string name) {
   SelectedProfile = name ?? "";
   for (int i = 0; i < profileBox.Items.Count && i < profiles.Count; i++) {
    if (!string.Equals(profiles[i].Name, SelectedProfile, StringComparison.OrdinalIgnoreCase)) continue;
    profileBox.SelectedIndex = i;
    return;
   }
  }

  PrintProfile CurrentProfile() {
   object item = profileBox.SelectedItem;
   var comboItem = item as ComboBoxItem;
   if (comboItem != null && comboItem.Tag is PrintProfile) return comboItem.Tag as PrintProfile;
   if (item is PrintProfile) return item as PrintProfile;
   PrintProfile found = PrintProfileService.Find(profiles, SelectedProfile);
   if (found != null) return found;
   return profiles.Count > 0 ? profiles[0] : null;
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

  void SetStatus(string text) {
   status.Text = text ?? "";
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

  /// <summary>Ten kho giay (A1/A2/A3/A4) tu ten media neu nhan ra, de hien thi / goi y.</summary>
  static string PaperNameOf(string media) {
   if (PrintProfileService.IsBlank(media)) return "";
   string m = media.ToUpperInvariant();
   if (m.IndexOf("A0", StringComparison.Ordinal) >= 0) return "A0";
   if (m.IndexOf("A1", StringComparison.Ordinal) >= 0) return "A1";
   if (m.IndexOf("A2", StringComparison.Ordinal) >= 0) return "A2";
   if (m.IndexOf("A3", StringComparison.Ordinal) >= 0) return "A3";
   if (m.IndexOf("A4", StringComparison.Ordinal) >= 0) return "A4";
   return "";
  }

  // ------------------------------------------------------------------ tien ich giao dien

  /// <summary>
  /// Mot dong tren luoi: boc POCO PrintLayoutRow + cac chuoi da sua san cho rang buoc.
  /// Phai de PUBLIC (ca lop lan cac property duoc Binding tro toi): WPF Binding chi phan chieu
  /// property PUBLIC, property internal lam binding that bai am tham -> o trong.
  /// </summary>
  public sealed class PrintRowItem : INotifyPropertyChanged {
   /// <summary>Dong du lieu — thay bang dong doc lai tu ban ve sau moi lan sua truc tiep.</summary>
   internal PrintLayoutRow Row;
   internal PrintRowItem(PrintLayoutRow row) { Row = row; }

   public event PropertyChangedEventHandler PropertyChanged;

   /// <summary>
   /// Bao cho luoi doc lai cac cot cua dong nay (sau khi sua truc tiep ghi xong va dong du lieu duoc
   /// thay bang ban doc lai tu page setup). Dung INotifyPropertyChanged thay cho Items.Refresh vi
   /// DataGrid dang trong mot lan sua nen Refresh co the bi chan.
   /// </summary>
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
     // Chu ghi thay the ("(giữ khổ)") khong phai gia tri that: bo qua de khong ghi vao du lieu.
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

  static TextBlock Label(string text, int column, int row) {
   var block = new TextBlock {
    Text = text,
    FontSize = 11.5,
    Foreground = Fill(TextDim),
    VerticalAlignment = VerticalAlignment.Center,
    Margin = new Thickness(0, 4, 6, 4)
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
   control.Margin = new Thickness(0, 3, 10, 3);
   var text = control as TextBox;
   if (text != null) {
    text.Padding = new Thickness(4, 2, 4, 2);
    text.CaretBrush = Fill(TextMain);
   }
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
    Cursor = Cursors.Hand,
    FontWeight = accent ? FontWeights.SemiBold : FontWeights.Normal
   };
  }

  // ------------------------------------------------------------------ theme cua cua so

  /// <summary>
  /// Style rieng cua CUA SO NAY (khong dung Application.Resources, khong dung theme cua host CAD).
  /// Theme WPF mac dinh (Aero2) tu ve long ComboBox/TextBox va tieu de cot DataGrid bang brush cua no,
  /// nen chi dat Background/Foreground tren tung control la khong du: ComboBox thanh "hop trang" voi
  /// chu sang kho doc, tieu de cot nhat nhoa, dong dang chon bi to mau xanh he thong de len chu.
  /// Style khai bao bang XAML cho gon (ControlTemplate/Trigger van dung TemplateBinding); XAML loi thi
  /// bo qua style do — cua so van chay nhu truoc chu khong nem loi luc tao.
  /// </summary>
  void AddThemeStyles() {
   AddThemeStyle(typeof(DataGridColumnHeader), XamlStyle(ColumnHeaderXaml()));
   AddThemeStyle(typeof(DataGridCell), XamlStyle(CellXaml()));
   AddThemeStyle(typeof(DataGridRow), XamlStyle(RowXaml()));
   AddThemeStyle(typeof(ComboBox), XamlStyle(ComboBoxXaml()));
   AddThemeStyle(typeof(ComboBoxItem), XamlStyle(ComboBoxItemXaml()));
   AddThemeStyle(typeof(TextBox), XamlStyle(TextBoxXaml()));
  }

  void AddThemeStyle(Type type, Style style) {
   if (type != null && style != null) Resources.Add(type, style);
  }

  static Style XamlStyle(string xaml) {
   if (string.IsNullOrEmpty(xaml)) return null;
   try {
    return XamlReader.Parse(xaml) as Style;
   } catch (System.Exception) {
    return null;
   }
  }

  const string XamlNs = " xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'"
   + " xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

  /// <summary>Tieu de cot: nen dam + chu sang (theme de chu den tren nen sang -> nhat nhoa).</summary>
  static string ColumnHeaderXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type DataGridColumnHeader}'>"
    + "<Setter Property='Background' Value='" + HeaderBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='0,0,0,1'/>"
    + "<Setter Property='Padding' Value='6,4,6,4'/>"
    + "<Setter Property='FontWeight' Value='SemiBold'/>"
    + "<Setter Property='HorizontalContentAlignment' Value='Left'/>"
    + "<Setter Property='VerticalContentAlignment' Value='Center'/>"
    + "</Style>";
  }

  /// <summary>O du lieu + dong dang chon: thay brush Highlight cua he thong bang mau dam rieng.</summary>
  static string CellXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type DataGridCell}'>"
    + "<Setter Property='Background' Value='Transparent'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='0'/>"
    + "<Setter Property='Padding' Value='4,0,4,0'/>"
    + "<Setter Property='FocusVisualStyle' Value='{x:Null}'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }

  static string RowXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type DataGridRow}'>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }

  static string ComboBoxItemXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type ComboBoxItem}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "<Setter Property='BorderThickness' Value='0'/>"
    + "<Setter Property='Padding' Value='6,4,6,4'/>"
    + "<Setter Property='HorizontalContentAlignment' Value='Left'/>"
    + "<Setter Property='FocusVisualStyle' Value='{x:Null}'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsHighlighted' Value='True'>"
    + "<Setter Property='Background' Value='" + HeaderBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "</Trigger>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }

  static string TextBoxXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type TextBox}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "<Setter Property='BorderBrush' Value='" + BoxBorder + "'/>"
    + "<Setter Property='BorderThickness' Value='1'/>"
    + "<Setter Property='Padding' Value='4,2,4,2'/>"
    + "<Setter Property='CaretBrush' Value='" + TextMain + "'/>"
    + "<Setter Property='SelectionBrush' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Template'><Setter.Value>"
    + "<ControlTemplate TargetType='{x:Type TextBox}'>"
    + "<Border CornerRadius='3' SnapsToDevicePixels='True'"
    + " Background='{TemplateBinding Background}'"
    + " BorderBrush='{TemplateBinding BorderBrush}'"
    + " BorderThickness='{TemplateBinding BorderThickness}'>"
    + "<ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}'"
    + " VerticalAlignment='Center'/>"
    + "</Border>"
    + "</ControlTemplate></Setter.Value></Setter>"
    + "</Style>";
  }

  /// <summary>
  /// ComboBox: hop kin bang Border cua minh (Aero2 tu ve long hop bang brush cua theme -> "hop trang"),
  /// chu lay mau Foreground, mui ten + danh sach xo xuong (PART_Popup) deu nen toi.
  /// </summary>
  static string ComboBoxXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type ComboBox}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + TextMain + "'/>"
    + "<Setter Property='BorderBrush' Value='" + BoxBorder + "'/>"
    + "<Setter Property='BorderThickness' Value='1'/>"
    + "<Setter Property='Padding' Value='6,3,24,3'/>"
    + "<Setter Property='FocusVisualStyle' Value='{x:Null}'/>"
    + "<Setter Property='SnapsToDevicePixels' Value='True'/>"
    + "<Setter Property='Template'><Setter.Value>"
    + "<ControlTemplate TargetType='{x:Type ComboBox}'>"
    + "<Grid>"
    + "<Border CornerRadius='3' Background='{TemplateBinding Background}'"
    + " BorderBrush='{TemplateBinding BorderBrush}'"
    + " BorderThickness='{TemplateBinding BorderThickness}'/>"
    + "<ContentPresenter IsHitTestVisible='False' HorizontalAlignment='Left' VerticalAlignment='Center'"
    + " Margin='{TemplateBinding Padding}'"
    + " Content='{TemplateBinding SelectionBoxItem}'"
    + " ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'"
    + " ContentTemplateSelector='{TemplateBinding ItemTemplateSelector}'"
    + " TextElement.Foreground='{TemplateBinding Foreground}'/>"
    + "<Path HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,8,0'"
    + " Data='M 0,0 L 7,0 L 3.5,4.5 Z' Fill='{TemplateBinding Foreground}'"
    + " Opacity='0.7' IsHitTestVisible='False'/>"
    + "<ToggleButton Focusable='False' ClickMode='Press' Background='Transparent' BorderThickness='0'"
    + " IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>"
    + "<ToggleButton.Template><ControlTemplate TargetType='{x:Type ToggleButton}'>"
    + "<Border Background='Transparent'/>"
    + "</ControlTemplate></ToggleButton.Template>"
    + "</ToggleButton>"
    + "<Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True' Focusable='False'"
    + " PopupAnimation='Slide' StaysOpen='False' IsOpen='{TemplateBinding IsDropDownOpen}'>"
    + "<Border Background='" + BoxBg + "' BorderBrush='" + BoxBorder + "' BorderThickness='1'"
    + " CornerRadius='0,0,3,3' MaxHeight='{TemplateBinding MaxDropDownHeight}'"
    + " MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'>"
    + "<ScrollViewer CanContentScroll='True' VerticalScrollBarVisibility='Auto'"
    + " HorizontalScrollBarVisibility='Disabled'>"
    + "<ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/>"
    + "</ScrollViewer>"
    + "</Border>"
    + "</Popup>"
    + "</Grid>"
    + "</ControlTemplate></Setter.Value></Setter>"
    + "</Style>";
  }
 }
}
