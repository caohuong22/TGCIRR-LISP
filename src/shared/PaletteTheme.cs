using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Design system dark + style dung chung cho palette, tooltip va toan bo hop thoai WPF.
 /// File nay khong dung API CAD nen duoc dung chung cho ca 3 host.
 /// </summary>
 internal static class PaletteTheme {
  internal static readonly Color BgDark = Color.FromRgb(24, 32, 43);
  internal static readonly Color CardBg = Color.FromRgb(30, 41, 54);
  internal static readonly Color CardBorder = Color.FromRgb(46, 61, 79);
  internal static readonly Color BtnNormalBg = Color.FromRgb(36, 49, 66);
  internal static readonly Color BtnHoverBg = Color.FromRgb(48, 65, 88);
  internal static readonly Color BtnBorder = Color.FromRgb(50, 68, 90);
  internal static readonly Color MutedText = Color.FromRgb(157, 174, 192);
  internal static readonly Color DimText = Color.FromRgb(178, 194, 210);
  internal static readonly Color MainText = Color.FromRgb(240, 244, 248);
  internal static readonly Color BoxBg = Color.FromRgb(22, 30, 41);
  internal static readonly Color BoxBorder = Color.FromRgb(96, 118, 145);
  internal static readonly Color GridLines = Color.FromRgb(52, 66, 86);
  internal static readonly Color HeaderBg = Color.FromRgb(38, 50, 66);
  internal static readonly Color SelectionBg = Color.FromRgb(38, 79, 120);
  internal static readonly Color SecondaryBtnBg = Color.FromRgb(52, 66, 86);
  internal static readonly Color ErrorText = Color.FromRgb(255, 138, 138);
  internal static readonly Color OkText = Color.FromRgb(126, 214, 150);
  internal static readonly Color WarnText = Color.FromRgb(255, 202, 86);
  internal static readonly Color Cyan = ToolIcons.Blue;
  internal static readonly Color Green = ToolIcons.Mint;
  internal static readonly Color Amber = ToolIcons.Sand;
  internal static readonly Color AccentInk = Color.FromRgb(15, 23, 42);

  internal static Color Accent(TgToolAccent a) {
   switch (a) {
    case TgToolAccent.Green: return Green;
    case TgToolAccent.Amber: return Amber;
    default: return Cyan;
   }
  }

  internal static SolidColorBrush Brush(Color c) {
   var b = new SolidColorBrush(c);
   b.Freeze();
   return b;
  }

  internal static Brush Alpha(Color c, byte a) {
   var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
   b.Freeze();
   return b;
  }

  internal static readonly ControlTemplate ChipTemplate = CreateChipTemplate();
  internal static readonly ControlTemplate DialogButtonTemplate = BuildButtonTemplate();

  static ControlTemplate CreateChipTemplate() {
   var template = new ControlTemplate(typeof(Button));
   var border = new FrameworkElementFactory(typeof(Border));
   border.Name = "border";
   border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
   border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
   border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
   border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
   border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
   var cp = new FrameworkElementFactory(typeof(ContentPresenter));
   cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
   cp.SetValue(ContentPresenter.VerticalAlignmentProperty, new TemplateBindingExtension(Button.VerticalContentAlignmentProperty));
   border.AppendChild(cp);
   template.VisualTree = border;
   var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
   focus.Setters.Add(new Setter(Border.BorderBrushProperty, Brush(Cyan), "border"));
   focus.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1), "border"));
   template.Triggers.Add(focus);
   return template;
  }

  /// <summary>Template nut tu ve cho hop thoai (bo goc 4px, khong an theo theme native CAD).</summary>
  internal static ControlTemplate BuildButtonTemplate() {
   var border = new FrameworkElementFactory(typeof(Border));
   border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
   border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
   border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
   border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
   border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
   var cp = new FrameworkElementFactory(typeof(ContentPresenter));
   cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
   cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
   border.AppendChild(cp);
   return new ControlTemplate(typeof(Button)) { VisualTree = border };
  }

  internal static Button MakeHeaderButton(string text, string tip, Brush foreground) {
   return MakeHeaderButton((object)text, tip, foreground);
  }

  internal static Button MakeHeaderVectorButton(string pathData, string tip, Brush foreground) {
   var icon = MakeVectorPath(pathData, foreground, 14, false);
   return MakeHeaderButton(icon, tip, foreground);
  }

  static Button MakeHeaderButton(object content, string tip, Brush foreground) {
   var b = new Button {
    Template = ChipTemplate,
    Content = content,
    FontSize = 16,
    Width = 30,
    Height = 30,
    Margin = new Thickness(4, 0, 0, 0),
    Foreground = foreground,
    Background = Brush(Color.FromRgb(32, 43, 58)),
    BorderBrush = Brush(CardBorder),
    BorderThickness = new Thickness(1),
    Padding = new Thickness(0),
    Cursor = Cursors.Hand,
    ToolTip = tip,
    FocusVisualStyle = null
   };
   b.MouseEnter += (s, e) => {
    b.Foreground = Brushes.White;
    if (b.Content is Path p) p.Stroke = Brushes.White;
    b.BorderBrush = Brush(Cyan);
   };
   b.MouseLeave += (s, e) => {
    b.Foreground = foreground;
    if (b.Content is Path p) p.Stroke = foreground;
    b.BorderBrush = Brush(CardBorder);
   };
   return b;
  }

  /// <summary>Icon vector nho (khong phu thuoc font Unicode cua Windows) cho nut/header/tim kiem.</summary>
  internal static Path MakeVectorPath(string data, Brush brush, double size, bool filled) {
   return new Path {
    Data = Geometry.Parse(data),
    Width = size,
    Height = size,
    Stretch = Stretch.Uniform,
    Fill = filled ? brush : null,
    Stroke = filled ? null : brush,
    StrokeThickness = filled ? 0 : 1.7,
    StrokeStartLineCap = PenLineCap.Round,
    StrokeEndLineCap = PenLineCap.Round,
    StrokeLineJoin = PenLineJoin.Round,
    HorizontalAlignment = HorizontalAlignment.Center,
    VerticalAlignment = VerticalAlignment.Center,
    IsHitTestVisible = false
   };
  }

  internal static Button MakeButton(string text, bool accent = false) {
   var bg = Brush(accent ? Cyan : SecondaryBtnBg);
   var hover = Brush(accent ? Color.FromRgb(166, 215, 240) : Color.FromRgb(66, 84, 108));
   var b = new Button {
    Content = text,
    MinWidth = 90,
    Padding = new Thickness(12, 5, 12, 5),
    Margin = new Thickness(0, 0, 8, 0),
    FontSize = 12,
    Template = DialogButtonTemplate,
    Background = bg,
    Foreground = Brush(accent ? AccentInk : MainText),
    BorderBrush = Brush(accent ? Cyan : BoxBorder),
    BorderThickness = new Thickness(accent ? 0 : 1),
    FocusVisualStyle = null,
    Cursor = Cursors.Hand,
    FontWeight = accent ? FontWeights.SemiBold : FontWeights.Normal
   };
   b.MouseEnter += (s, e) => b.Background = hover;
   b.MouseLeave += (s, e) => b.Background = bg;
   return b;
  }

  internal static TextBlock MakeText(string text, double size, Color color, bool bold, Thickness margin) {
   return new TextBlock {
    Text = text,
    FontSize = size,
    FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
    Foreground = Brush(color),
    Margin = margin,
    TextWrapping = TextWrapping.Wrap
   };
  }

  internal static TextBlock MakeTitle(string text, Thickness? margin = null) {
   return new TextBlock {
    Text = text,
    FontSize = 15,
    FontWeight = FontWeights.SemiBold,
    Foreground = Brush(Cyan),
    Margin = margin ?? new Thickness(0, 0, 0, 4)
   };
  }

  internal static TextBlock MakeSubtitle(string text, Thickness? margin = null) {
   return new TextBlock {
    Text = text,
    FontSize = 11,
    Foreground = Brush(DimText),
    TextWrapping = TextWrapping.Wrap,
    Margin = margin ?? new Thickness(0, 0, 0, 10)
   };
  }

  internal static TextBlock MakeSectionHeader(string text, double topMargin = 8) {
   return new TextBlock {
    Text = text,
    FontSize = 11,
    FontWeight = FontWeights.SemiBold,
    Foreground = Brush(Cyan),
    Margin = new Thickness(0, topMargin, 0, 4)
   };
  }

  internal static TextBox MakeBox(string text = "", bool readOnly = false) {
   return new TextBox {
    Text = text ?? "",
    IsReadOnly = readOnly,
    FontSize = 12,
    Padding = new Thickness(6, 4, 6, 4),
    Margin = new Thickness(0, 2, 0, 6),
    Background = Brush(BoxBg),
    Foreground = Brush(MainText),
    BorderBrush = Brush(BoxBorder),
    BorderThickness = new Thickness(1),
    CaretBrush = Brush(MainText)
   };
  }

  /// <summary>Ap theme dark dong bo va phim Esc de dong cho mot cua so WPF (khong dung Application.Resources).</summary>
  internal static void ApplyDialogTheme(Window window, bool closeOnEscape = true) {
   if (window == null) return;
   window.Background = Brush(CardBg);
   window.Foreground = Brush(MainText);
   window.FontFamily = new FontFamily("Segoe UI");
   window.UseLayoutRounding = true;
   if (closeOnEscape) {
    // Dung bubbling KeyDown thay cho PreviewKeyDown de ComboBox/DataGrid nhan Esc truoc
    // (dong popup / huy sua o) roi moi thoat cua so khi khong con control nao xu ly.
    window.KeyDown += (s, e) => {
     if (!e.Handled && e.Key == Key.Escape) {
      e.Handled = true;
      window.Close();
     }
    };
   }

   var res = window.Resources;
   TrySetStyle(res, typeof(CheckBox), BuildCheckBoxStyle());
   TrySetStyle(res, typeof(RadioButton), BuildRadioButtonStyle());
   TrySetStyle(res, typeof(TextBox), XamlStyle(TextBoxXaml()));
   TrySetStyle(res, typeof(ComboBox), XamlStyle(ComboBoxXaml()));
   TrySetStyle(res, typeof(ComboBoxItem), XamlStyle(ComboBoxItemXaml()));
   TrySetStyle(res, typeof(Label), XamlStyle(LabelXaml()));
   TrySetStyle(res, typeof(GroupBox), XamlStyle(GroupBoxXaml()));
   TrySetStyle(res, typeof(ListBox), XamlStyle(ListBoxXaml(typeof(ListBox))));
   TrySetStyle(res, typeof(ListBoxItem), XamlStyle(ListItemXaml(typeof(ListBoxItem))));
   TrySetStyle(res, typeof(ListView), XamlStyle(ListBoxXaml(typeof(ListView))));
   TrySetStyle(res, typeof(ListViewItem), XamlStyle(ListItemXaml(typeof(ListViewItem))));
   TrySetStyle(res, typeof(GridViewColumnHeader), XamlStyle(GridViewHeaderXaml()));
   TrySetStyle(res, typeof(TabControl), XamlStyle(TabControlXaml()));
   TrySetStyle(res, typeof(TabItem), XamlStyle(TabItemXaml()));
   TrySetStyle(res, typeof(DataGridColumnHeader), XamlStyle(DataGridHeaderXaml()));
   TrySetStyle(res, typeof(DataGridCell), XamlStyle(DataGridCellXaml()));
   TrySetStyle(res, typeof(DataGridRow), XamlStyle(DataGridRowXaml()));
  }

  internal static Style BuildCheckBoxStyle() {
   var style = new Style(typeof(CheckBox));
   var panel = new FrameworkElementFactory(typeof(StackPanel));
   panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

   var box = new FrameworkElementFactory(typeof(Border));
   box.Name = "box";
   box.SetValue(Border.WidthProperty, 15.0);
   box.SetValue(Border.HeightProperty, 15.0);
   box.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
   box.SetValue(Border.BackgroundProperty, Brush(BoxBg));
   box.SetValue(Border.BorderBrushProperty, Brush(BoxBorder));
   box.SetValue(Border.BorderThicknessProperty, new Thickness(1));
   box.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

   var mark = new FrameworkElementFactory(typeof(Path));
   mark.Name = "mark";
   mark.SetValue(Path.DataProperty, Geometry.Parse("M2,5.5 L4.8,8.5 L10,2.5"));
   mark.SetValue(Path.StrokeProperty, Brush(AccentInk));
   mark.SetValue(Path.StrokeThicknessProperty, 1.9);
   mark.SetValue(Path.StrokeStartLineCapProperty, PenLineCap.Round);
   mark.SetValue(Path.StrokeEndLineCapProperty, PenLineCap.Round);
   mark.SetValue(Path.StrokeLineJoinProperty, PenLineJoin.Round);
   mark.SetValue(FrameworkElement.WidthProperty, 11.0);
   mark.SetValue(FrameworkElement.HeightProperty, 11.0);
   mark.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
   mark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
   mark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
   box.AppendChild(mark);
   panel.AppendChild(box);

   var content = new FrameworkElementFactory(typeof(ContentPresenter));
   content.SetValue(FrameworkElement.MarginProperty, new Thickness(7, 0, 0, 0));
   content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
   panel.AppendChild(content);

   var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = panel };
   var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
   on.Setters.Add(new Setter(Border.BackgroundProperty, Brush(Cyan), "box"));
   on.Setters.Add(new Setter(Border.BorderBrushProperty, Brush(Cyan), "box"));
   on.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "mark"));
   template.Triggers.Add(on);

   var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
   hover.Setters.Add(new Setter(Border.BorderBrushProperty, Brush(Cyan), "box"));
   template.Triggers.Add(hover);

   style.Setters.Add(new Setter(Control.ForegroundProperty, Brush(MainText)));
   style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
   style.Setters.Add(new Setter(Control.FocusVisualStyleProperty, null));
   style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0, 2, 0, 2)));
   style.Setters.Add(new Setter(Control.CursorProperty, Cursors.Hand));
   style.Setters.Add(new Setter(Control.TemplateProperty, template));
   return style;
  }

  internal static Style BuildRadioButtonStyle() {
   var style = new Style(typeof(RadioButton));
   var panel = new FrameworkElementFactory(typeof(StackPanel));
   panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

   var ring = new FrameworkElementFactory(typeof(Border));
   ring.Name = "ring";
   ring.SetValue(Border.WidthProperty, 15.0);
   ring.SetValue(Border.HeightProperty, 15.0);
   ring.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
   ring.SetValue(Border.BackgroundProperty, Brush(BoxBg));
   ring.SetValue(Border.BorderBrushProperty, Brush(BoxBorder));
   ring.SetValue(Border.BorderThicknessProperty, new Thickness(1));
   ring.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

   var dot = new FrameworkElementFactory(typeof(Ellipse));
   dot.Name = "dot";
   dot.SetValue(FrameworkElement.WidthProperty, 7.0);
   dot.SetValue(FrameworkElement.HeightProperty, 7.0);
   dot.SetValue(Shape.FillProperty, Brush(Cyan));
   dot.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
   dot.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
   dot.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
   ring.AppendChild(dot);
   panel.AppendChild(ring);

   var content = new FrameworkElementFactory(typeof(ContentPresenter));
   content.SetValue(FrameworkElement.MarginProperty, new Thickness(7, 0, 0, 0));
   content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
   panel.AppendChild(content);

   var template = new ControlTemplate(typeof(RadioButton)) { VisualTree = panel };
   var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
   on.Setters.Add(new Setter(Border.BorderBrushProperty, Brush(Cyan), "ring"));
   on.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "dot"));
   template.Triggers.Add(on);

   var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
   hover.Setters.Add(new Setter(Border.BorderBrushProperty, Brush(Cyan), "ring"));
   template.Triggers.Add(hover);

   style.Setters.Add(new Setter(Control.ForegroundProperty, Brush(MainText)));
   style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
   style.Setters.Add(new Setter(Control.FocusVisualStyleProperty, null));
   style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0, 2, 0, 2)));
   style.Setters.Add(new Setter(Control.CursorProperty, Cursors.Hand));
   style.Setters.Add(new Setter(Control.TemplateProperty, template));
   return style;
  }

  static void TrySetStyle(ResourceDictionary res, Type type, Style style) {
   if (type != null && style != null) res[type] = style;
  }

  static Style XamlStyle(string xaml) {
   if (string.IsNullOrEmpty(xaml)) return null;
   try { return XamlReader.Parse(xaml) as Style; }
   catch { return null; }
  }

  const string XamlNs = " xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'"
   + " xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

  static string TextBoxXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type TextBox}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + BoxBorder + "'/>"
    + "<Setter Property='BorderThickness' Value='1'/>"
    + "<Setter Property='Padding' Value='5,3,5,3'/>"
    + "<Setter Property='CaretBrush' Value='" + MainText + "'/>"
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

  static string ComboBoxItemXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type ComboBoxItem}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderThickness' Value='0'/>"
    + "<Setter Property='Padding' Value='6,4,6,4'/>"
    + "<Setter Property='HorizontalContentAlignment' Value='Left'/>"
    + "<Setter Property='FocusVisualStyle' Value='{x:Null}'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsHighlighted' Value='True'>"
    + "<Setter Property='Background' Value='" + HeaderBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "</Trigger>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }

  static string ComboBoxXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type ComboBox}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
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

  static string LabelXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type Label}'>"
    + "<Setter Property='Foreground' Value='" + DimText + "'/>"
    + "<Setter Property='Padding' Value='0,4,0,2'/>"
    + "</Style>";
  }

  static string GroupBoxXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type GroupBox}'>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "</Style>";
  }

  static string ListBoxXaml(Type targetType) {
   return "<Style" + XamlNs + " TargetType='{x:Type " + targetType.Name + "}'>"
    + "<Setter Property='Background' Value='" + BoxBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='1'/>"
    + "</Style>";
  }

  static string ListItemXaml(Type targetType) {
   return "<Style" + XamlNs + " TargetType='{x:Type " + targetType.Name + "}'>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='Padding' Value='4,3,4,3'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsMouseOver' Value='True'>"
    + "<Setter Property='Background' Value='" + HeaderBg + "'/>"
    + "</Trigger>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }

  static string GridViewHeaderXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type GridViewColumnHeader}'>"
    + "<Setter Property='Background' Value='" + HeaderBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='0,0,1,1'/>"
    + "<Setter Property='Padding' Value='6,4,6,4'/>"
    + "<Setter Property='FontWeight' Value='SemiBold'/>"
    + "</Style>";
  }

  static string TabControlXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type TabControl}'>"
    + "<Setter Property='Background' Value='" + BgDark + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='1'/>"
    + "</Style>";
  }

  static string TabItemXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type TabItem}'>"
    + "<Setter Property='Background' Value='" + CardBg + "'/>"
    + "<Setter Property='Foreground' Value='" + DimText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='Padding' Value='10,5,10,5'/>"
    + "<Setter Property='Template'><Setter.Value>"
    + "<ControlTemplate TargetType='{x:Type TabItem}'>"
    + "<Border x:Name='bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'"
    + " BorderThickness='1,1,1,0' CornerRadius='4,4,0,0' Margin='0,0,3,0' Padding='{TemplateBinding Padding}'>"
    + "<ContentPresenter ContentSource='Header' HorizontalAlignment='Center' VerticalAlignment='Center'/>"
    + "</Border>"
    + "<ControlTemplate.Triggers>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter TargetName='bd' Property='Background' Value='" + BgDark + "'/>"
    + "<Setter TargetName='bd' Property='BorderBrush' Value='" + Cyan + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='FontWeight' Value='SemiBold'/>"
    + "</Trigger>"
    + "</ControlTemplate.Triggers>"
    + "</ControlTemplate></Setter.Value></Setter>"
    + "</Style>";
  }

  static string DataGridHeaderXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type DataGridColumnHeader}'>"
    + "<Setter Property='Background' Value='" + HeaderBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='0,0,0,1'/>"
    + "<Setter Property='Padding' Value='6,4,6,4'/>"
    + "<Setter Property='FontWeight' Value='SemiBold'/>"
    + "<Setter Property='HorizontalContentAlignment' Value='Left'/>"
    + "<Setter Property='VerticalContentAlignment' Value='Center'/>"
    + "</Style>";
  }

  static string DataGridCellXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type DataGridCell}'>"
    + "<Setter Property='Background' Value='Transparent'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Setter Property='BorderBrush' Value='" + GridLines + "'/>"
    + "<Setter Property='BorderThickness' Value='0'/>"
    + "<Setter Property='Padding' Value='4,0,4,0'/>"
    + "<Setter Property='FocusVisualStyle' Value='{x:Null}'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }

  static string DataGridRowXaml() {
   return "<Style" + XamlNs + " TargetType='{x:Type DataGridRow}'>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "<Style.Triggers>"
    + "<Trigger Property='IsSelected' Value='True'>"
    + "<Setter Property='Background' Value='" + SelectionBg + "'/>"
    + "<Setter Property='Foreground' Value='" + MainText + "'/>"
    + "</Trigger>"
    + "</Style.Triggers>"
    + "</Style>";
  }
 }
}
