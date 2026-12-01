using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Noi dung palette chinh TGIRR CAD: header (thuong hieu, ⟳ Nạp lại),
 /// o tim lenh, cac nhom nut co the thu gon + dong trang thai.
 /// Toan bo nut sinh tu TgToolCatalog cho host dang chay.
 /// </summary>
 public sealed class PaletteContent : UserControl {
  readonly string host = CadHost.Name;
  readonly HashSet<string> collapsed = GroupCollapseStore.Load();
  readonly StackPanel body = new StackPanel();
  int resultCount;
  TextBox search;
  TextBlock hint;
  TextBlock status;
  string filter = "";
  bool rebuilding;

  public PaletteContent() {
   Background = PaletteTheme.Brush(PaletteTheme.BgDark);
   UseLayoutRounding = true;
   var root = new DockPanel { Margin = new Thickness(8) };
   var toolbar = BuildHeader();
   DockPanel.SetDock(toolbar, Dock.Top);
   root.Children.Add(toolbar);
   var footer = BuildStatusLine();
   DockPanel.SetDock(footer, Dock.Bottom);
   root.Children.Add(footer);
   root.Children.Add(new ScrollViewer {
    Content = body,
    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
   });
   Content = root;
   RebuildBody();
   PreviewKeyDown += OnKeyDown;
  }

  void OnKeyDown(object sender, KeyEventArgs e) {
   bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
   if (ctrl && e.Key == Key.F) {
    if (search != null) { search.Focus(); search.SelectAll(); }
    e.Handled = true;
   } else if (e.Key == Key.Escape && search != null && search.IsKeyboardFocusWithin && filter.Length > 0) {
    search.Text = "";
    e.Handled = true;
   }
  }

  // ----- Header --------------------------------------------------------------
  FrameworkElement BuildHeader() {
   var dock = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
   // Icon vector: mui ten xoay (reload) va banh rang (settings), khong phu thuoc font Unicode.
   var reload = PaletteTheme.MakeHeaderVectorButton(
    "M12,4 A8,8 0 1 0 19.5,14 M12,1 V7 L16.5,4 Z",
    "Nạp lại Lisp và plugin (" + CadHost.ReloadCommand + ")",
    PaletteTheme.Brush(PaletteTheme.MutedText));
   reload.Click += (s, e) => ToolRunner.Run(CadHost.ReloadCommand, false);
   var settings = PaletteTheme.MakeHeaderVectorButton(
    "M12,8 A4,4 0 1 0 12,16 A4,4 0 1 0 12,8 M12,2 V5 M12,19 V22 M2,12 H5 M19,12 H22 M5,5 L7.2,7.2 M16.8,16.8 L19,19 M19,5 L16.8,7.2 M7.2,16.8 L5,19",
    "Cài đặt nạp lệnh (TGIRRSETTINGS)",
    PaletteTheme.Brush(PaletteTheme.MutedText));
   settings.Click += (s, e) => ToolRunner.Run("TGIRRSETTINGS", true);
   foreach (Button action in new[] { reload, settings }) {
    DockPanel.SetDock(action, Dock.Right);
    AutomationProperties.SetName(action, (string)action.ToolTip);
    dock.Children.Add(action);
   }
   dock.Children.Add(BuildSearchBox());
   return dock;
  }

  // ----- O tim lenh ----------------------------------------------------------
  FrameworkElement BuildSearchBox() {
   var box = new Border {
    Background = PaletteTheme.Brush(PaletteTheme.CardBg),
    BorderBrush = PaletteTheme.Brush(PaletteTheme.CardBorder),
    BorderThickness = new Thickness(1),
    CornerRadius = new CornerRadius(4),
    Padding = new Thickness(6, 3, 6, 3),
    Height = 30
   };
   var grid = new Grid();
   grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
   grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

   var glass = PaletteTheme.MakeVectorPath(
    "M10,3 A7,7 0 1 0 10,17 A7,7 0 1 0 10,3 M15.2,15.2 L20,20",
    PaletteTheme.Brush(PaletteTheme.DimText), 12, false);
   glass.Margin = new Thickness(0, 0, 6, 0);
   Grid.SetColumn(glass, 0);
   grid.Children.Add(glass);

   search = new TextBox {
    Background = Brushes.Transparent,
    Foreground = PaletteTheme.Brush(PaletteTheme.MainText),
    CaretBrush = PaletteTheme.Brush(PaletteTheme.MainText),
    BorderThickness = new Thickness(0),
    FontSize = 11.5,
    VerticalContentAlignment = VerticalAlignment.Center,
    AcceptsReturn = false
   };
   AutomationProperties.SetName(search, "Tìm lệnh");
   hint = new TextBlock {
    Text = "Tìm lệnh · Ctrl+F",
    FontSize = 11.5,
    Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
    IsHitTestVisible = false,
    VerticalAlignment = VerticalAlignment.Center
   };
   var stack = new Grid();
   stack.Children.Add(search);
   stack.Children.Add(hint);
   Grid.SetColumn(stack, 1);
   grid.Children.Add(stack);

   search.TextChanged += (s, e) => {
    filter = (search.Text ?? "").Trim();
    UpdateHint();
    RebuildBody();
   };
   search.GotKeyboardFocus += (s, e) => UpdateHint();
   search.LostKeyboardFocus += (s, e) => UpdateHint();
   search.PreviewKeyDown += (s, e) => {
    if (e.Key == Key.Enter) { RunFirstMatch(); e.Handled = true; }
   };
   UpdateHint();

   box.Child = grid;
   return box;
  }

  void UpdateHint() {
   if (hint == null || search == null) return;
   hint.Visibility = (search.Text.Length == 0 && !search.IsKeyboardFocusWithin)
    ? Visibility.Visible : Visibility.Collapsed;
  }

  void RunFirstMatch() {
   foreach (TgToolInfo t in TgToolCatalog.ForHost(host)) {
    if (Matches(t)) { ToolChip.RunTool(t); return; }
   }
  }

  // ----- Body theo catalog ---------------------------------------------------
  bool Matches(TgToolInfo t) {
   if (filter.Length == 0) return true;
   string q = filter.ToLowerInvariant();
   if (t.Id.ToLowerInvariant().Contains(q)) return true;
   if (t.Label != null && t.Label.ToLowerInvariant().Contains(q)) return true;
   if (t.TipTitle != null && t.TipTitle.ToLowerInvariant().Contains(q)) return true;
   if (t.TipDesc != null && t.TipDesc.ToLowerInvariant().Contains(q)) return true;
   foreach (string alias in t.Aliases) {
    if (!string.IsNullOrEmpty(alias) && alias.ToLowerInvariant().Contains(q)) return true;
   }
   return false;
  }

  void RebuildBody() {
   rebuilding = true;
   body.Children.Clear();
   resultCount = 0;
   foreach (string key in TgToolCatalog.GroupKeys(host)) {
    TgToolInfo[] all = TgToolCatalog.ForGroup(host, key);
    var visible = new List<TgToolInfo>();
    foreach (TgToolInfo t in all) if (Matches(t)) visible.Add(t);
    if (visible.Count == 0) continue;
    resultCount += visible.Count;
    bool isOpen = filter.Length > 0 || !collapsed.Contains(key);
    body.Children.Add(BuildGroup(key, all[0].GroupTitle, PaletteTheme.Accent(all[0].Accent), visible, isOpen));
   }
   if (body.Children.Count == 0) {
    body.Children.Add(new TextBlock {
     Text = "Không tìm thấy lệnh nào khớp \u201c" + filter + "\u201d. Xoá ô tìm để xem đủ danh mục.",
     Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
     FontSize = 11,
     TextWrapping = TextWrapping.Wrap,
     Margin = new Thickness(4, 2, 4, 6)
    });
   }
   rebuilding = false;
   ResetStatus();
  }

  Button Chip(TgToolInfo tool) {
   var b = ToolChip.Create(tool);
   b.MouseEnter += (s, e) => ShowToolStatus(tool);
   b.MouseLeave += (s, e) => ResetStatus();
   return b;
  }

  void ShowToolStatus(TgToolInfo tool) {
   if (status == null || rebuilding) return;
   string line = tool.Cmd + " \u2014 " + ToolChip.ShortUsage(tool);
   if (tool.RequiresSelection) line += "  \u2022  nên chọn trước đối tượng";
   status.Text = line;
  }

  FrameworkElement BuildGroup(string key, string title, Color accent, List<TgToolInfo> tools, bool isOpen) {
   var card = new Border {
    Background = PaletteTheme.Brush(PaletteTheme.CardBg),
    BorderBrush = PaletteTheme.Brush(PaletteTheme.CardBorder),
    BorderThickness = new Thickness(1),
    CornerRadius = new CornerRadius(5),
    Padding = new Thickness(7, 3, 3, 3),
    Margin = new Thickness(0, 0, 0, 4)
   };
   var panel = new StackPanel();

   var header = new Button {
    Template = PaletteTheme.ChipTemplate,
    Background = Brushes.Transparent,
    BorderBrush = Brushes.Transparent,
    BorderThickness = new Thickness(0),
    Padding = new Thickness(1, 2, 1, 3),
    Cursor = Cursors.Hand,
    HorizontalContentAlignment = HorizontalAlignment.Left,
    FocusVisualStyle = null,
    ToolTip = isOpen ? "Thu gọn nhóm này" : "Mở rộng nhóm này"
   };
   var headerRow = new StackPanel { Orientation = Orientation.Horizontal };
   var chevron = PaletteTheme.MakeVectorPath(
    isOpen ? "M2,3 L6,7 L10,3" : "M4,2 L8,6 L4,10",
    PaletteTheme.Brush(PaletteTheme.DimText), 8, false);
   chevron.Margin = new Thickness(0, 0, 5, 0);
   headerRow.Children.Add(chevron);
   headerRow.Children.Add(new TextBlock {
    Text = title,
    FontSize = 10.5,
    FontWeight = FontWeights.SemiBold,
    Foreground = new SolidColorBrush(accent),
    VerticalAlignment = VerticalAlignment.Center
   });
   headerRow.Children.Add(new TextBlock {
    Text = " (" + tools.Count + ")",
    FontSize = 10,
    Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
    VerticalAlignment = VerticalAlignment.Center
   });
   header.Content = headerRow;
   header.Click += (s, e) => {
    if (collapsed.Contains(key)) collapsed.Remove(key);
    else collapsed.Add(key);
    GroupCollapseStore.Save(collapsed);
    RebuildBody();
   };
   panel.Children.Add(header);

   var groupBody = new WrapPanel {
    Orientation = Orientation.Horizontal,
    Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed,
    Margin = new Thickness(0, 2, 0, 0)
   };
   foreach (TgToolInfo tool in tools) {
    Button b = Chip(tool);
    b.Margin = new Thickness(0, 0, 3, 2);
    groupBody.Children.Add(b);
   }
   panel.Children.Add(groupBody);
   card.Child = panel;
   return card;
  }

  // ----- Dong trang thai -----------------------------------------------------
  FrameworkElement BuildStatusLine() {
   status = new TextBlock {
    Text = " ",
    Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
    FontSize = 10.5,
    TextTrimming = TextTrimming.CharacterEllipsis,
    TextWrapping = TextWrapping.NoWrap,
    Margin = new Thickness(0, 2, 0, 2)
   };
   return status;
  }

  void ResetStatus() {
   if (status == null || rebuilding) return;
   status.Text = resultCount + (filter.Length == 0 ? " lệnh" : " lệnh phù hợp");
  }
 }
}
