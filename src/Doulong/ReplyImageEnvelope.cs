using System;
using System.Buffers.Binary;

namespace Doulong;

internal static class ReplyImageEnvelope
{
	internal const int ByteLimit = 12582912;

	internal const int EdgeLimit = 4096;

	internal const int PixelLimit = 12000000;

	private static ReadOnlySpan<byte> PngSignature => new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 };

	internal static bool ValidPng(ReadOnlySpan<byte> data)
	{
		if (data.Length < 45 || data.Length > 12582912 || !data.Slice(0, 8).SequenceEqual(PngSignature) || !data.Slice(12, 4).SequenceEqual("IHDR"u8) || BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8, 4)) != 13)
		{
			return false;
		}
		uint num = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16, 4));
		uint num2 = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20, 4));
		if (num != 0 && num2 != 0 && num <= 4096 && num2 <= 4096)
		{
			return (ulong)((long)num * (long)num2) <= 12000000uL;
		}
		return false;
	}
}
