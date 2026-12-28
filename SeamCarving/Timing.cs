using System;
using System.Diagnostics;
using System.Text;

namespace SeamCarving
{
    /// <summary>Time to remove K = 5, 10, ... 30 vertical seams with DP and with DAG.</summary>
    public class Timing
    {
        public const int Step = 5;
        private const int MaxSeams = 30, Repeats = 3;

        public double[] Seams;
        public double[] DpTotal, DagTotal;      // energy + seam + removal, ms
        public double[] DpSearch, DagSearch;    // seam search alone, ms

        /// <summary>Best of three runs per method, all on the same image.</summary>
        public static Timing Measure(RGBPixel[,] image)
        {
            int points = Math.Min(MaxSeams, image.GetLength(1) - 1) / Step;
            Timing t = new Timing
            {
                Seams = new double[points],
                DpTotal = new double[points], DagTotal = new double[points],
                DpSearch = new double[points], DagSearch = new double[points]
            };
            for (int i = 0; i < points; i++)
            {
                t.Seams[i] = (i + 1) * Step;
                t.DpTotal[i] = t.DagTotal[i] = t.DpSearch[i] = t.DagSearch[i] = double.PositiveInfinity;
            }

            // Untimed runs, so that compiling the code does not count against either method.
            Run(image, false, new double[1], new double[1]);
            Run(image, true, new double[1], new double[1]);
            for (int i = 0; i < Repeats; i++)
            {
                Run(image, false, t.DpTotal, t.DpSearch);
                Run(image, true, t.DagTotal, t.DagSearch);
            }
            return t;
        }

        // Removes the seams one by one and keeps the elapsed time after every fifth one.
        private static void Run(RGBPixel[,] image, bool useDag, double[] total, double[] search)
        {
            GC.Collect();
            Stopwatch all = Stopwatch.StartNew(), seamOnly = new Stopwatch();
            for (int k = 1; k <= total.Length * Step; k++)
            {
                double[,] energy = SeamCarvingAlgorithms.CalculateEnergy(image);
                seamOnly.Start();
                int[] seam = useDag
                    ? SeamCarvingAlgorithms.FindVerticalSeam_DAG(energy)
                    : SeamCarvingAlgorithms.FindVerticalSeam_DP(energy);
                seamOnly.Stop();
                image = SeamCarvingAlgorithms.RemoveVerticalSeam(image, seam);
                if (k % Step == 0)
                {
                    int i = k / Step - 1;
                    total[i] = Math.Min(total[i], all.Elapsed.TotalMilliseconds);
                    search[i] = Math.Min(search[i], seamOnly.Elapsed.TotalMilliseconds);
                }
            }
        }

        public override string ToString()
        {
            StringBuilder text = new StringBuilder("Total time, with the seam search alone in brackets (ms)\n\n");
            for (int i = 0; i < Seams.Length; i++)
                text.AppendFormat("K = {0}:   DP {1:F1} ({2:F1})   DAG {3:F1} ({4:F1})\n",
                                  Seams[i], DpTotal[i], DpSearch[i], DagTotal[i], DagSearch[i]);
            return text.ToString();
        }
    }
}
