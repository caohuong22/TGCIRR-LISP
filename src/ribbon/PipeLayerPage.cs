using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
#if AUTOCAD
using Autodesk.AutoCAD.EditorInput;
#elif ZWCAD
using ZwSoft.ZwCAD.EditorInput;
#elif GSTARCAD
using Gssoft.Gscad.EditorInput;
#endif

namespace Tgirrr.CadLisp
{
    internal sealed partial class LayerManagerWindow
    {
        void AddPipePage()
        {
            var body = new DockPanel { Margin = new Thickness(8) };
            var inputs = new StackPanel();
            DockPanel.SetDock(inputs, Dock.Top);
            body.Children.Add(inputs);
            TextBox Field(string caption, string value)
            {
                inputs.Children.Add(new Label { Content = caption });
                var field = new TextBox { Text = value };
                inputs.Children.Add(field);
                return field;
            }
            var sizes = Field("Đường kính ống (mm)", "32, 40, 50, 63, 90");
            var layer = Field("Mẫu tên layer", "ỐNG-D{d}");
            var label = Field("Chữ trên nét", "D{d}");
            var color = Field("Màu ACI cho bộ ống (1–255)", "7");
            var actions = new WrapPanel();
            DockPanel.SetDock(actions, Dock.Bottom);
            body.Children.Add(actions);
            var preview = new ListBox();
            body.Children.Add(preview);
            List<LayerEntry> plan = null;
            void Refresh()
            {
                plan = null;
                try
                {
                    var rows = PipeLayers.Plan(sizes.Text, layer.Text, label.Text, color.Text);
                    var existing = new HashSet<string>(LinetypeService.DrawingNamesAll(doc), Names);
                    preview.ItemsSource = rows.Select(row => {
                        var old = drawn.FirstOrDefault(x => Names.Equals(x.Name, row.Name));
                        string change = old == null ? "Tạo layer" :
                            old.Color == row.Color && Names.Equals(old.Linetype, row.Linetype) ? "Giữ layer" :
                            "Cập nhật layer (trước: " + old.Color + ", " + old.Linetype + ")";
                        return change + "  ·  " + row.Name + "  ·  ACI " + row.Color + "  ·  " +
                            (existing.Contains(row.Linetype) ? "Dùng nét / sửa mẫu TGL cũ " : "Tạo nét ") + row.Linetype;
                    }).ToList();
                    plan = rows;
                }
                catch (Exception ex) { preview.ItemsSource = new[] { ex.Message }; }
            }
            foreach (var field in new[] { sizes, layer, label, color })
                field.TextChanged += (sender, args) => Refresh();
            Add(actions, "Áp dụng bộ ống", () => {
                if (plan == null) throw new InvalidOperationException("Kiểm tra lại các ô nhập.");
                using (doc.LockDocument()) PipeLayers.Apply(doc.Database, plan);
                doc.Editor.Regen();
                status.Text = "Đã áp dụng " + plan.Count + " cỡ ống.";
                Reload();
                Refresh();
            });
            Add(actions, "Chèn chú giải từ vùng chọn…", InsertPipeLegend);
            Add(actions, "Quản lý nét (TNET)…", () => {
                new LinetypeManager(doc) { Owner = this }.ShowDialog();
                Reload();
                Refresh();
            });
            var page = new TabItem { Header = "Bộ ống và chú giải", Content = body };
            tabs.Items.Add(page);
            page.GotKeyboardFocus += (sender, args) => {
                if (args.OriginalSource == page) Refresh();
            };
            tabs.SelectionChanged += (sender, args) => {
                if (args.OriginalSource == tabs && page.IsSelected) Refresh();
            };
        }

        void InsertPipeLegend()
        {
            var ed = doc.Editor;
            using (ed.StartUserInteraction(new WindowInteropHelper(this).Handle))
            {
                var selection = ed.GetSelection(new PromptSelectionOptions {
                    MessageForAdding = "\nChọn các tuyến ống hoặc quét vùng cần lập chú giải: "
                });
                if (selection.Status != PromptStatus.OK) return;
                using (doc.LockDocument())
                {
                    var layers = PipeLayers.UsedLayers(doc.Database, selection.Value.GetObjectIds());
                    if (layers.Count == 0) { status.Text = "Vùng chọn không có tuyến thuộc layer ống."; return; }
                    var point = ed.GetPoint("\nChọn điểm đặt dòng đầu của chú giải: ");
                    if (point.Status != PromptStatus.OK) return;
                    PipeLayers.Legend(doc.Database, layers, point.Value, ed.CurrentUserCoordinateSystem);
                    status.Text = "Đã chèn chú giải gồm " + layers.Count + " layer ống.";
                }
            }
        }
    }
}
