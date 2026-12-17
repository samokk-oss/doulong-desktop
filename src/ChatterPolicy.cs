using System;
using System.Globalization;

namespace Doulong;

internal sealed class ChatterPolicy
{
    internal const string Prefix="@doulong/proactive/v1:";
    internal const int ChanceDefault=10, PeriodSeconds=60;
    internal static string? Category(string? name)=>name?.ToLowerInvariant() switch {
        "unity"=> "unity",
        "code" or "codex" or "devenv" or "rider64" => "coding",
        "blender" or "krita" or "clipstudiopaint" => "art",
        _ => null
    };
    internal static string? Scene(string? name,bool wide){
        if(string.IsNullOrWhiteSpace(name))return null;
        string n=name.ToLowerInvariant();
        if(n is "doulong" or "logonui" or "credentialuibroker" or "consent" or "lockapp" or "keepass" or "keeppass" or "keepassxc" or "1password" or "bitwarden" or "windowssecurity")return null;
        string? category=Category(n);
        return wide && category is not ("unity" or "art")?"window":category;
    }
    internal static bool CanGlance(string? type,bool essential,bool wide)=>essential &&
        (type is "unity" or "art" || type=="window"&&wide);
    internal static string? Draw(DateTimeOffset wall,string? type,int chance,int draw) =>
        (type is "unity" or "art" or "coding" or "window" or "screen") && draw>=0 && draw<Math.Clamp(chance,0,100) &&
        wall.TimeOfDay>=TimeSpan.FromHours(8) && wall.TimeOfDay<TimeSpan.FromHours(22.5) ? Prefix+type : null;
}