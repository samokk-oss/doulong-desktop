using System;

namespace Doulong;

internal sealed class ChatterPolicy
{
	internal const string Prefix = "@doulong/proactive/v1:";

	internal const int ChanceDefault = 10;

	internal const int PeriodSeconds = 60;

	internal static string? Category(string? name)
	{
		switch (name?.ToLowerInvariant())
		{
		case "unity":
			return "unity";
		case "codex":
		case "rider64":
		case "code":
		case "devenv":
			return "coding";
		case "krita":
		case "blender":
		case "clipstudiopaint":
			return "art";
		default:
			return null;
		}
	}

	internal static string? Scene(string? name, bool wide)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string text = name.ToLowerInvariant();
		bool flag;
		switch (text)
		{
		case "doulong":
		case "logonui":
		case "consent":
		case "lockapp":
		case "keepass":
		case "1password":
		case "bitwarden":
		case "keepassxc":
		case "credentialuibroker":
		case "keeppass":
		case "windowssecurity":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return null;
		}
		string text2 = Category(text);
		flag = wide;
		if (flag)
		{
			flag = (!(text2 == "unity") && !(text2 == "art")) || 1 == 0;
		}
		if (!flag)
		{
			return text2;
		}
		return "window";
	}

	internal static bool CanGlance(string? type, bool essential, bool wide)
	{
		bool flag = essential;
		if (flag)
		{
			flag = type == "unity" || type == "art" || (type == "window" && wide);
		}
		return flag;
	}

	internal static string? Draw(DateTimeOffset wall, string? type, int chance, int draw)
	{
		bool flag;
		switch (type)
		{
		case "unity":
		case "art":
		case "coding":
		case "window":
		case "screen":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag || draw < 0 || draw >= Math.Clamp(chance, 0, 100) || !(wall.TimeOfDay >= TimeSpan.FromHours(8)) || !(wall.TimeOfDay < TimeSpan.FromHours(22.5)))
		{
			return null;
		}
		return "@doulong/proactive/v1:" + type;
	}
}
