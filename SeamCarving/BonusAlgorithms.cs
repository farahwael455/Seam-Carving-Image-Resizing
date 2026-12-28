using System;

namespace SeamCarving
{
    public enum Mark : sbyte { Remove = -1, None = 0, Protect = 1 }

    /// <summary>The three bonuses: forward energy, optimal seam order, and protect/remove marks.</summary>
    public static class BonusAlgorithms
    {
        // Larger than the energy of any whole seam (at most ~625 per pixel), so one
        // marked pixel always outweighs all unmarked ones.
        private const double MarkWeight = 1e8;

        // ------------------------------------------------ BONUS 1: forward energy

        /// <summary>
        /// Vertical seam that adds the least NEW edge energy (Rubinstein et al.).
        /// Removing (y, x) makes its left and right neighbours touch; arriving from a
        /// diagonal also makes the pixel above touch one of them.
        /// Time O(W*H), space O(W*H).
        /// </summary>
        public static int[] FindVerticalSeam_Forward(RGBPixel[,] image, Mark[,] marks)
        {
            int height = image.GetLength(0), width = image.GetLength(1);
            double[,] M = new double[height, width];
            int[,] cameFrom = new int[height, width];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    RGBPixel left = image[y, Math.Max(x - 1, 0)];
                    RGBPixel right = image[y, Math.Min(x + 1, width - 1)];
                    double join = Distance(left, right);
                    double extra = (marks == null) ? 0 : (int)marks[y, x] * MarkWeight;

                    if (y == 0) { M[y, x] = join + extra; continue; }

                    RGBPixel up = image[y - 1, x];
                    double best = double.PositiveInfinity;
                    int from = x;
                    if (x > 0)
                    {
                        best = M[y - 1, x - 1] + join + Distance(up, left);
                        from = x - 1;
                    }
                    if (M[y - 1, x] + join < best)
                    {
                        best = M[y - 1, x] + join;
                        from = x;
                    }
                    if (x < width - 1 && M[y - 1, x + 1] + join + Distance(up, right) < best)
                    {
                        best = M[y - 1, x + 1] + join + Distance(up, right);
                        from = x + 1;
                    }
                    M[y, x] = best + extra;
                    cameFrom[y, x] = from;
                }
            }

