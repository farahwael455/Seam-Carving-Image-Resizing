using System;
using System.Drawing;
using System.IO;

namespace SeamCarving
{
    /// <summary>Usage: SeamCarving.Tests.exe ["path to Test Cases"]</summary>
    internal static class TestProgram
    {
        private static int passed, failed, skipped;
        private static readonly Random random = new Random(2026);

        private static int Main(string[] args)
        {
            Console.WriteLine("--- Functions ---");
            BriefExamples();
            CompareWithBruteForce();
            Removal();
            EdgeCases();
            Console.WriteLine("\n--- Bonuses ---");
            Bonuses();

            string folder = args.Length > 0 ? args[0] : FindTestCases();
            Console.WriteLine("\n--- Sample Test ---");
            string sample = folder == null ? "" : Path.Combine(folder, "Sample Test");
            Sample(sample, "Sample1_6x5", 5, 4, 155.0724, 589.1084);
            Sample(sample, "Sample2_50x50", 40, 40, 943.0549, 254.0005);
            Sample(sample, "Sample3_80x60", 60, 60, 867.9415, 340.2142);
            Console.WriteLine("\n--- Complete Test ---");
            string complete = folder == null ? "" : Path.Combine(folder, "Complete Test");
            Complete(complete, "Complete1_300x200", 240, 170);
            Complete(complete, "Complete2_500x350", 420, 310);
            Complete(complete, "Complete3_800x600", 720, 560);

            Console.WriteLine("\n" + passed + " passed, " + failed + " failed, " + skipped + " skipped");
            if (skipped > 0) Console.WriteLine("Skipped = image not found. Give the path of the 'Test Cases' folder as an argument.");
            if (!Console.IsInputRedirected) { Console.WriteLine("Press Enter to close."); Console.ReadLine(); }
            return failed == 0 ? 0 : 1;
        }

        private static void Check(string name, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            Console.ForegroundColor = ok ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write(ok ? "PASS  " : "FAIL  ");
            Console.ResetColor();
            Console.WriteLine(name + (detail == "" ? "" : "  (" + detail + ")"));
        }

        // ------------------------------------------------------------ functions

        private static void BriefExamples()
        {
            RGBPixel[,] img = new RGBPixel[5, 6];
            img[0, 1] = Pixel(48, 91, 145); img[0, 5] = Pixel(69, 108, 158);
            img[1, 0] = Pixel(52, 88, 148); img[4, 0] = Pixel(77, 112, 165);
            Check("Energy[0,0] of the brief = 48.8774",
                  Math.Abs(SeamCarvingAlgorithms.CalculateEnergy(img)[0, 0] - 48.8774) < 5e-5);

            double[,] e = { { 10, 30, 15, 25 }, { 20, 12, 40, 18 }, { 25, 35, 10, 22 }, { 18, 14, 28, 11 } };
            Check("Figure 3 seam with DP", Text(SeamCarvingAlgorithms.FindVerticalSeam_DP(e)) == "0,1,2,3");
            Check("Figure 3 seam with DAG", Text(SeamCarvingAlgorithms.FindVerticalSeam_DAG(e)) == "0,1,2,3");
            RGBPixel[,] sample1 = Sample1();
            double[,] e1 = SeamCarvingAlgorithms.CalculateEnergy(sample1);
            bool matrix = true;
            for (int y = 0; y < 5; y++) for (int x = 0; x < 6; x++) matrix &= Math.Abs(e1[y, x] - Sample1Energy[y, x]) < 0.00501;
            Check("Sample 1 energy matrix (all 30 values)", matrix);
            Check("Sample 1 vertical seam 3,4,4,4,3", Text(SeamCarvingAlgorithms.FindVerticalSeam_DP(e1)) == "3,4,4,4,3" &&
                                                      Text(SeamCarvingAlgorithms.FindVerticalSeam_DAG(e1)) == "3,4,4,4,3");
            Check("Sample 1 horizontal seam 0,0,0,0,1,2", Text(SeamCarvingAlgorithms.FindHorizontalSeam_DP(e1)) == "0,0,0,0,1,2");
            double[,] flat = new double[4, 5];
            Check("Ties choose the smallest index",
                  Text(SeamCarvingAlgorithms.FindVerticalSeam_DP(flat)) == "0,0,0,0" &&
                  Text(SeamCarvingAlgorithms.FindVerticalSeam_DAG(flat)) == "0,0,0,0" &&
                  Text(SeamCarvingAlgorithms.FindHorizontalSeam_DP(flat)) == "0,0,0,0,0");
        }

