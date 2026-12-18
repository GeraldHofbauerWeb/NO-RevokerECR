using System;

namespace NORevokerECR.Core
{
    // The EA-12's icon in the hangar's aircraft list and on the map (both
    // UnitDefinition.mapIcon) is the FS-12's with an ARAD-116 on each
    // wingtip. Shape B2, picked by Seb from review pictures (1.3.0): the
    // missile on its launch rail as the game model shows it from above, made
    // 1.5x as wide and 1.2x as long so it reads at hangar size, and moved
    // inboard until the body reaches 1 px into the wingtip's soft edge. Kept:
    // strakes, mid wings, tail fins, the rail into the wing, and a join piece
    // that fills the notch between the body and the wingtip's forward horn
    // (it stays inside the horn's own outline).
    //
    // The FS-12's icon is the sprite mapIcon_revoker: 256 x 256, the whole
    // texture, white with the shape in alpha. Coordinates here are continuous
    // pixels of it, top-left origin as an image viewer shows it (Unity
    // textures count rows from the bottom). The left missile is defined, the
    // right one is its mirror image at x = 127.48, the aircraft's centre line.
    // A shape is a union of convex polygons.
    //
    // Painting: how much of each pixel the missiles cover (8 x 8 sub-samples),
    // blurred like the icon's own soft edge (Gaussian, sigma 1.09 px, radius
    // 4 px, fitted to the FS-12's outline), then alpha = the higher of the
    // icon's and the missiles'. The texture is white everywhere, so RGB is
    // set to white: a transparent pixel may come back black from the GPU copy
    // and would darken the edge in the smaller mip levels.
    //
    // Gerry (1.3.0): last, the left half is mirrored onto the right half at
    // the image centre (column i gets column 255 - i, axis 127.5, within
    // 0.02 px of the aircraft's 127.48), so the icon is exactly symmetric.
    // That also removes the FS-12 icon's own small left/right differences.
    public static class IconMissiles
    {
        public const int IconSize = 256;
        public const double MirrorAxis = 127.48;
        // Left missile: centre line, nose tip and tail end.
        public const double AxisX = 37.575;
        public const double NoseY = 116.789;
        public const double TailY = 201.288;
        // The left wingtip's outer edge. The rail reaches 6.5 px into the
        // wing, past the icon's soft edge, so no seam shows; the join piece
        // ends at the forward horn (1.2 px out at row 147.5, 2.2 px from row 151).
        public const double WingtipEdge = 40.376;
        public const double RailEnd = WingtipEdge + 6.5;
        public const double HornFront = WingtipEdge + 1.2;
        public const double Horn = WingtipEdge + 2.2;
        // Sub-pixel samples per axis for smooth edges.
        public const int Samples = 8;
        public const double Sigma = 1.09;
        public const int Radius = 4;
        // Pixels the left missile covers (image coordinates, x1 and y1 exclusive).
        public const int X0 = 31, Y0 = 116, X1 = 47, Y1 = 202;

        private const double A = AxisX;

        // The left missile, as the research's spec lists it (3 decimals).
        public static readonly double[][,] LeftPolygons =
        {
            // body
            P(A + 3.137, 201.288, A - 3.137, 201.288, A - 3.137, 146.031, A + 3.137, 146.031),
            // strakes
            P(A + 3.802, 200.390, A - 3.802, 200.390, A - 3.802, 146.468, A + 3.802, 146.468),
            // nose
            P(A - 3.137, 146.031, A - 2.994, 131.899, A - 2.447, 125.261, A - 1.449, 119.783, A - 0.832, 117.501, A, NoseY,
              A + 0.832, 117.501, A + 1.449, 119.783, A + 2.447, 125.261, A + 2.994, 131.899, A + 3.137, 146.031),
            // tail fin, outboard
            P(A - 6.133, 199.971, A - 6.133, 196.529, A, 194.608, A, 199.876),
            // tail fin, inboard
            P(A, 199.876, A, 194.608, A + 6.133, 196.529, A + 6.133, 199.971),
            // mid wing, outboard
            P(A - 4.973, 164.499, A - 4.973, 156.872, A, 155.084, A, 164.499),
            // mid wing, inboard
            P(A, 164.499, A, 155.084, A + 4.973, 156.872, A + 4.973, 164.499),
            // launch rail, from the body into the wing
            P(A, 151.413, RailEnd, 154.266, RailEnd, 190.224, A, 190.224),
            // join piece at the wingtip's forward horn
            P(A, 147.500, HornFront, 147.500, Horn, 151.000, Horn, 155.000, A, 155.000),
        };

        private static double[,] P(params double[] xy)
        {
            var poly = new double[xy.Length / 2, 2];
            for (int i = 0; i < xy.Length / 2; i++)
            {
                poly[i, 0] = xy[2 * i];
                poly[i, 1] = xy[2 * i + 1];
            }
            return poly;
        }

        // Whether a point lies on a missile (edges included).
        public static bool Inside(double x, double y)
        {
            if (x > MirrorAxis) x = 2 * MirrorAxis - x;
            if (x < X0 || x > X1 || y < Y0 || y > Y1) return false;
            foreach (double[,] poly in LeftPolygons)
                if (InsideConvex(poly, x, y)) return true;
            return false;
        }

        private static bool InsideConvex(double[,] poly, double x, double y)
        {
            int n = poly.GetLength(0);
            bool anyLeft = false, anyRight = false;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double cross = (poly[j, 0] - poly[i, 0]) * (y - poly[i, 1]) - (poly[j, 1] - poly[i, 1]) * (x - poly[i, 0]);
                if (cross > 0) anyLeft = true;
                else if (cross < 0) anyRight = true;
                if (anyLeft && anyRight) return false;
            }
            return true;
        }