            int[] seam = new int[height];
            for (int x = 1; x < width; x++)
                if (M[height - 1, x] < M[height - 1, seam[height - 1]])
                    seam[height - 1] = x;
            for (int y = height - 1; y > 0; y--)
                seam[y - 1] = cameFrom[y, seam[y]];
            return seam;
        }

        private static double Distance(RGBPixel a, RGBPixel b)
        {
            int r = a.red - b.red, g = a.green - b.green, bl = a.blue - b.blue;
            return Math.Sqrt(r * r + g * g + bl * bl);
        }

        // ------------------------------------- BONUS 3: protect / remove marks

        /// <summary>
        /// Resizes while keeping protected pixels as long as possible and taking pixels
        /// marked for removal first. The marks are carved together with the image.
        /// </summary>
        public static RGBPixel[,] Resize(RGBPixel[,] image, Mark[,] marks, int targetWidth, int targetHeight, bool forward)
        {
            CheckTarget(image, targetWidth, targetHeight);
            while (image.GetLength(1) > targetWidth)
                RemoveOne(ref image, ref marks, true, forward);
            while (image.GetLength(0) > targetHeight)
                RemoveOne(ref image, ref marks, false, forward);
            return image;
        }

        /// <summary>
        /// Removes seams until no pixel is marked for removal, going across the shorter
        /// side of the marked region so that fewer seams are needed.
        /// </summary>
        public static RGBPixel[,] EraseMarked(RGBPixel[,] image, Mark[,] marks, bool forward)
        {
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            int height = marks.GetLength(0), width = marks.GetLength(1);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (marks[y, x] == Mark.Remove)
                    {
                        minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    }
            if (maxX < 0) return image;

            int marksWide = maxX - minX + 1, marksHigh = maxY - minY + 1;
            bool vertical = marksWide <= marksHigh;
            if (vertical && marksWide == width) vertical = false;
            else if (!vertical && marksHigh == height) vertical = true;

            while (HasRemoveMark(marks))
            {
                if ((vertical ? image.GetLength(1) : image.GetLength(0)) == 1)
                    throw new InvalidOperationException("The marked area covers the whole image.");
                RemoveOne(ref image, ref marks, vertical, forward);
            }
            return image;
        }

        private static bool HasRemoveMark(Mark[,] marks)
        {
            foreach (Mark m in marks)
                if (m == Mark.Remove) return true;
            return false;
        }

        private static void RemoveOne(ref RGBPixel[,] image, ref Mark[,] marks, bool vertical, bool forward)
        {
            int[] seam;
            if (forward)
            {
                // A horizontal seam is a vertical seam of the transposed image.
                seam = vertical
                    ? FindVerticalSeam_Forward(image, marks)
                    : FindVerticalSeam_Forward(Transpose(image), marks == null ? null : Transpose(marks));
            }
            else
            {
                double[,] energy = SeamCarvingAlgorithms.CalculateEnergy(image);
                if (marks != null)
                    for (int y = 0; y < energy.GetLength(0); y++)
                        for (int x = 0; x < energy.GetLength(1); x++)
                            energy[y, x] += (int)marks[y, x] * MarkWeight;
                seam = vertical
                    ? SeamCarvingAlgorithms.FindVerticalSeam_DP(energy)
                    : SeamCarvingAlgorithms.FindHorizontalSeam_DP(energy);
            }

            image = vertical
                ? SeamCarvingAlgorithms.RemoveVerticalSeam(image, seam)
                : SeamCarvingAlgorithms.RemoveHorizontalSeam(image, seam);
            if (marks != null) marks = CarveMarks(marks, seam, vertical);
        }

        private static Mark[,] CarveMarks(Mark[,] marks, int[] seam, bool vertical)
        {
            int height = marks.GetLength(0) - (vertical ? 0 : 1);
            int width = marks.GetLength(1) - (vertical ? 1 : 0);
            Mark[,] result = new Mark[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    result[y, x] = vertical
                        ? marks[y, x < seam[y] ? x : x + 1]
                        : marks[y < seam[x] ? y : y + 1, x];
            return result;
        }

        private static T[,] Transpose<T>(T[,] a)
        {
            T[,] t = new T[a.GetLength(1), a.GetLength(0)];
            for (int y = 0; y < a.GetLength(0); y++)
                for (int x = 0; x < a.GetLength(1); x++)
                    t[x, y] = a[y, x];
            return t;
        }

        // -------------------------------------- BONUS 2: optimal seam ordering

        /// <summary>
        /// Transport table T of size (Kh + 1) x (Kw + 1). T[r, c] is the least energy
        /// spent removing r horizontal and c vertical seams:
        /// T[r, c] = min(T[r-1, c] + horizontal seam, T[r, c-1] + vertical seam).
        /// Each cell keeps the image of its cheaper choice, one table row at a time.
        /// Time O(Kw*Kh*W*H), space O(Kw*W*H + Kw*Kh).
        /// </summary>
        /// <param name="order">The chosen order, 'V' and 'H' from first to last.</param>
        public static RGBPixel[,] ResizeOptimalOrder(RGBPixel[,] image, int targetWidth, int targetHeight,
                                                     out string order, out double totalEnergy)
        {
            CheckTarget(image, targetWidth, targetHeight);
            int kw = image.GetLength(1) - targetWidth, kh = image.GetLength(0) - targetHeight;
            double[,] T = new double[kh + 1, kw + 1];
            bool[,] tookVertical = new bool[kh + 1, kw + 1];

            // What the row above offers to each column of the current row.
            RGBPixel[][,] aboveImage = new RGBPixel[kw + 1][,];
            int[][] aboveSeam = new int[kw + 1][];
            double[] aboveCost = new double[kw + 1];
            RGBPixel[,] current = image;

            for (int r = 0; r <= kh; r++)
            {
                RGBPixel[,] leftImage = null;
                int[] leftSeam = null;
                double leftCost = double.PositiveInfinity;

                for (int c = 0; c <= kw; c++)
                {
                    if (r == 0 && c == 0) current = image;
                    else
                    {
                        double viaAbove = (r > 0) ? aboveCost[c] : double.PositiveInfinity;
                        double viaLeft = (c > 0) ? leftCost : double.PositiveInfinity;
                        tookVertical[r, c] = viaLeft <= viaAbove;
                        T[r, c] = Math.Min(viaLeft, viaAbove);
                        current = tookVertical[r, c]
                            ? SeamCarvingAlgorithms.RemoveVerticalSeam(leftImage, leftSeam)
                            : SeamCarvingAlgorithms.RemoveHorizontalSeam(aboveImage[c], aboveSeam[c]);
                    }

                    double[,] energy = SeamCarvingAlgorithms.CalculateEnergy(current);
                    if (c < kw)
                    {
                        leftImage = current;
                        leftSeam = SeamCarvingAlgorithms.FindVerticalSeam_DP(energy);
                        leftCost = T[r, c] + SeamEnergy(energy, leftSeam, true);
                    }
                    if (r < kh)
                    {
                        aboveImage[c] = current;
                        aboveSeam[c] = SeamCarvingAlgorithms.FindHorizontalSeam_DP(energy);
                        aboveCost[c] = T[r, c] + SeamEnergy(energy, aboveSeam[c], false);
                    }
                }
            }

            char[] steps = new char[kw + kh];
            for (int r = kh, c = kw, i = steps.Length - 1; i >= 0; i--)
            {
                steps[i] = tookVertical[r, c] ? 'V' : 'H';
                if (tookVertical[r, c]) c--; else r--;
            }
            order = new string(steps);
            totalEnergy = T[kh, kw];
            return current;
        }

        public static void CheckTarget(RGBPixel[,] image, int targetWidth, int targetHeight)
        {
            if (targetWidth < 1 || targetHeight < 1 ||
                targetWidth > image.GetLength(1) || targetHeight > image.GetLength(0))
                throw new ArgumentException("The target must be between 1 x 1 and the current image size.");
        }

        public static double SeamEnergy(double[,] energy, int[] seam, bool isVertical)
        {
            double total = 0;
            for (int i = 0; i < seam.Length; i++)
                total += isVertical ? energy[i, seam[i]] : energy[seam[i], i];
            return total;
        }
    }
}
