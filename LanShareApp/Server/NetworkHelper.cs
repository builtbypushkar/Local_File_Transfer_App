using System.Drawing;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace LanShareApp.Server;

/// <summary>
/// Detects active local IPv4 addresses suitable for LAN and mobile hotspot connections.
/// </summary>
public static class NetworkHelper
{
    private static readonly string[] VirtualAdapterKeywords =
    [
        "virtual",
        "vmware",
        "virtualbox",
        "vbox",
        "hyper-v",
        "vethernet",
        "wsl",
        "loopback",
        "tap-",
        "tun",
        "wireguard",
        "tailscale",
        "zerotier",
        "bluetooth",
        "npcap"
    ];

    /// <summary>
    /// Returns the best active local IPv4 address (Wi-Fi / mobile hotspot / Ethernet),
    /// ignoring loopback and inactive interfaces, falling back to 127.0.0.1 if none is found.
    /// </summary>
    public static string GetLocalIPv4Address()
    {
        IReadOnlyList<string> candidates = GetCandidateLocalIPv4Addresses();
        return candidates.Count > 0 ? candidates[0] : IPAddress.Loopback.ToString();
    }

    /// <summary>
    /// Returns all active non-loopback IPv4 addresses ordered from highest to lowest LAN suitability.
    /// </summary>
    public static IReadOnlyList<string> GetCandidateLocalIPv4Addresses()
    {
        var scored = new List<(int Score, string Address)>();

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            IPInterfaceProperties ipProperties;
            try
            {
                ipProperties = nic.GetIPProperties();
            }
            catch
            {
                continue;
            }

            bool hasGateway = ipProperties.GatewayAddresses.Any(
                g => g.Address.AddressFamily == AddressFamily.InterNetwork &&
                     !IPAddress.IsLoopback(g.Address) &&
                     !g.Address.Equals(IPAddress.Any));

            bool isVirtual = IsVirtualAdapter(nic);

            foreach (UnicastIPAddressInformation unicast in ipProperties.UnicastAddresses)
            {
                IPAddress addr = unicast.Address;
                if (addr.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(addr))
                {
                    continue;
                }

                byte[] bytes = addr.GetAddressBytes();
                // Ignore APIPA link-local addresses (169.254.x.x)
                if (bytes[0] == 169 && bytes[1] == 254)
                {
                    continue;
                }

                int score = ScoreCandidate(nic.NetworkInterfaceType, bytes, hasGateway, isVirtual);
                scored.Add((score, addr.ToString()));
            }
        }

        return scored
            .OrderByDescending(item => item.Score)
            .Select(item => item.Address)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static int ScoreCandidate(
        NetworkInterfaceType interfaceType,
        byte[] ipv4Bytes,
        bool hasGateway,
        bool isVirtual)
    {
        int score = 0;

        if (!isVirtual)
        {
            score += 100;
        }

        if (interfaceType == NetworkInterfaceType.Wireless80211)
        {
            score += 50;
        }
        else if (interfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet)
        {
            score += 40;
        }

        if (hasGateway)
        {
            score += 30;
        }

        if (IsPrivateLanAddress(ipv4Bytes))
        {
            score += 20;
        }

        // Windows Mobile Hotspot typically assigns 192.168.137.1 to the host adapter.
        if (ipv4Bytes[0] == 192 && ipv4Bytes[1] == 168 && ipv4Bytes[2] == 137 && ipv4Bytes[3] == 1)
        {
            score += 25;
        }

        return score;
    }