        // How much of a pixel the missiles cover, 0 to 1.
        public static double Coverage(int px, int py)
        {
            if (py < Y0 || py >= Y1) return 0;
            int mx = IconSize - 1 - px;
            bool left = px >= X0 && px < X1;
            // The mirror axis is not on a pixel border, so the right missile's
            // pixels are found through their sub-samples, not by index.
            bool right = mx >= X0 - 1 && mx < X1 + 1;
            if (!left && !right) return 0;
            int hit = 0;
            for (int i = 0; i < Samples; i++)
                for (int j = 0; j < Samples; j++)
                    if (Inside(px + (i + 0.5) / Samples, py + (j + 0.5) / Samples)) hit++;
            return hit / (double)(Samples * Samples);
        }

        // The blur kernel: a normalised Gaussian, 2 * Radius + 1 taps.
        public static double[] Kernel()
        {
            var k = new double[2 * Radius + 1];
            double sum = 0;
            for (int i = -Radius; i <= Radius; i++)
            {
                k[i + Radius] = Math.Exp(-0.5 * (i / Sigma) * (i / Sigma));
                sum += k[i + Radius];
            }
            for (int i = 0; i < k.Length; i++) k[i] /= sum;
            return k;
        }

        // A separable blur of a size x size image (row-major), zero outside.
        public static double[] Blur(double[] image, int size)
        {
            double[] k = Kernel();
            var rows = new double[image.Length];
            var result = new double[image.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double s = 0;
                    for (int t = -Radius; t <= Radius; t++)
                    {
                        int xx = x + t;
                        if (xx >= 0 && xx < size) s += k[t + Radius] * image[y * size + xx];
                    }
                    rows[y * size + x] = s;
                }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double s = 0;
                    for (int t = -Radius; t <= Radius; t++)
                    {
                        int yy = y + t;
                        if (yy >= 0 && yy < size) s += k[t + Radius] * rows[yy * size + x];
                    }
                    result[y * size + x] = s;
                }
            return result;
        }

        // Both missiles with the soft edge, 0 to 1, image rows (top first).
        public static double[] SoftCoverage()
        {
            var cover = new double[IconSize * IconSize];
            for (int y = Y0; y < Y1; y++)
                for (int x = 0; x < IconSize; x++)
                    cover[y * IconSize + x] = Coverage(x, y);
            return Blur(cover, IconSize);
        }

        // The painted alpha: the higher of the icon's and the missiles'.
        public static byte PaintedAlpha(byte existing, double soft)
        {
            double added = Math.Round(soft * 255);
            return added > existing ? (byte)added : existing;
        }

        // Paints the missiles into an RGBA32 pixel buffer of the 256 x 256
        // icon, rows from the bottom as Unity keeps them, then mirrors the left
        // half onto the right. Returns how many pixels' alpha differs from the
        // icon afterwards; whitened = how many had other RGB than white, mirrored =
        // how many pixels of the right half the mirror changed.
        public static int Paint(byte[] rgba, int width, int height, out int whitened, out int mirrored)
        {
            if (rgba == null) throw new ArgumentNullException(nameof(rgba));
            if (width != IconSize || height != IconSize || rgba.Length != width * height * 4)
                throw new ArgumentException($"the icon is {width} x {height} ({rgba.Length} bytes), expected {IconSize} x {IconSize} RGBA32");
            byte[] before = (byte[])rgba.Clone();
            PaintMissiles(rgba, out whitened);
            mirrored = MirrorLeftHalf(rgba, width, height);
            int changed = 0;
            for (int i = 3; i < rgba.Length; i += 4)
                if (rgba[i] != before[i]) changed++;
            return changed;
        }

        // The missiles alone (both sides, no mirror). Returns how many pixels got more alpha.
        public static int PaintMissiles(byte[] rgba, out int whitened)
        {
            int width = IconSize, height = IconSize;
            if (rgba == null) throw new ArgumentNullException(nameof(rgba));
            if (rgba.Length != width * height * 4)
                throw new ArgumentException($"{rgba.Length} bytes, expected {IconSize} x {IconSize} RGBA32");
            double[] soft = SoftCoverage();
            int painted = 0;
            whitened = 0;
            for (int y = 0; y < height; y++)
            {
                int row = TextureRow(y, height);
                for (int x = 0; x < width; x++)
                {
                    int i = (row * width + x) * 4;
                    if (rgba[i] != 255 || rgba[i + 1] != 255 || rgba[i + 2] != 255)
                    {
                        rgba[i] = rgba[i + 1] = rgba[i + 2] = 255;
                        whitened++;
                    }
                    byte alpha = PaintedAlpha(rgba[i + 3], soft[y * IconSize + x]);
                    if (alpha == rgba[i + 3]) continue;
                    rgba[i + 3] = alpha;
                    painted++;
                }
            }
            return painted;
        }

        // Column x of every row gets column width - 1 - x for the right half
        // (whole pixels, RGBA). Returns how many pixels changed.
        public static int MirrorLeftHalf(byte[] rgba, int width, int height)
        {
            int changed = 0;
            for (int row = 0; row < height; row++)
                for (int x = width - width / 2; x < width; x++)
                {
                    int to = (row * width + x) * 4, from = (row * width + width - 1 - x) * 4;
                    bool differs = false;
                    for (int c = 0; c < 4; c++)
                    {
                        if (rgba[to + c] == rgba[from + c]) continue;
                        rgba[to + c] = rgba[from + c];
                        differs = true;
                    }
                    if (differs) changed++;
                }
            return changed;
        }

        // Unity textures count rows from the bottom.
        public static int TextureRow(int imageRow, int height) => height - 1 - imageRow;
    }
}
