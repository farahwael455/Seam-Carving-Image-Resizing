using System;

namespace SeamCarving
{
    // Do not change the class name or any function signature.
    // You can add helper functions inside this class if needed.
    public class SeamCarvingAlgorithms
    {
        // 1. Calculate Dual-Gradient energy for each pixel in imageMatrix [Height, Width]
        //    Neighbours wrap around at the image borders. Time O(W*H), space O(W*H).
        public static double[,] CalculateEnergy(RGBPixel[,] imageMatrix)
        {
            int height = imageMatrix.GetLength(0);
            int width = imageMatrix.GetLength(1);
            double[,] energy = new double[height, width];

            for (int y = 0; y < height; y++) 
            {
                int above = (y == 0) ? height - 1 : y - 1;
                int below = (y == height - 1) ? 0 : y + 1;

                for (int x = 0; x < width; x++) 
                {
                    int left = (x == 0) ? width - 1 : x - 1;
                    int right = (x == width - 1) ? 0 : x + 1;

                    int horizontal = SquaredDifference(imageMatrix[y, right], imageMatrix[y, left]);
                    int vertical = SquaredDifference(imageMatrix[below, x], imageMatrix[above, x]);
                    energy[y, x] = Math.Sqrt(horizontal + vertical);
                }
            }
            return energy;
        }

        // 2. Find minimum vertical seam using Dynamic Programming (returns column index per row, length = Height)
        //    M[y, x] = cheapest connected path from row 0 that ends at (y, x). Time O(W*H), space O(W*H).
        public static int[] FindVerticalSeam_DP(double[,] energyMatrix)
        {
            int height = energyMatrix.GetLength(0);
            int width = energyMatrix.GetLength(1);
            double[,] M = new double[height, width];
            int[,] cameFrom = new int[height, width];   // row 0 is never read

            // Base case: a path of one pixel costs that pixel's energy.
            for (int x = 0; x < width; x++)
                M[0, x] = energyMatrix[0, x];

            for (int y = 1; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Candidates are tried left to right with a strict '<',
                    // so a tie keeps the smaller column.
                    int from = (x > 0) ? x - 1 : x;
                    double cheapest = M[y - 1, from];
                    int last = (x < width - 1) ? x + 1 : x;
                    for (int c = from + 1; c <= last; c++)
                    {
                        if (M[y - 1, c] < cheapest)
                        {
                            cheapest = M[y - 1, c];
                            from = c;
                        }
                    }
                    M[y, x] = energyMatrix[y, x] + cheapest;
                    cameFrom[y, x] = from;
                }
            }

            int[] seam = new int[height];
            seam[height - 1] = CheapestInLastRow(M);
            for (int y = height - 1; y > 0; y--)
                seam[y - 1] = cameFrom[y, seam[y]];
            return seam;
        }

        // 3. Find minimum vertical seam using DAG Shortest Path (returns column index per row, length = Height)
        //    Every edge goes from row y to row y + 1, so visiting the rows in order is a topological order. Time O(V + E) = O(W*H), space O(W*H).
        public static int[] FindVerticalSeam_DAG(double[,] energyMatrix)
        {
            int height = energyMatrix.GetLength(0);
            int width = energyMatrix.GetLength(1);
            double[,] distTo = new double[height, width];
            int[,] edgeTo = new int[height, width];     // row 0 is never read

            // Every pixel of row 0 is a possible start; the rest is not reached yet.
            for (int x = 0; x < width; x++)
                distTo[0, x] = energyMatrix[0, x];
            for (int y = 1; y < height; y++)
                for (int x = 0; x < width; x++)
                    distTo[y, x] = double.PositiveInfinity;

            for (int y = 0; y + 1 < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int first = Math.Max(x - 1, 0);
                    int last = Math.Min(x + 1, width - 1);
                    for (int nextX = first; nextX <= last; nextX++)
                    {
                        // Relax the edge (y, x) -> (y + 1, nextX).
                        double candidate = distTo[y, x] + energyMatrix[y + 1, nextX];
                        if (candidate < distTo[y + 1, nextX])
                        {
                            distTo[y + 1, nextX] = candidate;
                            edgeTo[y + 1, nextX] = x;
                        }
                    }
                }
            }

