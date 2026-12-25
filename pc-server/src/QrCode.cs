using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace PcDeck
{
    // Minimal QR Code (Model 2) encoder: byte mode, error correction M, versions 1..9.
    internal static class QrCode
    {
        private static readonly int[] RawCodewords = { 0, 26, 44, 70, 100, 134, 172, 196, 242, 292 };
        private static readonly int[] DataCodewords = { 0, 16, 28, 44, 64, 86, 108, 124, 154, 182 };
        private static readonly int[] EccPerBlock = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22 };
        private static readonly int[] Blocks1 = { 0, 1, 1, 1, 2, 2, 4, 4, 2, 3 };
        private static readonly int[] DataPerBlock1 = { 0, 16, 28, 44, 32, 43, 27, 31, 38, 36 };
        private static readonly int[] Blocks2 = { 0, 0, 0, 0, 0, 0, 0, 0, 2, 2 };
        private static readonly int[] DataPerBlock2 = { 0, 0, 0, 0, 0, 0, 0, 0, 39, 37 };

        public static Bitmap Render(string text, int targetPixels)
        {
            bool[,] modules = Encode(text);
            if (modules == null) return null;
            int size = modules.GetLength(0);
            int total = size + 8;
            int scale = targetPixels / total;
            if (scale < 2) scale = 2;
            int dim = total * scale;
            Bitmap bmp = new Bitmap(dim, dim);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                using (SolidBrush brush = new SolidBrush(Color.Black))
                {
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            if (modules[y, x])
                                g.FillRectangle(brush, (x + 4) * scale, (y + 4) * scale, scale, scale);
                        }
                    }
                }
            }
            return bmp;
        }

        public static bool[,] Encode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            int version = 0;
            for (int v = 1; v <= 9; v++)
            {
                if (bytes.Length <= DataCodewords[v] - 2) { version = v; break; }
            }
            if (version == 0) return null;
            byte[] data = BuildDataCodewords(bytes, version);
            byte[] all = AddEccAndInterleave(data, version);
            return BuildMatrix(version, all);
        }

        private static byte[] BuildDataCodewords(byte[] bytes, int version)
        {
            int capacityBits = DataCodewords[version] * 8;
            List<bool> bits = new List<bool>(capacityBits);
            AppendBits(bits, 0x4, 4);
            AppendBits(bits, bytes.Length, 8);
            for (int i = 0; i < bytes.Length; i++) AppendBits(bits, bytes[i], 8);
            int term = Math.Min(4, capacityBits - bits.Count);
            for (int i = 0; i < term; i++) bits.Add(false);
            while (bits.Count % 8 != 0) bits.Add(false);
            byte[] result = new byte[DataCodewords[version]];
            int idx = 0;
            for (int i = 0; i < bits.Count; i += 8)
            {
                int b = 0;
                for (int j = 0; j < 8; j++) b = (b << 1) | (bits[i + j] ? 1 : 0);
                result[idx++] = (byte)b;
            }
            byte[] pad = { 0xEC, 0x11 };
            int p = 0;
            while (idx < result.Length)
            {
                result[idx++] = pad[p];
                p = 1 - p;
            }
            return result;
        }

        private static void AppendBits(List<bool> bits, int value, int length)
        {
            for (int i = length - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0);
        }

        private static byte[] AddEccAndInterleave(byte[] data, int version)
        {
            int numBlocks = Blocks1[version] + Blocks2[version];
            int ecLen = EccPerBlock[version];
            int offset = 0;
            byte[][] dataBlocks = new byte[numBlocks][];
            byte[][] eccBlocks = new byte[numBlocks][];
            byte[] divisor = ReedSolomonDivisor(ecLen);
            for (int i = 0; i < numBlocks; i++)
            {
                int len = i < Blocks1[version] ? DataPerBlock1[version] : DataPerBlock2[version];
                dataBlocks[i] = new byte[len];
                Array.Copy(data, offset, dataBlocks[i], 0, len);
                offset += len;
                eccBlocks[i] = ReedSolomonRemainder(dataBlocks[i], divisor);
            }
            byte[] result = new byte[RawCodewords[version]];
            int k = 0;
            int maxData = 0;
            for (int i = 0; i < numBlocks; i++)
                if (dataBlocks[i].Length > maxData) maxData = dataBlocks[i].Length;
            for (int i = 0; i < maxData; i++)
                for (int b = 0; b < numBlocks; b++)
                    if (i < dataBlocks[b].Length) result[k++] = dataBlocks[b][i];
            for (int i = 0; i < ecLen; i++)
                for (int b = 0; b < numBlocks; b++)
                    result[k++] = eccBlocks[b][i];
            return result;
        }

        private static byte[] ReedSolomonDivisor(int degree)
        {
            byte[] result = new byte[degree];
            result[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    result[j] = (byte)GfMultiply(result[j] & 0xFF, root);
                    if (j + 1 < degree) result[j] ^= result[j + 1];
                }
                root = GfMultiply(root, 0x02);
            }
            return result;
        }

        private static byte[] ReedSolomonRemainder(byte[] data, byte[] divisor)
        {
            byte[] result = new byte[divisor.Length];
            for (int i = 0; i < data.Length; i++)
            {
                int factor = (data[i] ^ result[0]) & 0xFF;
                for (int j = 0; j < result.Length - 1; j++) result[j] = result[j + 1];
                result[result.Length - 1] = 0;
                for (int j = 0; j < result.Length; j++)
                    result[j] ^= (byte)GfMultiply(divisor[j] & 0xFF, factor);
            }
            return result;
        }

        private static int GfMultiply(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return z & 0xFF;
        }

        private static bool[,] BuildMatrix(int version, byte[] codewords)
        {
            int size = version * 4 + 17;
            bool[,] modules = new bool[size, size];
            bool[,] func = new bool[size, size];

            for (int i = 0; i < size; i++)
            {
                SetFunction(modules, func, 6, i, i % 2 == 0);
                SetFunction(modules, func, i, 6, i % 2 == 0);
            }
            DrawFinder(modules, func, 3, 3);
            DrawFinder(modules, func, size - 4, 3);
            DrawFinder(modules, func, 3, size - 4);
            int[] pos = AlignmentPatternPositions(version, size);
            for (int i = 0; i < pos.Length; i++)
            {
                for (int j = 0; j < pos.Length; j++)
                {
                    if ((i == 0 && j == 0) || (i == 0 && j == pos.Length - 1) || (i == pos.Length - 1 && j == 0)) continue;
                    DrawAlignment(modules, func, pos[i], pos[j]);
                }
            }
            DrawFormatBits(modules, func, size, 0);
            if (version >= 7) DrawVersion(modules, func, size, version);

            DrawCodewords(modules, func, codewords);

            int bestMask = 0;
            int bestPenalty = int.MaxValue;
            for (int m = 0; m < 8; m++)
            {
                ApplyMask(modules, func, m);
                DrawFormatBits(modules, func, size, m);
                int penalty = Penalty(modules);
                ApplyMask(modules, func, m);
                if (penalty < bestPenalty)
                {
                    bestPenalty = penalty;
                    bestMask = m;
                }
            }
            ApplyMask(modules, func, bestMask);
            DrawFormatBits(modules, func, size, bestMask);
            return modules;
        }

        private static void SetFunction(bool[,] modules, bool[,] func, int x, int y, bool dark)
        {
            modules[y, x] = dark;
            func[y, x] = true;
        }

        private static void DrawFinder(bool[,] modules, bool[,] func, int cx, int cy)
        {
            int size = modules.GetLength(0);
            for (int dy = -4; dy <= 4; dy++)
            {
                for (int dx = -4; dx <= 4; dx++)
                {
                    int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    int x = cx + dx;
                    int y = cy + dy;
                    if (x >= 0 && x < size && y >= 0 && y < size)
                        SetFunction(modules, func, x, y, dist != 2 && dist != 4);
                }
            }
        }

        private static void DrawAlignment(bool[,] modules, bool[,] func, int cx, int cy)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    SetFunction(modules, func, cx + dx, cy + dy, dist != 1);
                }
            }
        }

        private static int[] AlignmentPatternPositions(int version, int size)
        {
            if (version == 1) return new int[0];
            int numAlign = version / 7 + 2;
            int step = (version * 4 + numAlign * 2 + 1) / (numAlign * 2 - 2) * 2;
            int[] result = new int[numAlign];
            result[0] = 6;
            int p = size - 7;
            for (int i = numAlign - 1; i >= 1; i--)
            {
                result[i] = p;
                p -= step;
            }
            return result;
        }

        private static void DrawFormatBits(bool[,] modules, bool[,] func, int size, int mask)
        {
            int data = mask; // ECC level M has format bits 00
            int rem = data;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int bits = ((data << 10) | rem) ^ 0x5412;

            for (int i = 0; i <= 5; i++) SetFunction(modules, func, 8, i, GetBit(bits, i));
            SetFunction(modules, func, 8, 7, GetBit(bits, 6));
            SetFunction(modules, func, 8, 8, GetBit(bits, 7));
            SetFunction(modules, func, 7, 8, GetBit(bits, 8));
            for (int i = 9; i < 15; i++) SetFunction(modules, func, 14 - i, 8, GetBit(bits, i));

            for (int i = 0; i < 8; i++) SetFunction(modules, func, size - 1 - i, 8, GetBit(bits, i));
            for (int i = 8; i < 15; i++) SetFunction(modules, func, 8, size - 15 + i, GetBit(bits, i));
            SetFunction(modules, func, 8, size - 8, true);
        }

        private static void DrawVersion(bool[,] modules, bool[,] func, int size, int version)
        {
            int rem = version;
            for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            int bits = (version << 12) | rem;
            for (int i = 0; i < 18; i++)
            {
                bool bit = GetBit(bits, i);
                int a = size - 11 + i % 3;
                int b = i / 3;
                SetFunction(modules, func, a, b, bit);
                SetFunction(modules, func, b, a, bit);
            }
        }

        private static void DrawCodewords(bool[,] modules, bool[,] func, byte[] data)
        {
            int size = modules.GetLength(0);
            int i = 0;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        bool upward = ((right + 1) & 2) == 0;
                        int y = upward ? size - 1 - vert : vert;
                        if (!func[y, x] && i < data.Length * 8)
                        {
                            modules[y, x] = GetBit(data[i >> 3], 7 - (i & 7));
                            i++;
                        }
                    }
                }
            }
        }

        private static void ApplyMask(bool[,] modules, bool[,] func, int mask)
        {
            int size = modules.GetLength(0);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool invert;
                    switch (mask)
                    {
                        case 0: invert = (x + y) % 2 == 0; break;
                        case 1: invert = y % 2 == 0; break;
                        case 2: invert = x % 3 == 0; break;
                        case 3: invert = (x + y) % 3 == 0; break;
                        case 4: invert = (x / 3 + y / 2) % 2 == 0; break;
                        case 5: invert = x * y % 2 + x * y % 3 == 0; break;
                        case 6: invert = (x * y % 2 + x * y % 3) % 2 == 0; break;
                        default: invert = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                    }
                    if (invert && !func[y, x]) modules[y, x] = !modules[y, x];
                }
            }
        }

        private static bool GetBit(int value, int i)
        {
            return ((value >> i) & 1) != 0;
        }

        private static int Penalty(bool[,] modules)
        {
            int size = modules.GetLength(0);
            int result = 0;
            for (int y = 0; y < size - 1; y++)
            {
                for (int x = 0; x < size - 1; x++)
                {
                    bool color = modules[y, x];
                    if (color == modules[y, x + 1] && color == modules[y + 1, x] && color == modules[y + 1, x + 1])
                        result += 3;
                }
            }
            for (int y = 0; y < size; y++)
            {
                bool runColor = false;
                int runLen = 0;
                int[] hist = new int[7];
                for (int x = 0; x < size; x++)
                {
                    if (modules[y, x] == runColor)
                    {
                        runLen++;
                        if (runLen == 5) result += 3;
                        else if (runLen > 5) result++;
                    }
                    else
                    {
                        FinderAddHistory(runLen, hist, size);
                        if (!runColor) result += FinderCountPatterns(hist) * 40;
                        runColor = modules[y, x];
                        runLen = 1;
                    }
                }
                result += FinderTerminate(runColor, runLen, hist, size) * 40;
            }
            for (int x = 0; x < size; x++)
            {
                bool runColor = false;
                int runLen = 0;
                int[] hist = new int[7];
                for (int y = 0; y < size; y++)
                {
                    if (modules[y, x] == runColor)
                    {
                        runLen++;
                        if (runLen == 5) result += 3;
                        else if (runLen > 5) result++;
                    }
                    else
                    {
                        FinderAddHistory(runLen, hist, size);
                        if (!runColor) result += FinderCountPatterns(hist) * 40;
                        runColor = modules[y, x];
                        runLen = 1;
                    }
                }
                result += FinderTerminate(runColor, runLen, hist, size) * 40;
            }
            int dark = 0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (modules[y, x]) dark++;
            int total = size * size;
            int k = (Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1;
            result += k * 10;
            return result;
        }

        private static void FinderAddHistory(int runLen, int[] hist, int size)
        {
            if (hist[0] == 0) runLen += size;
            for (int i = hist.Length - 1; i >= 1; i--) hist[i] = hist[i - 1];
            hist[0] = runLen;
        }

        private static int FinderCountPatterns(int[] hist)
        {
            int n = hist[1];
            bool core = n > 0 && hist[2] == n && hist[3] == n * 3 && hist[4] == n && hist[5] == n;
            int res = 0;
            if (core && hist[0] >= n * 4 && hist[6] >= n) res++;
            if (core && hist[6] >= n * 4 && hist[0] >= n) res++;
            return res;
        }

        private static int FinderTerminate(bool currentColor, int currentLen, int[] hist, int size)
        {
            if (currentColor)
            {
                FinderAddHistory(currentLen, hist, size);
                currentLen = 0;
            }
            currentLen += size;
            FinderAddHistory(currentLen, hist, size);
            return FinderCountPatterns(hist);
        }
    }
}