        // Values copied from Sample_Results.txt.
        private static readonly double[,] Sample1Energy =
        {
            { 48.88, 219.29, 226.32, 34.48, 36.63, 42.08 },
            { 215.67, 334.38, 332.02, 233.62, 29.63, 34.61 },
            { 215.14, 244.54, 214.86, 232.24, 23.58, 30.51 },
            { 201.42, 318.28, 305.29, 219.23, 37.50, 37.48 },
            { 48.88, 216.88, 241.34, 29.88, 41.15, 42.58 }
        };

        private static RGBPixel[,] Sample1()
        {
            return new[,]
            {
                { Pixel(40, 80, 140), Pixel(48, 91, 145), Pixel(56, 93, 150), Pixel(64, 95, 155), Pixel(61, 97, 153), Pixel(69, 108, 158) },
                { Pixel(52, 88, 148), Pixel(245, 70, 35), Pixel(250, 195, 40), Pixel(65, 103, 156), Pixel(73, 105, 161), Pixel(81, 107, 166) },
                { Pixel(64, 96, 156), Pixel(235, 55, 30), Pixel(252, 210, 50), Pixel(77, 111, 164), Pixel(74, 113, 162), Pixel(82, 115, 167) },
                { Pixel(65, 104, 157), Pixel(240, 80, 45), Pixel(248, 185, 38), Pixel(78, 110, 165), Pixel(86, 121, 170), Pixel(94, 123, 175) },
                { Pixel(77, 112, 165), Pixel(74, 114, 163), Pixel(82, 116, 168), Pixel(90, 118, 173), Pixel(98, 120, 178), Pixel(95, 131, 176) }
            };
        }

        private static void CompareWithBruteForce()
        {
            bool energyOk = true, dpOk = true, dagOk = true, horizontalOk = true, sameSeam = true;
            for (int t = 0; t < 3000; t++)
            {
                // Every other image uses only three colour levels, which produces many ties.
                RGBPixel[,] img = RandomImage(random.Next(1, 8), random.Next(1, 8), t % 2 == 0 ? 256 : 3);
                double[,] e = SeamCarvingAlgorithms.CalculateEnergy(img);
                energyOk &= EnergyMatchesFormula(img, e);

                int[] dp = SeamCarvingAlgorithms.FindVerticalSeam_DP(e);
                int[] dag = SeamCarvingAlgorithms.FindVerticalSeam_DAG(e);
                int[] horizontal = SeamCarvingAlgorithms.FindHorizontalSeam_DP(e);
                double best = BruteForce(e, true), bestH = BruteForce(e, false);
                dpOk &= Valid(dp, e, true) && Near(BonusAlgorithms.SeamEnergy(e, dp, true), best);
                dagOk &= Valid(dag, e, true) && Near(BonusAlgorithms.SeamEnergy(e, dag, true), best);
                horizontalOk &= Valid(horizontal, e, false) && Near(BonusAlgorithms.SeamEnergy(e, horizontal, false), bestH);
                sameSeam &= Text(dp) == Text(dag);
            }
            Check("Energy matches the formula on 3000 random images", energyOk);
            Check("Vertical DP is optimal (brute force)", dpOk);
            Check("Vertical DAG is optimal (brute force)", dagOk);
            Check("Horizontal DP is optimal (brute force)", horizontalOk);
            Check("DP and DAG choose the same seam", sameSeam);
        }

        private static bool EnergyMatchesFormula(RGBPixel[,] p, double[,] e)
        {
            int h = p.GetLength(0), w = p.GetLength(1);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    RGBPixel l = p[y, (x + w - 1) % w], r = p[y, (x + 1) % w], u = p[(y + h - 1) % h, x], d = p[(y + 1) % h, x];
                    double sum = Math.Pow((double)r.red - l.red, 2) + Math.Pow((double)r.green - l.green, 2) + Math.Pow((double)r.blue - l.blue, 2)
                               + Math.Pow((double)d.red - u.red, 2) + Math.Pow((double)d.green - u.green, 2) + Math.Pow((double)d.blue - u.blue, 2);
                    if (!Near(e[y, x], Math.Sqrt(sum))) return false;
                }
            return true;
        }