            int[] seam = new int[height];
            seam[height - 1] = CheapestInLastRow(distTo);
            for (int y = height - 1; y > 0; y--)
                seam[y - 1] = edgeTo[y, seam[y]];
            return seam;
        }

        // 4. Find minimum horizontal seam using Dynamic Programming (returns row index per column, length = Width)
        //    M[y, x] = cheapest connected path from column 0 that ends at (y, x). Time O(W*H), space O(W*H).
        public static int[] FindHorizontalSeam_DP(double[,] energyMatrix)
        {
            int height = energyMatrix.GetLength(0);
            int width = energyMatrix.GetLength(1);
            double[,] M = new double[height, width];
            int[,] cameFrom = new int[height, width];   // column 0 is never read

            for (int y = 0; y < height; y++)
                M[y, 0] = energyMatrix[y, 0];

            for (int x = 1; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // Tried top to bottom, so a tie keeps the smaller row.
                    int from = (y > 0) ? y - 1 : y;
                    double cheapest = M[from, x - 1];
                    int last = (y < height - 1) ? y + 1 : y;
                    for (int r = from + 1; r <= last; r++)
                    {
                        if (M[r, x - 1] < cheapest)
                        {
                            cheapest = M[r, x - 1];
                            from = r;
                        }
                    }
                    M[y, x] = energyMatrix[y, x] + cheapest;
                    cameFrom[y, x] = from;
                }
            }

            int bestRow = 0;
            for (int y = 1; y < height; y++)
                if (M[y, width - 1] < M[bestRow, width - 1])
                    bestRow = y;

            int[] seam = new int[width];
            seam[width - 1] = bestRow;
            for (int x = width - 1; x > 0; x--)
                seam[x - 1] = cameFrom[seam[x], x];
            return seam;
        }

        // 5. Remove vertical seam and return new image of size [Height, Width - 1]
        //    Time O(W*H), space O(W*H).
        public static RGBPixel[,] RemoveVerticalSeam(RGBPixel[,] imageMatrix, int[] seam)
        {
            int height = imageMatrix.GetLength(0);
            int newWidth = imageMatrix.GetLength(1) - 1;
            RGBPixel[,] result = new RGBPixel[height, newWidth];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < seam[y]; x++)
                    result[y, x] = imageMatrix[y, x];
                for (int x = seam[y]; x < newWidth; x++)
                    result[y, x] = imageMatrix[y, x + 1];   // shifted left by one
            }
            return result;
        }

        // 6. Remove horizontal seam and return new image of size [Height - 1, Width]
        //    Time O(W*H), space O(W*H).
        public static RGBPixel[,] RemoveHorizontalSeam(RGBPixel[,] imageMatrix, int[] seam)
        {
            int newHeight = imageMatrix.GetLength(0) - 1;
            int width = imageMatrix.GetLength(1);
            RGBPixel[,] result = new RGBPixel[newHeight, width];

            for (int y = 0; y < newHeight; y++)
                for (int x = 0; x < width; x++)
                    // Pixels at or below the seam come from one row further down.
                    result[y, x] = imageMatrix[(y < seam[x]) ? y : y + 1, x];
            return result;
        }

        // Squared colour distance. Channels are bytes, so the subtraction is done in int. Time O(1).
        private static int SquaredDifference(RGBPixel a, RGBPixel b)
        {
            int r = a.red - b.red;
            int g = a.green - b.green;
            int bl = a.blue - b.blue;
            return r * r + g * g + bl * bl;
        }

        // First column holding the minimum of the last row. Time O(W).
        private static int CheapestInLastRow(double[,] table)
        {
            int lastRow = table.GetLength(0) - 1;
            int best = 0;
            for (int x = 1; x < table.GetLength(1); x++)
                if (table[lastRow, x] < table[lastRow, best])
                    best = x;
            return best;
        }
    }
}
