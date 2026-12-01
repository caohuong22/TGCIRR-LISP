using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Tgirrr.CadLisp
{
    public sealed class LinetypeWindow : Window
    {
        readonly TextBox name = Box("");
        readonly TextBox description = Box("");
        readonly TextBox dash = Box("15");
        readonly TextBox before = Box("2");
        readonly TextBox content = Box("");
        readonly TextBox style = Box("Standard");
        readonly TextBox y = Box("-1.32567");
        readonly TextBox scale = Box("2.5");
        readonly TextBox after = Box("19");
        readonly TextBox syntax = new TextBox();
        readonly CheckBox assign = Check("Chuyển đối tượng dùng nét cũ sang nét mới");
        readonly CheckBox selectedOnly = Check("Chỉ chuyển các đối tượng đang chọn");
        readonly RadioButton version = Radio("TẠO MỚI / TẠO PHIÊN BẢN _V2", true);
        readonly RadioButton overwrite = Radio("CẬP NHẬT NÉT CÙNG TÊN", false);
        readonly Canvas preview = new Canvas
        {
            Height = 205,
            Background = PaletteTheme.Brush(PaletteTheme.BoxBg),
            Margin = new Thickness(14, 8, 14, 14)
        };
        readonly TextBlock spacingNote = new TextBlock
        {
            Foreground = PaletteTheme.Brush(PaletteTheme.WarnText),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 4)
        };
        readonly CheckBox autoBalance = Check("Tự căn chữ cân giữa hai đoạn gạch (khoảng sau = khoảng trước + chiều dài chữ)");

        /// <summary>Chiều dài vùng chữ đo trong CAD (đơn vị bản vẽ); null nếu chưa đo được.</summary>
        double? measuredTextWidth;

        string path = LinetypeService.DefaultPath;
        internal string SavedName { get; private set; }
        string originalName = "";

        static Brush WindowBrush => PaletteTheme.Brush(PaletteTheme.CardBg);
        static Brush CardBrush => PaletteTheme.Brush(PaletteTheme.BgDark);
        static Brush FieldBrush => PaletteTheme.Brush(PaletteTheme.BoxBg);
        static Brush CyanBrush => PaletteTheme.Brush(PaletteTheme.Cyan);
        static Brush MutedBrush => PaletteTheme.Brush(PaletteTheme.MutedText);

        public LinetypeWindow()
        {
            Title = "TGIRR — Tạo và chỉnh sửa nét vẽ";
            Width = 860;
            Height = 790;
            MinWidth = 760;
            MinHeight = 680;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            PaletteTheme.ApplyDialogTheme(this);

            var page = new StackPanel { Margin = new Thickness(20) };
            var scroll = new ScrollViewer
            {
                Content = page,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            Content = scroll;

            page.Children.Add(new TextBlock
            {
                Text = "TẠO NÉT VẼ CÓ CHỮ",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = CyanBrush
            });
            page.Children.Add(new TextBlock
            {
                Text = "Tạo nét mới, chọn nét có sẵn hoặc sửa nét đang dùng trong bản vẽ. Xem trước cập nhật ngay.",
                Foreground = MutedBrush,
                Margin = new Thickness(0, 3, 0, 14)
            });

            var columns = new Grid();
            columns.ColumnDefinitions.Add(new ColumnDefinition());
            columns.ColumnDefinitions.Add(new ColumnDefinition());
            page.Children.Add(columns);

            var information = Card("1  THÔNG TIN NÉT");
            AddField(information, "Tên nét *", name, "VD: NET_CAP_NUOC");
            AddField(information, "Mô tả", description, "VD: --- CẤP NƯỚC ---");
            information.Children.Add(new TextBlock
            {
                Text = "XEM TRƯỚC NÉT",
                Foreground = CyanBrush,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(14, 8, 14, 0)
            });
            information.Children.Add(preview);
            columns.Children.Add(information);

            var geometry = Card("2  HÌNH HỌC VÀ CHỮ");
            Grid.SetColumn(geometry, 1);
            geometry.Margin = new Thickness(7, 0, 0, 0);
            AddField(geometry, "Chiều dài đoạn gạch", dash, null);
            AddField(geometry, "Khoảng trống trước chữ", before, null);
            AddField(geometry, "Chữ hiển thị trên nét", content, "VD: CẤP NƯỚC");
            geometry.Children.Add(spacingNote);
            geometry.Children.Add(autoBalance);
            geometry.Children.Add(Button("Áp dụng khoảng cách đẹp", ApplySpacing, false));

            var detailGrid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            detailGrid.ColumnDefinitions.Add(new ColumnDefinition());
            detailGrid.ColumnDefinitions.Add(new ColumnDefinition());
            var detailLeft = new StackPanel { Margin = new Thickness(0, 0, 5, 0) };
            var detailRight = new StackPanel { Margin = new Thickness(5, 0, 0, 0) };
            Grid.SetColumn(detailRight, 1);
            AddField(detailLeft, "Text Style", style, null);
            AddField(detailLeft, "Độ lệch Y", y, null);
            AddField(detailRight, "Tỷ lệ chữ", scale, null);
            AddField(detailRight, "Khoảng trống sau chữ", after, null);
            detailGrid.Children.Add(detailLeft);
            detailGrid.Children.Add(detailRight);
            geometry.Children.Add(detailGrid);
            columns.Children.Add(geometry);

            var output = Card("3  LƯU VÀ ÁP DỤNG");
            output.Margin = new Thickness(0, 12, 0, 0);
            page.Children.Add(output);

            var modes = new Grid();
            modes.ColumnDefinitions.Add(new ColumnDefinition());
            modes.ColumnDefinitions.Add(new ColumnDefinition());
            var modeLeft = new StackPanel();
            modeLeft.Children.Add(version);
            modeLeft.Children.Add(overwrite);
            var modeRight = new StackPanel();
            modeRight.Children.Add(assign);
            modeRight.Children.Add(selectedOnly);
            Grid.SetColumn(modeRight, 1);
            modes.Children.Add(modeLeft);
            modes.Children.Add(modeRight);
            output.Children.Add(modes);

            var fileActions = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) };
            fileActions.Children.Add(Button("1. CHỌN NÉT TỪ FILE LIN", LoadFile, false));
            fileActions.Children.Add(Button("2. CHỌN NÉT ĐANG DÙNG TRONG CAD", LoadDrawing, false));
            fileActions.Children.Add(Button("ĐỔI FILE LIN LƯU", Choose, false));
            fileActions.Children.Add(Button("Sao chép cú pháp", Copy, false));
            output.Children.Add(fileActions);

            var mainActions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            mainActions.Children.Add(Button("LƯU / NẠP NÉT VÀO CAD", Create, true));
            mainActions.Children.Add(Button("Đóng", (s, e) => Close(), false));
            output.Children.Add(mainActions);


            syntax.IsReadOnly = true;
            syntax.Height = 62;
            syntax.TextWrapping = TextWrapping.Wrap;
            syntax.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            syntax.Background = PaletteTheme.Brush(PaletteTheme.BoxBg);
            syntax.Foreground = PaletteTheme.Brush(PaletteTheme.MainText);
            syntax.BorderBrush = PaletteTheme.Brush(PaletteTheme.BoxBorder);
            syntax.Padding = new Thickness(9);
            page.Children.Add(syntax);

            foreach (var box in new[] { name, description, dash, before, content, style, y, scale, after })
                box.TextChanged += (s, e) => RefreshView();
            autoBalance.IsChecked = true;
            autoBalance.Checked += (s, e) => RefreshView();
            preview.SizeChanged += (s, e) => RefreshView();
            Loaded += (s, e) => RefreshView();
        }

        static TextBox Box(string value)
        {
            return new TextBox
            {
                Text = value,
                Margin = new Thickness(0, 3, 0, 8),
                Padding = new Thickness(8, 6, 8, 6),
                Background = FieldBrush,
                Foreground = PaletteTheme.Brush(PaletteTheme.MainText),
                BorderBrush = PaletteTheme.Brush(PaletteTheme.BoxBorder),
                CaretBrush = PaletteTheme.Brush(PaletteTheme.MainText)
            };
        }

        static CheckBox Check(string text)
        {
            return new CheckBox
            {
                Content = text,
                Margin = new Thickness(0, 4, 10, 4)
            };
        }

        static RadioButton Radio(string text, bool selected)
        {
            return new RadioButton
            {
                Content = text,
                IsChecked = selected,
                Margin = new Thickness(0, 4, 10, 4)
            };
        }

        static StackPanel Card(string title)
        {
            var panel = new StackPanel
            {
                Background = CardBrush,
                Margin = new Thickness(0, 0, 7, 0)
            };
            panel.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = CyanBrush,
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Margin = new Thickness(14, 14, 14, 10)
            });
            return panel;
        }

        static void AddField(Panel panel, string label, TextBox field, string hint)
        {
            panel.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = PaletteTheme.Brush(PaletteTheme.DimText),
                FontWeight = FontWeights.SemiBold
            });

            if (string.IsNullOrWhiteSpace(hint))
            {
                panel.Children.Add(field);
                return;
            }

            var holder = new Grid();
            var placeholder = new TextBlock
            {
                Text = hint,
                Foreground = MutedBrush,
                FontStyle = FontStyles.Italic,
                Margin = new Thickness(10, 9, 0, 0),
                IsHitTestVisible = false
            };
            holder.Children.Add(field);
            holder.Children.Add(placeholder);
            Action update = () => placeholder.Visibility = string.IsNullOrEmpty(field.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
            field.TextChanged += (s, e) => update();
            update();
            panel.Children.Add(holder);
        }

        static Button Button(string text, RoutedEventHandler handler, bool primary)
        {
            var button = PaletteTheme.MakeButton(text, primary);
            button.Margin = new Thickness(0, 5, 8, 2);
            button.Padding = primary ? new Thickness(18, 9, 18, 9) : new Thickness(11, 7, 11, 7);
            button.Click += handler;
            return button;
        }

        double N(TextBox box, string label)
        {
            double value;
            if (!double.TryParse(box.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                throw new InvalidOperationException(label + " không hợp lệ.");
            return value;
        }

        string Def()
        {
            return LinetypeService.Definition(
                name.Text.Trim(), description.Text.Trim(), N(dash, "Đoạn gạch"),
                N(before, "Khoảng trước"), content.Text, style.Text.Trim(),
                N(y, "Độ lệch Y"), N(scale, "Tỷ lệ chữ"), N(after, "Khoảng sau"));
        }

        void RefreshView()
        {
            try
            {
                var dashLength = Math.Abs(N(dash, "Đoạn gạch"));
                var gapBefore = Math.Abs(N(before, "Khoảng trước"));
                var gapAfter = Math.Abs(N(after, "Khoảng sau"));
                var textScale = Math.Abs(N(scale, "Tỷ lệ chữ"));
                var yOffset = N(y, "Độ lệch Y");
                var displayTextForMeasure = content.Text ?? "";
                double labelCenterY;
                measuredTextWidth = MeasureTextInCad(displayTextForMeasure, style.Text.Trim(), textScale, out labelCenterY);
                if (autoBalance.IsChecked == true && !string.IsNullOrWhiteSpace(displayTextForMeasure) && measuredTextWidth.HasValue)
                {
                    // Trong file LIN phần tử chữ KHÔNG chiếm chiều dài chu kỳ: khoảng trống
                    // dành cho chữ chính là "khoảng trống sau chữ". Chữ cân giữa hai đoạn
                    // gạch khi: khoảng sau = khoảng trước + chiều dài vùng chữ.
                    var bal = (gapBefore + measuredTextWidth.Value).ToString("0.###", CultureInfo.InvariantCulture);
                    var center = (-labelCenterY).ToString("0.###", CultureInfo.InvariantCulture);
                    if (y.Text.Replace(',', '.') != center) y.Text = center;
                    yOffset = -labelCenterY;
                    gapAfter = gapBefore + measuredTextWidth.Value;
                    if (after.Text.Replace(',', '.') != bal) after.Text = bal;
                }
                var suggested = dashLength + 2 * gapBefore + (measuredTextWidth ?? 0.0);
                spacingNote.Text = measuredTextWidth.HasValue
                    ? "Vùng chữ đo trong CAD dài " + measuredTextWidth.Value.ToString("0.###") +
                      " • Chữ cân giữa hai đoạn gạch khi khoảng sau = khoảng trước + chiều dài chữ (chu kỳ: " +
                      suggested.ToString("0.###") + ")."
                    : (string.IsNullOrWhiteSpace(displayTextForMeasure)
                        ? "Gợi ý khoảng sau: " + dashLength.ToString("0.###") + " + 2 × " + gapBefore.ToString("0.###") + " = " + (dashLength + 2 * gapBefore).ToString("0.###")
                        : "Không đo được vùng chữ trong CAD — kiểm tra Text Style '" + style.Text.Trim() + "' và tỷ lệ chữ.");
                if (measuredTextWidth.HasValue && !string.IsNullOrWhiteSpace(displayTextForMeasure)
                    && gapAfter + 1e-9 < gapBefore + measuredTextWidth.Value)
                    spacingNote.Text += " • CẢNH BÁO: khoảng sau (" + gapAfter.ToString("0.###") +
                        ") nhỏ hơn khoảng trước + chiều dài chữ (" + (gapBefore + measuredTextWidth.Value).ToString("0.###") +
                        ") → đoạn gạch kế tiếp sẽ đè lên chữ.";

                syntax.Text = string.IsNullOrWhiteSpace(name.Text)
                    ? "Nhập Tên nét để xem cú pháp LIN hoàn chỉnh."
                    : Def();
                preview.Children.Clear();

                var previewWidth = preview.ActualWidth;
                if (previewWidth <= 40) previewWidth = 780;
                var left = 18.0;
                var right = previewWidth - 18.0;
                var centerY = preview.ActualHeight > 0 ? preview.ActualHeight / 2.0 : 56.0;
                var displayText = content.Text ?? "";

                // Đo chữ ở đơn vị tương đối trước, sau đó cùng quy đổi mọi thành phần
                // để ba chu kỳ LIN vừa khung xem trước và vẫn giữ đúng tỷ lệ với nhau.
                // Mô phỏng đúng ngữ nghĩa file LIN: phần tử chữ KHÔNG chiếm chiều dài
                // chu kỳ; khoảng trống chữ nằm trong "khoảng trống sau chữ".
                var cycleUnits = dashLength + gapBefore + gapAfter;
                if (cycleUnits <= 0.000001)
                    throw new InvalidOperationException("Tổng chiều dài một chu kỳ nét phải lớn hơn 0.");

                const int visibleCycles = 3;
                var pixelsPerUnit = (right - left) / (cycleUnits * visibleCycles);
                var fmt1 = new FormattedText(displayText, CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 1.0, Brushes.White, 1.0);
                var widthPerFontUnit = string.IsNullOrWhiteSpace(displayText) ? 0.0 : fmt1.WidthIncludingTrailingWhitespace;
                var desiredUnits = measuredTextWidth ?? (textScale * widthPerFontUnit);
                var fontPixels = widthPerFontUnit > 1e-9 ? desiredUnits * pixelsPerUnit / widthPerFontUnit : 8.0;
                if (fontPixels < 4) fontPixels = 4;
                var textPreview = new FormattedText(displayText, CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), fontPixels, Brushes.White, 1.0);
                var baselineY = centerY - textPreview.Baseline - yOffset * pixelsPerUnit;

                var x = left;
                for (var cycle = 0; cycle < visibleCycles && x < right; cycle++)
                {
                    var dashEnd = Math.Min(x + dashLength * pixelsPerUnit, right);
                    if (dashEnd > x)
                    {
                        preview.Children.Add(new System.Windows.Shapes.Line
                        {
                            X1 = x,
                            Y1 = centerY,
                            X2 = dashEnd,
                            Y2 = centerY,
                            Stroke = CyanBrush,
                            StrokeThickness = 2
                        });
                    }

                    var textX = dashEnd + gapBefore * pixelsPerUnit;
                    if (!string.IsNullOrWhiteSpace(displayText) && textX < right)
                    {
                        var textBlock = new TextBlock
                        {
                            Text = displayText,
                            Foreground = Brushes.White,
                            FontFamily = new FontFamily("Segoe UI"),
                            FontSize = fontPixels,
                            LineHeight = fontPixels,
                            Padding = new Thickness(0)
                        };
                        Canvas.SetLeft(textBlock, textX);
                        Canvas.SetTop(textBlock, baselineY);
                        preview.Children.Add(textBlock);
                    }
                    // Chữ KHÔNG chiếm chiều dài chu kỳ: chu kỳ kế bắt đầu sau gapAfter.
                    x = dashEnd + (gapBefore + gapAfter) * pixelsPerUnit;
                }

                var dimensions = new TextBlock
                {
                    Text = "Gạch " + dashLength.ToString("0.###") +
                        "  •  Trước " + gapBefore.ToString("0.###") +
                        "  •  Chữ " + (string.IsNullOrWhiteSpace(displayText) ? "(không có)" : displayText) +
                        "  •  Sau " + gapAfter.ToString("0.###"),
                    Foreground = MutedBrush,
                    FontSize = 11
                };
                Canvas.SetLeft(dimensions, left);
                Canvas.SetTop(dimensions, preview.ActualHeight > 0 ? preview.ActualHeight - 21 : 91);
                preview.Children.Add(dimensions);
            }
            catch
            {
                preview.Children.Clear();
                syntax.Text = "Vui lòng nhập các thông số hình học hợp lệ.";
                spacingNote.Text = "Nhập chiều dài đoạn gạch và khoảng trước để xem gợi ý.";
            }
        }

        void ApplySpacing(object sender, RoutedEventArgs e)
        {
            try
            {
                var text = content.Text ?? "";
                var textScale = Math.Abs(N(scale, "Tỷ lệ chữ"));
                double centerY;
                var width = MeasureTextInCad(text, style.Text.Trim(), textScale, out centerY);
                if (!string.IsNullOrWhiteSpace(text) && !width.HasValue)
                {
                    MessageBox.Show("Không đo được vùng chữ trong CAD. Kiểm tra Text Style và tỷ lệ chữ.", "Không thể căn khoảng cách");
                    return;
                }
                // Trong file LIN chữ không chiếm chiều dài chu kỳ: khoảng trống cho chữ
                // nằm trong "khoảng trống sau chữ". Chữ cân giữa hai đoạn gạch khi:
                // khoảng sau = khoảng trước + chiều dài vùng chữ.
                if (width.HasValue) y.Text = (-centerY).ToString("0.######", CultureInfo.InvariantCulture);
                var gap = Math.Abs(N(before, "Khoảng trước"));
                var newAfter = gap + (width ?? 0.0);
                after.Text = newAfter.ToString("0.###", CultureInfo.InvariantCulture);
                if (width.HasValue)
                    spacingNote.Text = "Đã căn: vùng chữ dài " + width.Value.ToString("0.###") +
                        ", khoảng sau = " + gap.ToString("0.###") + " + " + width.Value.ToString("0.###") +
                        " = " + newAfter.ToString("0.###") + " → chữ cân giữa hai đoạn gạch, gạch không đè chữ.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể tính khoảng cách");
            }
        }

        /// <summary>Đo chiều rộng vùng chữ theo đúng Text Style + tỷ lệ chữ trong bản vẽ.
        /// Dùng DBText tạm trong transaction bị hủy nên không để lại đối tượng và không vào undo.</summary>
        static double? MeasureTextInCad(string text, string styleName, double scale)
        {
            double centerY;
            return MeasureTextInCad(text, styleName, scale, out centerY);
        }

        static double? MeasureTextInCad(string text, string styleName, double scale, out double centerY)
        {
            centerY = 0;
            if (string.IsNullOrWhiteSpace(text) || scale <= 0) return null;
            try
            {
                var doc = CadApp.DocumentManager.MdiActiveDocument;
                if (doc == null) return null;
                using (doc.LockDocument())
                using (var tr = doc.TransactionManager.StartTransaction())
                {
                    var db = doc.Database;
                    var table = (CadDb.TextStyleTable)tr.GetObject(db.TextStyleTableId, CadDb.OpenMode.ForRead);
                    if (!table.Has(styleName)) return null;
                    var styleId = table[styleName];
                    var record = (CadDb.TextStyleTableRecord)tr.GetObject(styleId, CadDb.OpenMode.ForRead);
                    var ext = LinetypeService.MeasureLabel(record, text, scale);
                    centerY = (ext.MaxPoint.Y + ext.MinPoint.Y) * 0.5;
                    return ext.MaxPoint.X - ext.MinPoint.X;
                }
            }
            catch
            {
                return null;
            }
        }

        void Create(object sender, RoutedEventArgs e)
        {
            try
            {
                var doc = CadApp.DocumentManager.MdiActiveDocument;
                var requested = name.Text.Trim();
                if (string.IsNullOrWhiteSpace(requested))
                    throw new InvalidOperationException("Anh hãy nhập Tên nét trước khi tạo và nạp vào CAD.");

                var old = originalName == "" ? requested : originalName;
                var final = requested;
                var overwriteMode = overwrite.IsChecked == true;

                if (overwriteMode)
                {
                    final = old;
                    name.Text = final;
                    var affected = LinetypeService.AffectedLayers(doc, final);
                    if (MessageBox.Show(this, "Cập nhật nét " + final + " trong DWG và file LIN?\nLayer đang dùng: " +
                        (affected.Count == 0 ? "(không có)" : string.Join(", ", affected)) +
                        "\nCác đối tượng gán trực tiếp cũng sẽ dùng mẫu mới.", "TNET",
                        MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
                    LinetypeService.Update(doc, path, final, Def(), style.Text.Trim(), !string.IsNullOrWhiteSpace(content.Text), autoBalance.IsChecked == true);
                }
                else
                {
                    final = LinetypeService.NextName(doc, requested, path);
                    name.Text = final;
                    LinetypeService.Update(doc, path, final, Def(), style.Text.Trim(), !string.IsNullOrWhiteSpace(content.Text), autoBalance.IsChecked == true);
                    if (assign.IsChecked == true && !string.Equals(old, final, StringComparison.OrdinalIgnoreCase))
                        LinetypeService.ReplaceAssignments(doc, final, old, selectedOnly.IsChecked == true);
                }
                SavedName = final;
                doc.Editor.Regen();
                MessageBox.Show(this, "Đã lưu và nạp nét " + final + ".", "TNET");
                originalName = final;
                Close();
            }
            catch (CadRt.Exception ex)
            {
                MessageBox.Show("Lỗi " + CadHost.Name + ": " + ex.ErrorStatus + "\n" + ex.Message,
                    "Không thể chỉnh sửa nét", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể chỉnh sửa nét",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        internal void ApplyDef(LinetypeDefinition definition)
        {
            originalName = definition.Name;
            path = definition.SourcePath;
            name.Text = definition.Name;
            description.Text = definition.Description;
            dash.Text = definition.Dash.ToString(CultureInfo.InvariantCulture);
            before.Text = definition.Before.ToString(CultureInfo.InvariantCulture);
            content.Text = definition.Text ?? "";
            style.Text = definition.Style ?? "Standard";
            y.Text = definition.Y.ToString(CultureInfo.InvariantCulture);
            scale.Text = definition.Scale.ToString(CultureInfo.InvariantCulture);
            after.Text = definition.After.ToString(CultureInfo.InvariantCulture);
            // Nét nạp vào có khoảng sau quá nhỏ sẽ khiến gạch đè lên chữ: tự căn lại.
            var w = MeasureTextInCad(definition.Text ?? "", definition.Style ?? "Standard", Math.Abs(definition.Scale));
            if (w.HasValue && definition.After + 1e-9 < definition.Before + w.Value)
                after.Text = (definition.Before + w.Value).ToString("0.###", CultureInfo.InvariantCulture);
            RefreshView();
        }

        void LoadFile(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "AutoCAD Linetype (*.lin)|*.lin" };
            if (dialog.ShowDialog() == true)
                Pick(LinetypeService.Read(dialog.FileName), "Chọn nét từ file LIN");
        }

        void LoadDrawing(object sender, RoutedEventArgs e)
        {
            var doc = CadApp.DocumentManager.MdiActiveDocument;
            string typeName = null;
            using (doc.Editor.StartUserInteraction(new System.Windows.Interop.WindowInteropHelper(this).Handle))
            {
                var options = new CadEd.PromptEntityOptions(
                    "\nChọn Pline hoặc đối tượng có nét cần chỉnh sửa: ");
                var picked = doc.Editor.GetEntity(options);
                if (picked.Status != CadEd.PromptStatus.OK) return;

                using (doc.LockDocument())
                using (var transaction = doc.Database.TransactionManager.StartTransaction())
                {
                    var entity = transaction.GetObject(picked.ObjectId,
                        CadDb.OpenMode.ForRead) as
                        CadDb.Entity;
                    if (entity != null)
                    {
                        typeName = entity.Linetype;
                        if (typeName.Equals("ByLayer", StringComparison.OrdinalIgnoreCase))
                        {
                            var layers = (CadDb.LayerTable)transaction.GetObject(
                                doc.Database.LayerTableId, CadDb.OpenMode.ForRead);
                            var layer = (CadDb.LayerTableRecord)transaction.GetObject(
                                layers[entity.Layer], CadDb.OpenMode.ForRead);
                            var record = (CadDb.LinetypeTableRecord)transaction.GetObject(
                                layer.LinetypeObjectId, CadDb.OpenMode.ForRead);
                            typeName = record.Name;
                        }
                    }
                }
            }


            if (string.IsNullOrWhiteSpace(typeName) ||
                typeName.Equals("ByBlock", StringComparison.OrdinalIgnoreCase) ||
                typeName.Equals("Continuous", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "Đối tượng không có custom Linetype để chỉnh sửa (ByBlock hoặc Continuous). " +
                    "Hãy chọn nét từ file LIN.", "TGIRR", MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var found = LinetypeService.Read(path).FirstOrDefault(x =>
                string.Equals(x.Name, typeName, StringComparison.OrdinalIgnoreCase));
            if (found == null)
            {
                MessageBox.Show(
                    "Đã đọc được nét hiệu lực '" + typeName + "' nhưng không tìm thấy cú pháp trong file:\n" +
                    path + "\n\nHãy bấm Chọn nét từ file và chọn đúng file LIN nguồn.",
                    "TGIRR", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ApplyDef(found);
            MessageBox.Show("Đã nạp nét hiệu lực '" + typeName + "' lên form chỉnh sửa.", "TGIRR");
        }

        void Pick(System.Collections.Generic.List<LinetypeDefinition> definitions, string title)
        {
            if (definitions.Count == 0)
            {
                MessageBox.Show("Không tìm thấy định nghĩa nét phù hợp.");
                return;
            }

            var picker = new Window
            {
                Title = title,
                Width = 400,
                Height = 400,
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            PaletteTheme.ApplyDialogTheme(picker);
            var list = new ListBox
            {
                ItemsSource = definitions,
                Margin = new Thickness(10)
            };
            list.MouseDoubleClick += (s, e) =>
            {
                if (list.SelectedItem == null) return;
                ApplyDef((LinetypeDefinition)list.SelectedItem);
                picker.Close();
            };
            picker.Content = list;
            picker.ShowDialog();
        }

        void Choose(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "AutoCAD Linetype (*.lin)|*.lin",
                FileName = System.IO.Path.GetFileName(path)
            };
            if (dialog.ShowDialog() == true) path = dialog.FileName;
        }

        void Copy(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(name.Text))
            {
                MessageBox.Show("Anh hãy nhập Tên nét trước khi sao chép cú pháp.", "TGIRR");
                return;
            }
            Clipboard.SetText(Def());
        }
    }
}
