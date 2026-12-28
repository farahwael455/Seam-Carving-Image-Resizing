using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeamCarving
{
    // The bonus controls, kept apart from the template's own form code.
    public partial class MainForm
    {
        private readonly RadioButton rdoProtect = new RadioButton { Text = "Protect", AutoSize = true, Checked = true };
        private readonly RadioButton rdoRemove = new RadioButton { Text = "Remove", AutoSize = true };
        private readonly CheckBox chkForward = new CheckBox { Text = "Forward energy", AutoSize = true };
        private Mark[,] marks;
        private RGBPixel[,] markedImage;    // the image that the marks belong to
        private bool hasMarks, dragging;
        private Point dragStart, dragEnd;

        private void AddBonusControls()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = btnOpen.Height + 14, Padding = new Padding(8, 4, 0, 0) };
            Padding middle = new Padding(4, 8, 4, 0);
            Label caption = new Label { Text = "Bonus: drag on the left image to mark", AutoSize = true, Margin = new Padding(4, 10, 4, 0) };
            rdoProtect.Margin = rdoRemove.Margin = chkForward.Margin = middle;
            bar.Controls.AddRange(new Control[] {
                caption, rdoProtect, rdoRemove,
                BonusButton("Clear Marks", (s, e) => ClearMarks()),
                chkForward,
                BonusButton("Carve (Bonus)", (s, e) => CarveBonus()),
                BonusButton("Erase Marked", (s, e) => EraseMarked()),
                BonusButton("Optimal Order", (s, e) => CarveOptimalOrder()) });
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + bar.Height);
            Controls.Add(bar);

            picOriginal.MouseDown += (s, e) =>
            {
                if (originalImage == null || e.Button != MouseButtons.Left) return;
                dragging = true;
                dragStart = dragEnd = e.Location;
            };
            picOriginal.MouseMove += (s, e) => { if (dragging) { dragEnd = e.Location; picOriginal.Invalidate(); } };
            picOriginal.MouseUp += (s, e) => { if (dragging) { dragging = false; dragEnd = e.Location; AddMark(); } };
            picOriginal.Paint += (s, e) =>
            {
                if (!dragging) return;
                using (Pen pen = new Pen(rdoProtect.Checked ? Color.Lime : Color.Red, 2))
                    e.Graphics.DrawRectangle(pen, DragBox());
            };
        }

        private Button BonusButton(string text, EventHandler onClick)
        {
            Button button = new Button { Text = text, AutoSize = true, Height = btnOpen.Height - 4, UseVisualStyleBackColor = true };
            button.Click += onClick;
            return button;
        }

        // ------------------------------------------------------------ marks

        private Rectangle DragBox()
        {
            return Rectangle.FromLTRB(Math.Min(dragStart.X, dragEnd.X), Math.Min(dragStart.Y, dragEnd.Y),
                                      Math.Max(dragStart.X, dragEnd.X), Math.Max(dragStart.Y, dragEnd.Y));
        }

        // The picture is zoomed and centred in its box, so the drag is converted to pixels.
        private Rectangle DragInPixels()
        {
            int width = ImageOperations.GetWidth(originalImage), height = ImageOperations.GetHeight(originalImage);
            Size box = picOriginal.ClientSize;
            double zoom = Math.Min((double)box.Width / width, (double)box.Height / height);
            double offsetX = (box.Width - width * zoom) / 2, offsetY = (box.Height - height * zoom) / 2;
            Rectangle drag = DragBox();
            Rectangle pixels = Rectangle.FromLTRB(
                (int)Math.Floor((drag.Left - offsetX) / zoom), (int)Math.Floor((drag.Top - offsetY) / zoom),
                (int)Math.Floor((drag.Right - offsetX) / zoom) + 1, (int)Math.Floor((drag.Bottom - offsetY) / zoom) + 1);
            pixels.Intersect(new Rectangle(0, 0, width, height));
            return pixels;
        }

        private void AddMark()
        {
            StartMarksForLoadedImage();
            Rectangle area = DragInPixels();
            for (int y = area.Top; y < area.Bottom; y++)
                for (int x = area.Left; x < area.Right; x++)
                    marks[y, x] = rdoProtect.Checked ? Mark.Protect : Mark.Remove;
            hasMarks |= area.Width > 0 && area.Height > 0;
            ShowMarks();
        }

        // Marks drawn on a previously loaded image are dropped.
        private void StartMarksForLoadedImage()
        {
            if (markedImage == originalImage) return;
            markedImage = originalImage;
            marks = new Mark[ImageOperations.GetHeight(originalImage), ImageOperations.GetWidth(originalImage)];
            hasMarks = false;
        }

        private void ClearMarks()
        {
            if (originalImage == null) return;
            markedImage = null;
            StartMarksForLoadedImage();
            ShowMarks();
        }

        private void ShowMarks()
        {
            RGBPixel[,] view = (RGBPixel[,])originalImage.Clone();
            for (int y = 0; y < view.GetLength(0); y++)
                for (int x = 0; x < view.GetLength(1); x++)
                {
                    if (marks[y, x] == Mark.None) continue;
                    RGBPixel p = view[y, x];
                    view[y, x] = marks[y, x] == Mark.Protect
                        ? new RGBPixel((byte)(p.red / 2), (byte)(p.green / 2 + 110), (byte)(p.blue / 2))
                        : new RGBPixel((byte)(p.red / 2 + 127), (byte)(p.green / 2), (byte)(p.blue / 2));
                }
            ImageOperations.DisplayImage(view, picOriginal);
        }

        // ------------------------------------------------------------ operations (always from the loaded image)

        private async void CarveBonus()
        {
            if (!ReadyForBonus()) return;
            int w = (int)numTargetWidth.Value, h = (int)numTargetHeight.Value;
            bool forward = chkForward.Checked;
            RGBPixel[,] image = originalImage;
            Mark[,] use = hasMarks ? marks : null;
            await Carve(forward ? "Forward energy" : "DP with marks", () => BonusAlgorithms.Resize(image, use, w, h, forward));
        }

        private async void EraseMarked()
        {
            if (!ReadyForBonus()) return;
            bool forward = chkForward.Checked;
            RGBPixel[,] image = originalImage;
            Mark[,] use = marks;
            await Carve("Erase marked", () => BonusAlgorithms.EraseMarked(image, use, forward));
        }

        private async void CarveOptimalOrder()
        {
            if (!ReadyForBonus()) return;
            int w = (int)numTargetWidth.Value, h = (int)numTargetHeight.Value;
            RGBPixel[,] image = originalImage;
            string order = "";
            double energy = 0;
            if (await Carve("Optimal order", () => BonusAlgorithms.ResizeOptimalOrder(image, w, h, out order, out energy)))
                lblStatus.Text += string.Format(", total energy {0:F2}, order {1}", energy,
                                                order.Length > 40 ? order.Substring(0, 40) + "..." : order);
        }

        private bool ReadyForBonus()
        {
            if (originalImage == null)
            {
                MessageBox.Show("Please load an image first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            StartMarksForLoadedImage();
            return true;
        }

        private async Task<bool> Carve(string name, Func<RGBPixel[,]> work)
        {
            RGBPixel[,] output = null;
            Stopwatch sw = Stopwatch.StartNew();
            if (!await RunInBackground(name, () => { output = work(); sw.Stop(); })) return false;
            currentImage = output;
            ImageOperations.DisplayImage(currentImage, picProcessed);
            lblStatus.Text = string.Format("{0}: {1}x{2} in {3:F2} ms", name, ImageOperations.GetWidth(output),
                                           ImageOperations.GetHeight(output), sw.Elapsed.TotalMilliseconds);
            return true;
        }

        // Keeps the window responsive, with its controls disabled until the work ends.
        private async Task<bool> RunInBackground(string name, Action work)
        {
            lblStatus.Text = name + "...";
            foreach (Control c in Controls) if (c != lblStatus) c.Enabled = false;
            try
            {
                await Task.Run(work);
                return true;
            }
            catch (Exception ex)
            {
                lblStatus.Text = name + " failed.";
                MessageBox.Show("Error: " + ex.Message, "Execution Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                foreach (Control c in Controls) c.Enabled = true;
            }
        }
    }
}
