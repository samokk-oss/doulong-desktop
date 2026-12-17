using System;
using System.Buffers.Binary;
using System.IO;

namespace Doulong;

internal static class ReplyImageEnvelope
{
    internal const int ByteLimit=12*1024*1024, EdgeLimit=4096, PixelLimit=12000000;
    private static ReadOnlySpan<byte> PngSignature=>new byte[]{137,80,78,71,13,10,26,10};
    internal static bool ValidPng(ReadOnlySpan<byte> data)
    {
        if(data.Length<45 || data.Length>ByteLimit || !data[..8].SequenceEqual(PngSignature) ||
           !data.Slice(12,4).SequenceEqual("IHDR"u8) || BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8,4))!=13)return false;
        uint w=BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16,4));
        uint h=BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20,4));
        return w>0 && h>0 && w<=EdgeLimit && h<=EdgeLimit && (ulong)w*h<=PixelLimit;
    }
}
