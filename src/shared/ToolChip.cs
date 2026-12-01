using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tgirrr.CadLisp {
 internal static class ToolChip {
  internal static Button Create(TgToolInfo tool) {
   Color accent = PaletteTheme.Accent(tool.Accent);
   var b = new Button {
    Template = PaletteTheme.ChipTemplate,
    Width = 38,
    Height = 38,
    Background = PaletteTheme.Brush(PaletteTheme.BtnNormalBg),
    BorderBrush = PaletteTheme.Brush(PaletteTheme.BtnBorder),
    BorderThickness = new Thickness(1),
    Padding = new Thickness(0),
    Cursor = Cursors.Hand,
    FocusVisualStyle = null,
    Tag = tool.Id
   };

   System.Windows.Automation.AutomationProperties.SetName(b, tool.Cmd + " — " + tool.Label);
   b.Content = new Image {
    Source = ToolIcons.For(tool.Icon, accent),
    Width = 26,
    Height = 26,
    Stretch = Stretch.Uniform,
    HorizontalAlignment = HorizontalAlignment.Center,
    VerticalAlignment = VerticalAlignment.Center,
    IsHitTestVisible = false
   };

   b.MouseEnter += (s, e) => {
    b.Background = PaletteTheme.Brush(PaletteTheme.BtnHoverBg);
    b.BorderBrush = new SolidColorBrush(accent);
   };
   b.MouseLeave += (s, e) => {
    b.Background = PaletteTheme.Brush(PaletteTheme.BtnNormalBg);
    b.BorderBrush = PaletteTheme.Brush(PaletteTheme.BtnBorder);
   };

   b.ToolTip = CreateToolTip(tool);
   b.Click += (s, e) => RunTool(tool);
   return b;
  }

  /// <summary>Gui lenh cua tool xuong CAD.</summary>
  internal static void RunTool(TgToolInfo tool) {
   if (!ToolRunner.Run(tool.Cmd, tool.KeepSelection)) {
    ToolRunner.Notify("Khong gui duoc lenh " + tool.Id + " - hay mo ban ve roi bam lai nut.");
   }
  }

  internal static ToolTip CreateToolTip(TgToolInfo tool) {
   Color accent = PaletteTheme.Accent(tool.Accent);
   var panel = new StackPanel { MaxWidth = 260 };
   // Hover chi hien ten lenh + cach dung ngan (yeu cau UI: nut chi co icon).
   string head = tool.Cmd;
   if (tool.Aliases != null && tool.Aliases.Length > 0) head += "  (" + string.Join(", ", tool.Aliases) + ")";
   panel.Children.Add(PaletteTheme.MakeText(head, 12, accent, true, new Thickness(0)));
   panel.Children.Add(PaletteTheme.MakeText(tool.TipDesc, 11, PaletteTheme.MainText, false, new Thickness(0, 3, 0, 0)));
   string usage = ShortUsage(tool);
   if (!string.IsNullOrEmpty(usage)) {
    panel.Children.Add(PaletteTheme.MakeText("Cách dùng: " + usage, 10.5, PaletteTheme.MutedText, false, new Thickness(0, 3, 0, 0)));
   }
   if (tool.RequiresSelection) {
    panel.Children.Add(PaletteTheme.MakeText("Chọn trước đối tượng rồi bấm nút", 10.5, PaletteTheme.DimText, false, new Thickness(0, 3, 0, 0)));
   }
   return new ToolTip {
    Background = PaletteTheme.Brush(PaletteTheme.BgDark),
    Foreground = PaletteTheme.Brush(PaletteTheme.MainText),
    BorderBrush = new SolidColorBrush(accent),
    BorderThickness = new Thickness(1),
    Padding = new Thickness(8, 6, 8, 7),
    Content = panel
   };
  }

  /// <summary>Cau cach dung ngan nhat (1 cau, toi da ~120 ky tu) cho tooltip va dong trang thai.</summary>
  internal static string ShortUsage(TgToolInfo tool) {
   string text = string.IsNullOrEmpty(tool.TipUsage) ? tool.TipDesc : tool.TipUsage;
   if (string.IsNullOrEmpty(text)) return "";
   int cut = text.IndexOf(". ");
   if (cut > 12) text = text.Substring(0, cut);
   text = text.Trim().TrimEnd('.');
   if (text.Length > 120) {
    text = text.Substring(0, 117);
    int space = text.LastIndexOf(' ');
    if (space > 60) text = text.Substring(0, space);
    text = text.TrimEnd(',', ';', ':') + "...";
   }
   return text;
  }
 }
}