        // Tries every connected path.
        private static double BruteForce(double[,] e, bool vertical)
        {
            double best = double.PositiveInfinity;
            for (int j = 0; j < e.GetLength(vertical ? 1 : 0); j++)
                best = Math.Min(best, Walk(e, 0, j, vertical));
            return best;
        }

        private static double Walk(double[,] e, int step, int j, bool vertical)
        {
            double here = vertical ? e[step, j] : e[j, step];
            if (step == e.GetLength(vertical ? 0 : 1) - 1) return here;
            double best = double.PositiveInfinity;
            for (int n = j - 1; n <= j + 1; n++)
                if (n >= 0 && n < e.GetLength(vertical ? 1 : 0))
                    best = Math.Min(best, Walk(e, step + 1, n, vertical));
            return here + best;
        }

        private static void Removal()
        {
            bool ok = true;
            for (int t = 0; t < 500; t++)
            {
                int h = random.Next(2, 9), w = random.Next(2, 9);
                RGBPixel[,] img = RandomImage(h, w, 256);
                double[,] e = SeamCarvingAlgorithms.CalculateEnergy(img);
                int[] v = SeamCarvingAlgorithms.FindVerticalSeam_DP(e), z = SeamCarvingAlgorithms.FindHorizontalSeam_DP(e);
                RGBPixel[,] a = SeamCarvingAlgorithms.RemoveVerticalSeam(img, v), b = SeamCarvingAlgorithms.RemoveHorizontalSeam(img, z);
                ok &= a.GetLength(0) == h && a.GetLength(1) == w - 1 && b.GetLength(0) == h - 1 && b.GetLength(1) == w;
                for (int y = 0; y < h; y++)
                    for (int x = 0, k = 0; x < w; x++) if (x != v[y]) ok &= a[y, k++].Equals(img[y, x]);
                for (int x = 0; x < w; x++)
                    for (int y = 0, k = 0; y < h; y++) if (y != z[x]) ok &= b[k++, x].Equals(img[y, x]);
            }
            Check("Seam removal keeps every other pixel in order", ok);
        }

        private static void EdgeCases()
        {
            RGBPixel[,] img = RandomImage(6, 7, 256);
            RGBPixel[,] one = Resize(img, 1, 1, true);
            Check("Resizing down to 1 x 1", one.GetLength(0) == 1 && one.GetLength(1) == 1);
            Check("Same target size changes nothing", Differences(img, Resize(img, 7, 6, false)) == 0);
            bool refused = false;
            try { Resize(img, 8, 6, false); } catch (ArgumentException) { refused = true; }
            Check("A target larger than the image is refused", refused);
        }

        // ------------------------------------------------------------ bonuses

