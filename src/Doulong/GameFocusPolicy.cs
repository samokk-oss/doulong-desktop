using System;

namespace Doulong;

internal static class GameFocusPolicy
{
	internal static bool Active(bool manual, bool auto, string? chosen, string? foreground)
	{
		if (!manual)
		{
			if (auto && chosen != null && foreground != null)
			{
				return string.Equals(chosen, foreground, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}

	internal static bool CanChoose(string? name)
	{
		if (string.IsNullOrEmpty(name) || name.Length > 80)
		{
			return false;
		}
		string text = name;
		bool flag;
		foreach (char c in text)
		{
			flag = char.IsControl(c);
			if (!flag)
			{
				bool flag2;
				switch (c)
				{
				case '"':
				case '/':
				case ':':
				case '\\':
				case '|':
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			if (flag)
			{
				return false;
			}
		}
		switch (name.ToLowerInvariant())
		{
		case "doulong":
		case "chatgpt":
		case "taskmgr":
		case "discord":
		case "firefox":
		case "vivaldi":
		case "logonui":
		case "consent":
		case "lockapp":
		case "chrome":
		case "msedge":
		case "wechat":
		case "brave":
		case "opera":
		case "steam":
		case "explorer":
		case "shellexperiencehost":
		case "startmenuexperiencehost":
		case "applicationframehost":
		case "searchhost":
		case "steamwebhelper":
		case "epicgameslauncher":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		return !flag;
	}
}
