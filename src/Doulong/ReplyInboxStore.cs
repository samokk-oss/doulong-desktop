using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed class ReplyInboxStore(string folder)
{
	private struct Blob
	{
		public int Length;

		public nint Data;
	}

	private const int MaxCount = 1000;

	private const int MaxPng = 8388608;

	private const int MaxFile = 8454144;

	private const int MaxText = 16000;

	private const long MaxTotal = 268435456L;

	private const int Magic = 826427716;

	private const int NoUi = 1;

	private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	internal static ReplyInboxStore Local()
	{
		return new ReplyInboxStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "ReplyInbox"));
	}

	private static bool Ordinary(FileSystemInfo f)
	{
		if (f.Exists)
		{
			return (f.Attributes & FileAttributes.ReparsePoint) == 0;
		}
		return false;
	}

	private bool DirectoryReady()
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(folder);
		if (Ordinary(directoryInfo))
		{
			DirectoryInfo parent = directoryInfo.Parent;
			if (parent != null)
			{
				return Ordinary(parent);
			}
		}
		return false;
	}

	private static bool LooksValid(FileInfo f)
	{
		if (Ordinary(f))
		{
			long length = f.Length;
			if (length > 0)
			{
				return length <= 8454144;
			}
			return false;
		}
		return false;
	}

	private static bool IsFileName(string id)
	{
		Guid result;
		return Guid.TryParseExact(id, "N", out result);
	}

	private FileInfo[] Files()
	{
		return (from f in new DirectoryInfo(folder).GetFiles("*.reply", SearchOption.TopDirectoryOnly)
			where IsFileName(Path.GetFileNameWithoutExtension(f.Name))
			select f).ToArray();
	}

	internal bool TryList(out string[] ids)
	{
		ids = Array.Empty<string>();
		try
		{
			try
			{
				File.GetAttributes(folder);
			}
			catch (FileNotFoundException)
			{
				return true;
			}
			catch (DirectoryNotFoundException)
			{
				return true;
			}
			if (!DirectoryReady())
			{
				return false;
			}
			ids = (from f in (from f in Files()
					orderby f.CreationTimeUtc descending
					select f).ThenByDescending<FileInfo, string>((FileInfo f) => f.Name, StringComparer.Ordinal)
				select Path.GetFileNameWithoutExtension(f.Name)).ToArray();
			return true;
		}
		catch (Exception e) when (Expected(e))
		{
			return false;
		}
	}

	internal bool TryWrite(ReplyInboxEntry entry, out string error)
	{
		error = "收件夹无法保存，回复仍留在这里。";
		string text = null;
		byte[] array = null;
		try
		{
			if (entry.Text.Length > 16000)
			{
				error = "这条回复太长，未收起。";
				return false;
			}
			if (!Directory.Exists(folder))
			{
				Directory.CreateDirectory(folder);
			}
			if (!DirectoryReady())
			{
				return false;
			}
			FileInfo fileInfo = new FileInfo(Path.Combine(folder, "store.lock"));
			if (fileInfo.Exists && !Ordinary(fileInfo))
			{
				return false;
			}
			using (new FileStream(fileInfo.FullName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
			{
				FileInfo[] array2 = Files();
				if (array2.Any((FileInfo f) => !Ordinary(f)))
				{
					return false;
				}
				if (array2.Length >= 1000)
				{
					error = "收件夹已满，请先删除不需要的记录。回复没有收起。";
					return false;
				}
				using MemoryStream memoryStream = new MemoryStream();
				using BinaryWriter binaryWriter = new BinaryWriter(memoryStream, Utf8, leaveOpen: true);
				binaryWriter.Write(826427716);
				binaryWriter.Write(entry.When.ToUnixTimeMilliseconds());
				binaryWriter.Write(entry.Text);
				BitmapSource image = entry.Image;
				if (image != null)
				{
					if (image.PixelWidth > 4096 || image.PixelHeight > 4096 || (long)image.PixelWidth * (long)image.PixelHeight > 8000000)
					{
						error = "图片尺寸超出收件夹上限，回复没有收起。";
						return false;
					}
					using MemoryStream memoryStream2 = new MemoryStream();
					PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
					pngBitmapEncoder.Frames.Add(BitmapFrame.Create(image, null, null, null));
					pngBitmapEncoder.Save(memoryStream2);
					if (memoryStream2.Length > 8388608)
					{
						error = "图片超过 8 MB，回复没有收起。";
						return false;
					}
					binaryWriter.Write((int)memoryStream2.Length);
					memoryStream2.WriteTo(memoryStream);
					if (memoryStream2.TryGetBuffer(out var buffer))
					{
						Array.Clear(buffer.Array, 0, (int)memoryStream2.Length);
					}
				}
				else
				{
					binaryWriter.Write(0);
				}
				binaryWriter.Flush();
				if (!memoryStream.TryGetBuffer(out var buffer2))
				{
					return false;
				}
				array = buffer2.Array;
				byte[] array3 = Transform(array, (int)memoryStream.Length, encrypt: true);
				if (array3 == null || array3.Length > 8454144)
				{
					return false;
				}
				if (array2.Sum((FileInfo f) => f.Length) > 268435456L - (long)array3.Length)
				{
					error = "收件夹已满，请先删除不需要的记录。回复没有收起。";
					return false;
				}
				string text2 = Guid.NewGuid().ToString("N");
				text = Path.Combine(folder, text2 + ".tmp");
				using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					fileStream.Write(array3);
					fileStream.Flush(flushToDisk: true);
				}
				File.Move(text, Path.Combine(folder, text2 + ".reply"));
				text = null;
				error = "";
				return true;
			}
		}
		catch (Exception e) when (Expected(e))
		{
			return false;
		}
		finally
		{
			if (array != null)
			{
				Array.Clear(array);
			}
			if (text != null)
			{
				try
				{
					File.Delete(text);
				}
				catch (Exception e2) when (Expected(e2))
				{
				}
			}
		}
	}

	internal ReplyInboxEntry? Read(string id)
	{
		if (!IsFileName(id))
		{
			return null;
		}
		byte[] array = null;
		try
		{
			if (!DirectoryReady())
			{
				return null;
			}
			FileInfo fileInfo = new FileInfo(Path.Combine(folder, id + ".reply"));
			if (!LooksValid(fileInfo))
			{
				return null;
			}
			byte[] array2 = File.ReadAllBytes(fileInfo.FullName);
			if (array2.Length > 8454144)
			{
				return null;
			}
			array = Transform(array2, array2.Length, encrypt: false);
			if (array == null)
			{
				return null;
			}
			using MemoryStream memoryStream = new MemoryStream(array, writable: false);
			using BinaryReader binaryReader = new BinaryReader(memoryStream, Utf8);
			if (binaryReader.ReadInt32() != 826427716)
			{
				return null;
			}
			DateTimeOffset when = DateTimeOffset.FromUnixTimeMilliseconds(binaryReader.ReadInt64()).ToLocalTime();
			string text = binaryReader.ReadString();
			if (text.Length > 16000)
			{
				return null;
			}
			int num = binaryReader.ReadInt32();
			if (num < 0 || num > 8388608 || memoryStream.Length - memoryStream.Position != num)
			{
				return null;
			}
			BitmapSource bitmapSource = null;
			if (num > 0)
			{
				if (!ReplyImageEnvelope.ValidPng(array.AsSpan((int)memoryStream.Position, num)))
				{
					return null;
				}
				using MemoryStream bitmapStream = new MemoryStream(array, (int)memoryStream.Position, num, writable: false);
				bitmapSource = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
				bitmapSource.Freeze();
			}
			return new ReplyInboxEntry(text, bitmapSource, when);
		}
		catch (Exception e) when (Expected(e))
		{
			return null;
		}
		finally
		{
			if (array != null)
			{
				Array.Clear(array);
			}
		}
	}

	internal bool Delete(string id)
	{
		if (!IsFileName(id))
		{
			return false;
		}
		try
		{
			if (!DirectoryReady())
			{
				return false;
			}
			FileInfo fileInfo = new FileInfo(Path.Combine(folder, id + ".reply"));
			if (!Ordinary(fileInfo))
			{
				return false;
			}
			fileInfo.Delete();
			return true;
		}
		catch (Exception e) when (Expected(e))
		{
			return false;
		}
	}

	private static bool Expected(Exception e)
	{
		if (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException || e is ArgumentException || e is FormatException || e is SecurityException || e is NotSupportedException)
		{
			return true;
		}
		return false;
	}

	[DllImport("crypt32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool CryptProtectData(ref Blob input, nint description, nint entropy, nint reserved, nint prompt, int flags, out Blob result);

	[DllImport("crypt32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool CryptUnprotectData(ref Blob input, nint description, nint entropy, nint reserved, nint prompt, int flags, out Blob result);

	[DllImport("kernel32.dll")]
	private static extern nint LocalFree(nint pointer);

	private static byte[]? Transform(byte[] source, int length, bool encrypt)
	{
		GCHandle gCHandle = GCHandle.Alloc(source, GCHandleType.Pinned);
		Blob result = default(Blob);
		try
		{
			Blob input = new Blob
			{
				Length = length,
				Data = gCHandle.AddrOfPinnedObject()
			};
			bool flag = !(encrypt ? CryptProtectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out result) : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out result));
			if (!flag)
			{
				int length2 = result.Length;
				flag = ((length2 <= 0 || length2 > 8454144) ? true : false);
			}
			if (flag)
			{
				return null;
			}
			byte[] array = new byte[result.Length];
			Marshal.Copy(result.Data, array, 0, array.Length);
			return array;
		}
		finally
		{
			if (result.Data != IntPtr.Zero)
			{
				if (!encrypt)
				{
					int length3 = result.Length;
					if (length3 > 0 && length3 <= 8454144)
					{
						byte[] array2 = new byte[Math.Min(result.Length, 65536)];
						for (int i = 0; i < result.Length; i += array2.Length)
						{
							Marshal.Copy(array2, 0, IntPtr.Add(result.Data, i), Math.Min(result.Length - i, array2.Length));
						}
					}
				}
				LocalFree(result.Data);
			}
			gCHandle.Free();
		}
	}
}