        private static void Bonuses()
        {
            bool forwardOk = true;
            for (int t = 0; t < 500; t++)
            {
                RGBPixel[,] img = RandomImage(random.Next(1, 7), random.Next(1, 7), t % 2 == 0 ? 256 : 3);
                int[] seam = BonusAlgorithms.FindVerticalSeam_Forward(img, null);
                double best = double.PositiveInfinity;
                for (int x = 0; x < img.GetLength(1); x++) best = Math.Min(best, ForwardWalk(img, 0, x, x));
                forwardOk &= Near(ForwardCost(img, seam), best);
            }
            Check("Forward energy seam is optimal (brute force)", forwardOk);

            RGBPixel[,] source = RandomImage(24, 30, 256);
            RGBPixel marker = Pixel(1, 2, 3);
            Mark[,] marks = new Mark[24, 30];
            for (int y = 8; y < 14; y++) for (int x = 10; x < 15; x++) { source[y, x] = marker; marks[y, x] = Mark.Protect; }
            foreach (bool forward in new[] { false, true })
                Check("Protected area survives, forward = " + forward,
                      Count(BonusAlgorithms.Resize(source, marks, 18, 16, forward), marker) == 30);

            for (int y = 8; y < 14; y++) for (int x = 10; x < 15; x++) marks[y, x] = Mark.Remove;
            foreach (bool forward in new[] { false, true })
            {
                RGBPixel[,] erased = BonusAlgorithms.EraseMarked(source, marks, forward);
                Check("Marked area is erased, forward = " + forward, Count(erased, marker) == 0,
                      "30 x 24 became " + erased.GetLength(1) + " x " + erased.GetLength(0));
            }

            RGBPixel[,] small = RandomImage(12, 14, 256);
            string order; double total;
            RGBPixel[,] optimal = BonusAlgorithms.ResizeOptimalOrder(small, 9, 8, out order, out total);
            RGBPixel[,] replay = small;
            double spent = 0;
            foreach (char step in order)
            {
                double[,] e = SeamCarvingAlgorithms.CalculateEnergy(replay);
                bool vertical = step == 'V';
                int[] seam = vertical ? SeamCarvingAlgorithms.FindVerticalSeam_DP(e) : SeamCarvingAlgorithms.FindHorizontalSeam_DP(e);
                spent += BonusAlgorithms.SeamEnergy(e, seam, vertical);
                replay = vertical ? SeamCarvingAlgorithms.RemoveVerticalSeam(replay, seam) : SeamCarvingAlgorithms.RemoveHorizontalSeam(replay, seam);
            }
            Check("Optimal order: replaying it gives the same image and energy",
                  Differences(optimal, replay) == 0 && Near(spent, total) && order.Length == 9, order);
        }

        private static double ForwardStep(RGBPixel[,] p, int y, int x, int from)
        {
            int w = p.GetLength(1);
            RGBPixel l = p[y, Math.Max(x - 1, 0)], r = p[y, Math.Min(x + 1, w - 1)];
            double cost = Distance(l, r);
            if (y > 0 && from < x) cost += Distance(p[y - 1, x], l);
            if (y > 0 && from > x) cost += Distance(p[y - 1, x], r);
            return cost;
        }

        private static double ForwardCost(RGBPixel[,] p, int[] seam)
        {
            double sum = 0;
            for (int y = 0; y < seam.Length; y++) sum += ForwardStep(p, y, seam[y], y == 0 ? seam[0] : seam[y - 1]);
            return sum;
        }

        private static double ForwardWalk(RGBPixel[,] p, int y, int x, int from)
        {
            double here = ForwardStep(p, y, x, from);
            if (y == p.GetLength(0) - 1) return here;
            double best = double.PositiveInfinity;
            for (int n = Math.Max(0, x - 1); n <= Math.Min(p.GetLength(1) - 1, x + 1); n++)
                best = Math.Min(best, ForwardWalk(p, y + 1, n, x));
            return here + best;
        }

        // ------------------------------------------------------------ course images

        private static void Sample(string folder, string name, int w, int h, double firstVertical, double firstHorizontal)
        {
            string input = Path.Combine(folder, "Inputs", name + ".bmp");
            string outputs = Path.Combine(folder, "Outputs");
            string expected = Path.Combine(outputs, name + "_Output_" + w + "x" + h + ".bmp");
            if (!File.Exists(input) || !File.Exists(expected)) { Skip(name); return; }
            RGBPixel[,] img = ImageOperations.OpenImage(input), want = ImageOperations.OpenImage(expected);

            double[,] e = SeamCarvingAlgorithms.CalculateEnergy(img);
            int[] seam = SeamCarvingAlgorithms.FindVerticalSeam_DP(e);
            double v = BonusAlgorithms.SeamEnergy(e, seam, true);
            double z = BonusAlgorithms.SeamEnergy(e, SeamCarvingAlgorithms.FindHorizontalSeam_DP(e), false);
            Check(name + " first vertical seam energy", Math.Abs(v - firstVertical) < 1e-4, v.ToString("F4"));
            Check(name + " first horizontal seam energy", Math.Abs(z - firstHorizontal) < 1e-4, z.ToString("F4"));

            RGBPixel[,] red = ImageOperations.HighlightSeam(img, seam, true, Color.Red);
            Check(name + " first seam picture matches",
                  Differences(red, ImageOperations.OpenImage(Path.Combine(outputs, name + "_FirstSeam.bmp"))) == 0);
            foreach (bool useDag in new[] { false, true })
            {
                int wrong = Differences(Resize(img, w, h, useDag), want);
                Check(name + (useDag ? " DAG" : " DP") + " output matches pixel for pixel", wrong == 0,
                      wrong < 0 ? "different size" : wrong + " different pixels");
            }
        }