    private static bool IsPrivateLanAddress(byte[] b)
    {
        if (b[0] == 10)
        {
            return true;
        }

        if (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
        {
            return true;
        }

        return b[0] == 192 && b[1] == 168;
    }

    private static bool IsVirtualAdapter(NetworkInterface nic)
    {
        string combined = $"{nic.Name} {nic.Description}".ToLowerInvariant();
        foreach (string keyword in VirtualAdapterKeywords)
        {
            if (combined.Contains(keyword, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>
/// Pure offline ISO/IEC 18004 QR Code encoder (Byte mode, ECC Level M, Versions 1-6) with zero external dependencies.
/// </summary>
internal static class OfflineQrCodeGenerator
{
    private readonly record struct VersionSpec(int Version, int DataCodewords, int Blocks, int BlockDataCodewords, int BlockEcCodewords);

    private static readonly VersionSpec[] Specs =
    [
        new(1, 16, 1, 16, 10),
        new(2, 28, 1, 28, 16),
        new(3, 44, 1, 44, 26),
        new(4, 64, 2, 32, 18),
        new(5, 86, 2, 43, 24),
        new(6, 108, 4, 27, 16)
    ];

    private static readonly byte[] GfExp = new byte[512];
    private static readonly byte[] GfLog = new byte[256];

    static OfflineQrCodeGenerator()
    {
        int x = 1;
        for (int i = 0; i < 255; i++)
        {
            GfExp[i] = (byte)x;
            GfLog[x] = (byte)i;
            x <<= 1;
            if ((x & 0x100) != 0)
            {
                x ^= 0x11D;
            }
        }

        for (int i = 255; i < 512; i++)
        {
            GfExp[i] = GfExp[i - 255];
        }
    }

    public static Bitmap RenderBitmap(string content, int targetSizePx, Color darkColor, Color lightColor)
    {
        bool[,] matrix = Encode(content);
        int modules = matrix.GetLength(0);
        const int quietZone = 3;
        int totalModules = modules + quietZone * 2;
        int scale = Math.Max(2, targetSizePx / totalModules);
        int imgSize = totalModules * scale;

        var bitmap = new Bitmap(imgSize, imgSize);
        using Graphics g = Graphics.FromImage(bitmap);
        g.Clear(lightColor);

        using var brush = new SolidBrush(darkColor);
        for (int r = 0; r < modules; r++)
        {
            for (int c = 0; c < modules; c++)
            {
                if (matrix[r, c])
                {
                    g.FillRectangle(brush, (c + quietZone) * scale, (r + quietZone) * scale, scale, scale);
                }
            }
        }

        return bitmap;
    }

    public static bool[,] Encode(string text)
    {
        byte[] payload = Encoding.UTF8.GetBytes(text);
        VersionSpec spec = SelectVersion(payload.Length);
        byte[] dataCodewords = BuildDataCodewords(payload, spec);
        byte[] allCodewords = InterleaveWithEcc(dataCodewords, spec);

        int size = 17 + spec.Version * 4;
        var modules = new bool[size, size];
        var isFunction = new bool[size, size];

        DrawFunctionPatterns(modules, isFunction, spec.Version, size);
        PlaceCodewords(modules, isFunction, allCodewords, size);

        int bestMask = SelectBestMask(modules, isFunction, size);
        ApplyMask(modules, isFunction, size, bestMask);
        DrawFormatBits(modules, size, bestMask);

        return modules;
    }

    private static VersionSpec SelectVersion(int byteLength)
    {
        foreach (VersionSpec spec in Specs)
        {
            // 4-bit mode (0100) + 8-bit count + payload bytes <= DataCodewords * 8
            int requiredBits = 4 + 8 + byteLength * 8;
            if (requiredBits <= spec.DataCodewords * 8)
            {
                return spec;
            }
        }

        throw new ArgumentException("Text is too long for QR versions 1-6.");
    }

    private static byte[] BuildDataCodewords(byte[] payload, VersionSpec spec)
    {
        var bits = new List<bool>(spec.DataCodewords * 8);
        AppendBits(bits, 0b0100, 4); // Byte mode
        AppendBits(bits, payload.Length, 8);
        foreach (byte b in payload)
        {
            AppendBits(bits, b, 8);
        }

        int capacityBits = spec.DataCodewords * 8;
        int terminator = Math.Min(4, capacityBits - bits.Count);
        AppendBits(bits, 0, terminator);

        while (bits.Count % 8 != 0)
        {
            bits.Add(false);
        }

        var codewords = new byte[spec.DataCodewords];
        int byteCount = bits.Count / 8;
        for (int i = 0; i < byteCount; i++)
        {
            byte val = 0;
            for (int bit = 0; bit < 8; bit++)
            {
                if (bits[i * 8 + bit])
                {
                    val |= (byte)(1 << (7 - bit));
                }
            }
            codewords[i] = val;
        }

        byte[] padBytes = [0xEC, 0x11];
        for (int i = byteCount; i < codewords.Length; i++)
        {
            codewords[i] = padBytes[(i - byteCount) % 2];
        }

        return codewords;
    }

    private static byte[] InterleaveWithEcc(byte[] dataCodewords, VersionSpec spec)
    {
        byte[] generator = BuildReedSolomonDivisor(spec.BlockEcCodewords);
        var dataBlocks = new byte[spec.Blocks][];
        var ecBlocks = new byte[spec.Blocks][];

        for (int b = 0; b < spec.Blocks; b++)
        {
            var blockData = new byte[spec.BlockDataCodewords];
            Array.Copy(dataCodewords, b * spec.BlockDataCodewords, blockData, 0, spec.BlockDataCodewords);
            dataBlocks[b] = blockData;
            ecBlocks[b] = ComputeReedSolomonRemainder(blockData, generator);
        }

        var result = new List<byte>(spec.Blocks * (spec.BlockDataCodewords + spec.BlockEcCodewords));
        for (int i = 0; i < spec.BlockDataCodewords; i++)
        {
            for (int b = 0; b < spec.Blocks; b++)
            {
                result.Add(dataBlocks[b][i]);
            }
        }

        for (int i = 0; i < spec.BlockEcCodewords; i++)
        {
            for (int b = 0; b < spec.Blocks; b++)
            {
                result.Add(ecBlocks[b][i]);
            }
        }

        return result.ToArray();
    }

    private static byte[] BuildReedSolomonDivisor(int degree)
    {
        var result = new byte[degree];
        result[degree - 1] = 1;
        byte root = 1;

        for (int i = 0; i < degree; i++)
        {
            for (int j = 0; j < degree; j++)
            {
                result[j] = GfMultiply(result[j], root);
                if (j + 1 < degree)
                {
                    result[j] ^= result[j + 1];
                }
            }
            root = GfMultiply(root, 0x02);
        }

        return result;
    }

    private static byte[] ComputeReedSolomonRemainder(byte[] data, byte[] divisor)
    {
        var remainder = new byte[divisor.Length];
        foreach (byte b in data)
        {
            byte factor = (byte)(b ^ remainder[0]);
            Array.Copy(remainder, 1, remainder, 0, remainder.Length - 1);
            remainder[^1] = 0;
            for (int i = 0; i < divisor.Length; i++)
            {
                remainder[i] ^= GfMultiply(divisor[i], factor);
            }
        }

        return remainder;
    }

    private static byte GfMultiply(byte a, byte b)
    {
        if (a == 0 || b == 0)
        {
            return 0;
        }

        return GfExp[GfLog[a] + GfLog[b]];
    }

    private static void DrawFunctionPatterns(bool[,] modules, bool[,] isFunction, int version, int size)
    {
        // Timing patterns
        for (int i = 0; i < size; i++)
        {
            SetFunctionModule(modules, isFunction, 6, i, i % 2 == 0);
            SetFunctionModule(modules, isFunction, i, 6, i % 2 == 0);
        }

        // Finder patterns + separators
        DrawFinderPattern(modules, isFunction, 3, 3, size);
        DrawFinderPattern(modules, isFunction, size - 4, 3, size);
        DrawFinderPattern(modules, isFunction, 3, size - 4, size);

        // Single alignment pattern for versions 2-6
        if (version >= 2)
        {
            int pos = size - 7;
            for (int dr = -2; dr <= 2; dr++)
            {
                for (int dc = -2; dc <= 2; dc++)
                {
                    bool dark = Math.Max(Math.Abs(dr), Math.Abs(dc)) != 1;
                    SetFunctionModule(modules, isFunction, pos + dr, pos + dc, dark);
                }
            }
        }

        // Reserve format info areas (and always-dark module)
        for (int i = 0; i <= 8; i++)
        {
            if (i != 6)
            {
                SetFunctionModule(modules, isFunction, 8, i, false);
                SetFunctionModule(modules, isFunction, i, 8, false);
            }
        }

        for (int i = 0; i < 8; i++)
        {
            SetFunctionModule(modules, isFunction, 8, size - 1 - i, false);
        }

        for (int i = 0; i < 7; i++)
        {
            SetFunctionModule(modules, isFunction, size - 1 - i, 8, false);
        }

        SetFunctionModule(modules, isFunction, size - 8, 8, true);
    }

    private static void DrawFinderPattern(bool[,] modules, bool[,] isFunction, int centerRow, int centerCol, int size)
    {
        for (int dr = -4; dr <= 4; dr++)
        {
            for (int dc = -4; dc <= 4; dc++)
            {
                int r = centerRow + dr;
                int c = centerCol + dc;
                if (r < 0 || r >= size || c < 0 || c >= size)
                {
                    continue;
                }

                int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                bool dark = dist != 2 && dist != 4;
                SetFunctionModule(modules, isFunction, r, c, dark);
            }
        }
    }

    private static void PlaceCodewords(bool[,] modules, bool[,] isFunction, byte[] data, int size)
    {
        int bitIndex = 0;
        int totalBits = data.Length * 8;

        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6)
            {
                right = 5;
            }

            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int c = right - j;
                    bool upward = ((right + 1) & 2) == 0;
                    int r = upward ? size - 1 - vert : vert;

                    if (!isFunction[r, c] && bitIndex < totalBits)
                    {
                        modules[r, c] = ((data[bitIndex >> 3] >> (7 - (bitIndex & 7))) & 1) != 0;
                        bitIndex++;
                    }
                }
            }
        }
    }

    private static int SelectBestMask(bool[,] modules, bool[,] isFunction, int size)
    {
        int bestMask = 0;
        int minPenalty = int.MaxValue;

        for (int mask = 0; mask < 8; mask++)
        {
            ApplyMask(modules, isFunction, size, mask);
            DrawFormatBits(modules, size, mask);
            int penalty = ComputePenalty(modules, size);
            if (penalty < minPenalty)
            {
                minPenalty = penalty;
                bestMask = mask;
            }
            ApplyMask(modules, isFunction, size, mask);
        }

        return bestMask;
    }

    private static void ApplyMask(bool[,] modules, bool[,] isFunction, int size, int mask)
    {
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (isFunction[r, c])
                {
                    continue;
                }

                bool invert = mask switch
                {
                    0 => (r + c) % 2 == 0,
                    1 => r % 2 == 0,
                    2 => c % 3 == 0,
                    3 => (r + c) % 3 == 0,
                    4 => ((r / 2) + (c / 3)) % 2 == 0,
                    5 => ((r * c) % 2) + ((r * c) % 3) == 0,
                    6 => (((r * c) % 2) + ((r * c) % 3)) % 2 == 0,
                    7 => (((r + c) % 2) + ((r * c) % 3)) % 2 == 0,
                    _ => false
                };

                if (invert)
                {
                    modules[r, c] = !modules[r, c];
                }
            }
        }
    }

