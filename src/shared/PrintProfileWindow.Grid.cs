using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Tgirrr.CadLisp {
 internal sealed partial class PrintProfileWindow {
  bool inlineEditBusy;

  FrameworkElement BuildGrid() {
   grid.AutoGenerateColumns = false;
   // Sua truc tiep tren luoi: tung cot tu quyet dinh read-only (xem ApplyInlineEdit).
   grid.IsReadOnly = false;
   grid.CanUserAddRows = false;
   grid.CanUserDeleteRows = false;
   grid.SelectionMode = DataGridSelectionMode.Extended;
   grid.HeadersVisibility = DataGridHeadersVisibility.Column;
   grid.GridLinesVisibility = DataGridGridLinesVisibility.All;
   grid.Background = PaletteTheme.Brush(PaletteTheme.BoxBg);
   grid.Foreground = PaletteTheme.Brush(PaletteTheme.MainText);
   grid.RowBackground = PaletteTheme.Brush(PaletteTheme.BoxBg);
   grid.AlternatingRowBackground = PaletteTheme.Brush(Color.FromRgb(27, 36, 48));
   grid.HorizontalGridLinesBrush = PaletteTheme.Brush(PaletteTheme.GridLines);
   grid.VerticalGridLinesBrush = PaletteTheme.Brush(PaletteTheme.GridLines);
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
    BorderBrush = PaletteTheme.Brush(PaletteTheme.GridLines),
    BorderThickness = new Thickness(1),
    Child = grid
   };
  }

  static DataGridTextColumn TextColumn(string header, string path, double width, bool editable) {
   return new DataGridTextColumn {
    Header = header,
    Binding = new Binding(path),
    Width = new DataGridLength(width),
    IsReadOnly = !editable
   };
  }

  void OnGridCellMouseUp(object sender, MouseButtonEventArgs e) {
   if (e.ChangedButton != MouseButton.Left) return;
   var cell = HitCell(e.OriginalSource as DependencyObject);
   if (cell == null || cell.IsEditing || cell.IsReadOnly) return;
   try {
    grid.CurrentCell = new DataGridCellInfo(cell);
    grid.BeginEdit();
   } catch (Exception) { }
  }

  static DataGridCell HitCell(DependencyObject node) {
   while (node != null && !(node is DataGridCell)) node = VisualTreeHelper.GetParent(node);
   return node as DataGridCell;
  }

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

  static bool IsPlaceholder(string text) {
   string value = (text ?? "").Trim();
   return value.Length == 0 || value == "(giữ khổ)" || value == "(không)" || value == "?" || value == "tự chọn";
  }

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
     if (!grid.CancelEdit(DataGridEditingUnit.Row)) grid.CancelEdit(DataGridEditingUnit.Cell);
     inlineEditBusy = false;
    }
   }));
  }

  static string SourcePath(DataGridBoundColumn column) {
   if (column == null) return "";
   var binding = column.Binding as Binding;
   if (binding == null || binding.Path == null) return "";
   return binding.Path.Path ?? "";
  }

  void ApplyInlineEdit(PrintRowItem item, string path, string text) {
   if (item == null || item.Row == null) return;
   string layoutLabel = PrintProfileService.LayoutLabel(item.Name);
   PrintProfile profile = item.Row.ToProfile(InlineProfileName);
   string problem = ApplyFieldToProfile(profile, path, text);
   if (problem.Length > 0) {
    SetStatus(problem);
    return;
   }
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
   } catch (Exception ex) {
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
   item.RaiseChanged();
   SetStatus("Đã cập nhật page setup của layout \"" + layoutLabel + "\": "
    + FieldLabel(path) + " = " + FieldDisplay(item, path) + ".");
  }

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

  static bool SameAsRow(PrintRowItem item, string path, PrintProfile candidate) {
   if (item == null || item.Row == null || candidate == null) return false;
   switch (path) {
    case "Device": return SameText(item.Row.Device, candidate.PlotConfigurationName);
    case "MediaText": return SameText(item.Row.Media, candidate.CanonicalMediaName);
    case "StyleText": return SameText(item.Row.StyleSheet, candidate.StyleSheet);
    case "PlotTypeText": return item.Row.PlotType == candidate.PlotType;
    case "ScaleText": {
     double scale;
     if (!PrintProfileService.TryParseRatio(candidate.StdScaleRatio, out scale)) return false;
     return item.Row.StdScale > 0.0 && Math.Abs(item.Row.StdScale - scale) <= 1e-9;
    }
    case "RotationText": return item.Row.PlotRotationDeg == candidate.PlotRotationDeg;
   }
   return false;
  }

  static bool SameText(string left, string right) {
   return string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
  }
 }
}