        // Same order as MainForm.cs: all vertical seams, then all horizontal seams.
        private static RGBPixel[,] Resize(RGBPixel[,] image, int w, int h, bool useDag)
        {
            BonusAlgorithms.CheckTarget(image, w, h);
            while (image.GetLength(1) > w)
            {
                double[,] e = SeamCarvingAlgorithms.CalculateEnergy(image);
                image = SeamCarvingAlgorithms.RemoveVerticalSeam(image,
                    useDag ? SeamCarvingAlgorithms.FindVerticalSeam_DAG(e) : SeamCarvingAlgorithms.FindVerticalSeam_DP(e));
            }
            while (image.GetLength(0) > h)
                image = SeamCarvingAlgorithms.RemoveHorizontalSeam(image,
                    SeamCarvingAlgorithms.FindHorizontalSeam_DP(SeamCarvingAlgorithms.CalculateEnergy(image)));
            return image;
        }

        private static void Complete(string folder, string name, int w, int h)
        {
            string input = Path.Combine(folder, name + ".bmp");
            if (!File.Exists(input)) { Skip(name); return; }
            RGBPixel[,] img = ImageOperations.OpenImage(input);
            RGBPixel[,] dp = Resize(img, w, h, false), dag = Resize(img, w, h, true);
            Check(name + " to " + w + " x " + h + ", DP and DAG agree",
                  dp.GetLength(1) == w && dp.GetLength(0) == h && Differences(dp, dag) == 0);
        }

        private static void Skip(string name)
        {
            skipped++;
            Console.WriteLine("SKIP  " + name + "  (image not found)");
        }

        // Looks for a 'Test Cases' folder beside the program or in any folder above it.
        private static string FindTestCases()
        {
            for (DirectoryInfo d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); d != null; d = d.Parent)
            {
                string candidate = Path.Combine(d.FullName, "Test Cases");
                if (Directory.Exists(candidate)) return candidate;
            }
            return null;
        }

        // ------------------------------------------------------------ helpers

        private static RGBPixel Pixel(int r, int g, int b)
        {
            return new RGBPixel((byte)r, (byte)g, (byte)b);
        }

        private static RGBPixel[,] RandomImage(int h, int w, int levels)
        {
            RGBPixel[,] img = new RGBPixel[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    img[y, x] = Pixel(random.Next(levels), random.Next(levels), random.Next(levels));
            return img;
        }

        private static bool Valid(int[] seam, double[,] e, bool vertical)
        {
            if (seam.Length != e.GetLength(vertical ? 0 : 1)) return false;
            for (int i = 0; i < seam.Length; i++)
                if (seam[i] < 0 || seam[i] >= e.GetLength(vertical ? 1 : 0) || (i > 0 && Math.Abs(seam[i] - seam[i - 1]) > 1)) return false;
            return true;
        }

        private static int Differences(RGBPixel[,] a, RGBPixel[,] b)
        {
            if (a.GetLength(0) != b.GetLength(0) || a.GetLength(1) != b.GetLength(1)) return -1;
            int count = 0;
            for (int y = 0; y < a.GetLength(0); y++)
                for (int x = 0; x < a.GetLength(1); x++)
                    if (!a[y, x].Equals(b[y, x])) count++;
            return count;
        }

        private static int Count(RGBPixel[,] img, RGBPixel p)
        {
            int count = 0;
            foreach (RGBPixel q in img) if (q.Equals(p)) count++;
            return count;
        }

        private static double Distance(RGBPixel a, RGBPixel b)
        {
            return Math.Sqrt(Math.Pow((double)a.red - b.red, 2) + Math.Pow((double)a.green - b.green, 2) + Math.Pow((double)a.blue - b.blue, 2));
        }

        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-6; }
        private static string Text(int[] a) { return string.Join(",", a); }
    }
}