    private static void DrawFormatBits(bool[,] modules, int size, int mask)
    {
        // ECC Level M = 0b00
        int data = mask;
        int rem = data;
        for (int i = 0; i < 10; i++)
        {
            rem = (rem << 1) ^ (((rem >> 9) & 1) * 0x537);
        }

        int bits = ((data << 10) | rem) ^ 0x5412;

        for (int i = 0; i <= 5; i++)
        {
            modules[8, i] = ((bits >> (14 - i)) & 1) != 0;
        }
        modules[8, 7] = ((bits >> 8) & 1) != 0;
        modules[8, 8] = ((bits >> 7) & 1) != 0;
        modules[7, 8] = ((bits >> 6) & 1) != 0;
        for (int i = 9; i < 15; i++)
        {
            modules[14 - i, 8] = ((bits >> (14 - i)) & 1) != 0;
        }

        for (int i = 0; i < 8; i++)
        {
            modules[8, size - 1 - i] = ((bits >> i) & 1) != 0;
        }
        for (int i = 8; i < 15; i++)
        {
            modules[size - 15 + i, 8] = ((bits >> i) & 1) != 0;
        }
    }

    private static int ComputePenalty(bool[,] modules, int size)
    {
        int penalty = 0;

        for (int r = 0; r < size; r++)
        {
            int runLen = 1;
            for (int c = 1; c < size; c++)
            {
                if (modules[r, c] == modules[r, c - 1])
                {
                    runLen++;
                    if (runLen == 5) penalty += 3;
                    else if (runLen > 5) penalty++;
                }
                else
                {
                    runLen = 1;
                }
            }
        }

        for (int c = 0; c < size; c++)
        {
            int runLen = 1;
            for (int r = 1; r < size; r++)
            {
                if (modules[r, c] == modules[r - 1, c])
                {
                    runLen++;
                    if (runLen == 5) penalty += 3;
                    else if (runLen > 5) penalty++;
                }
                else
                {
                    runLen = 1;
                }
            }
        }

        for (int r = 0; r < size - 1; r++)
        {
            for (int c = 0; c < size - 1; c++)
            {
                bool color = modules[r, c];
                if (modules[r, c + 1] == color && modules[r + 1, c] == color && modules[r + 1, c + 1] == color)
                {
                    penalty += 3;
                }
            }
        }

        int darkCount = 0;
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (modules[r, c]) darkCount++;
            }
        }

        int total = size * size;
        int k = Math.Abs(darkCount * 20 - total * 10) / total;
        penalty += k * 10;
        return penalty;
    }

    private static void SetFunctionModule(bool[,] modules, bool[,] isFunction, int r, int c, bool dark)
    {
        modules[r, c] = dark;
        isFunction[r, c] = true;
    }

    private static void AppendBits(List<bool> bits, int val, int len)
    {
        for (int i = len - 1; i >= 0; i--)
        {
            bits.Add(((val >> i) & 1) != 0);
        }
    }
}
