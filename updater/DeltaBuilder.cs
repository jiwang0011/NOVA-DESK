using System;
using System.Collections.Generic;
using System.IO;

public static class NovaDeltaBuilder
{
    private const int Block = 16384;
    private const ulong Factor = 257;

    // Index fixed blocks in the base and find them at any offset in the new file.
    public static void Build(string basePath, string targetPath, string patchPath)
    {
        byte[] basis = File.ReadAllBytes(basePath);
        byte[] target = File.ReadAllBytes(targetPath);
        var blocks = new Dictionary<ulong, int>();
        ulong power = 1;
        for (int i = 1; i < Block; i++) power = unchecked(power * Factor);
        for (int i = 0; i <= basis.Length - Block; i += Block)
        {
            ulong key = Hash(basis, i);
            if (!blocks.ContainsKey(key)) blocks.Add(key, i);
        }
        using (var writer = new BinaryWriter(File.Create(patchPath)))
        {
            writer.Write(0x31444F4E); // NOD1
            writer.Write((long)target.Length);
            int literalStart = 0;
            int position = 0;
            ulong rolling = target.Length >= Block ? Hash(target, 0) : 0;
            while (position <= target.Length - Block)
            {
                int offset;
                if (blocks.TryGetValue(rolling, out offset) && EqualBlock(basis, offset, target, position))
                {
                    int length = Block;
                    while (length < basis.Length - offset && length < target.Length - position &&
                        basis[offset + length] == target[position + length]) length++;
                    WriteLiteral(writer, target, literalStart, position - literalStart);
                    writer.Write(-length);
                    writer.Write((long)offset);
                    position += length;
                    literalStart = position;
                    if (position <= target.Length - Block) rolling = Hash(target, position);
                    continue;
                }
                if (position < target.Length - Block)
                    rolling = unchecked((rolling - target[position] * power) * Factor + target[position + Block]);
                position++;
            }
            WriteLiteral(writer, target, literalStart, target.Length - literalStart);
        }
    }

    private static ulong Hash(byte[] bytes, int start)
    {
        ulong hash = 0;
        for (int i = start; i < start + Block; i++) hash = unchecked(hash * Factor + bytes[i]);
        return hash;
    }

    private static bool EqualBlock(byte[] basis, int offset, byte[] target, int position)
    {
        for (int i = 0; i < Block; i++)
            if (basis[offset + i] != target[position + i]) return false;
        return true;
    }

    private static void WriteLiteral(BinaryWriter writer, byte[] bytes, int offset, int length)
    {
        if (length == 0) return;
        writer.Write(length);
        writer.Write(bytes, offset, length);
    }
}
