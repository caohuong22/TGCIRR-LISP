using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Tgirrr.CadLisp {
 internal sealed partial class PrintProfileWindow {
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
   centerBox.Content = "Canh giữa khổ giấy";
   centerBox.IsChecked = true;
   centerBox.FontSize = 11.5;
   centerBox.VerticalAlignment = VerticalAlignment.Center;
   centerBox.Margin = new Thickness(0, 4, 0, 0);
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
   profile.PlotCentered = centerBox.IsChecked == true;
   if (source != null) {
    profile.PaperWidthMm = source.PaperWidthMm;
    profile.PaperHeightMm = source.PaperHeightMm;
    profile.WindowMinX = source.WindowMinX;
    profile.WindowMinY = source.WindowMinY;
    profile.WindowMaxX = source.WindowMaxX;
    profile.WindowMaxY = source.WindowMaxY;
   }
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
   centerBox.IsChecked = profile.PlotCentered;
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
   foreach (PrintProfile profile in profiles) profileBox.Items.Add(BoxText(profile));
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
 }
}
