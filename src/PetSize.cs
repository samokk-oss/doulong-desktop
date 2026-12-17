using System;
using System.Globalization;
using System.IO;
namespace Doulong;
internal static class PetSize
{
    internal const int Minimum = 50, Maximum = 200, Default = 100;
    internal static int Clamp(int percent) => Math.Clamp(percent, Minimum, Maximum);
    internal static double Width(int percent) => 144.0 * Clamp(percent) / 100.0;
    internal static double Height(int percent) => Width(percent)*208.0/192.0;
    private static string PathForSize() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","size.txt");
    internal static int Read()
    {
        try
        {
            string file=PathForSize();
            return File.Exists(file) && int.TryParse(File.ReadAllText(file),NumberStyles.Integer,CultureInfo.InvariantCulture,out int p)
                ? Clamp(p) : Default;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Default; }
    }
    internal static void Save(int percent)
    {
        try
        {
            string file=PathForSize(), temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            try
            {
                File.WriteAllText(temp,Clamp(percent).ToString(CultureInfo.InvariantCulture));
                File.Move(temp,file,overwrite:true);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}