using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using Xunit;

namespace ImageMagitek.UnitTests;

public static class PngSuite
{
    /// <summary>
    /// Corrupt only in a chunk CRC, which neither stb_image nor the paletted reader verifies.
    /// </summary>
    private static readonly string[] _crcOnlyCorrupt = ["xcsn0g01.png", "xhdn0g08.png"];

    public static string PathOf(string name) => Path.Combine(TestPaths.PngSuiteDirectory, name);

    public static TheoryData<string> Valid => Files(name => name[0] != 'x');

    public static TheoryData<string> Corrupt => Files(name => name[0] == 'x' && !_crcOnlyCorrupt.Contains(name));

    public static TheoryData<string> InterlacedWithCounterpart =>
        Files(name => name[0] != 'x' && name[3] == 'i' && File.Exists(PathOf(NonInterlacedName(name))));

    public static TheoryData<string> Paletted => Files(name => name[0] != 'x' && ReadHeader(name).ColorType == 3);

    public static string NonInterlacedName(string name) => string.Concat(name.AsSpan(0, 3), "n", name.AsSpan(4));

    public static (int Width, int Height, byte ColorType, bool Interlaced) ReadHeader(string name)
    {
        var bytes = File.ReadAllBytes(PathOf(name));
        return (BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)),
            bytes[25], bytes[28] != 0);
    }

    private static TheoryData<string> Files(Func<string, bool> predicate) =>
        new(Directory.GetFiles(TestPaths.PngSuiteDirectory, "*.png").Select(Path.GetFileName).Select(x => x!).Where(predicate).Order());
}
