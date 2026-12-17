using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Doulong.WizardV3;

namespace Doulong.NextEconomy;

public static class StageBridge
{
	public const int GoldCap = 32000;

	private static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static HashSet<string> Released
	{
		get
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal) { "sailor-hat" };
			if (MoonReady())
			{
				hashSet.Add("moon-laurel-v1");
			}
			if (PostmanReady())
			{
				hashSet.Add("postman-v1");
			}
			return Runtime.AddReleased(hashSet);
		}
	}

	public static bool MoonReady()
	{
		return Ready("MoonReady");
	}

	public static bool PostmanReady()
	{
		return Ready("PostmanReady");
	}

	private static bool Ready(string method)
	{
		try
		{
			object obj = Assembly.Load("Doulong03Visual").GetType("Doulong03.Visual")?.GetMethod(method, BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null);
			return obj is bool && (bool)obj;
		}
		catch (Exception ex) when (((ex is FileNotFoundException || ex is FileLoadException || ex is TargetInvocationException || ex is TypeLoadException || ex is MissingMethodException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	public static Array FilterVisible(Array a)
	{
		return FilterVerified(a, MoonReady(), PostmanReady());
	}

	public static Array FilterVerified(Array a, bool moon, bool postman)
	{
		return Runtime.FilterVisible(a, moon, postman);
	}

	public static string? Allowed(string? key)
	{
		if (key != null && !Released.Contains(key))
		{
			return "disabled";
		}
		return key;
	}

	public static object Equip(object draft, string? key)
	{
		Rules.Outfit outfit = Rules.Outfits.FirstOrDefault((Rules.Outfit i) => i.Key == key);
		Set(draft, "Head", outfit?.Key);
		Set(draft, "Body", outfit?.Body);
		return draft;
	}

	public static BitmapSource? WardrobePreview(string key, BitmapSource? fallback)
	{
		BitmapSource? bitmapSource = Runtime.Thumbnail(key, fallback);
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		Type type = Assembly.Load("Doulong03Visual").GetType("Doulong03.Visual");
		if (key != "moon-laurel-v1")
		{
			return type.GetMethod("Preview").Invoke(null, new object[1] { fallback }) as BitmapSource;
		}
		if (!MoonReady())
		{
			return null;
		}
		return type.GetMethod("MoonPreview")?.Invoke(null, null) as BitmapSource;
	}

	private static object? Get(object o, string p)
	{
		return o.GetType().GetProperty(p, F).GetValue(o);
	}

	private static void Set(object o, string p, object? v)
	{
		o.GetType().GetProperty(p, F).SetValue(o, v);
	}

	private static object Clone(object o)
	{
		return o.GetType().GetMethod("<Clone>$", F).Invoke(o, null);
	}

	private static object? Call(object o, string name, params object?[] args)
	{
		return o.GetType().GetMethod(name, F).Invoke(o, args);
	}

	private static string[] Strings(object o, string prop)
	{
		return (string[])Get(o, prop);
	}

	private static Dictionary<string, int> Map(object o, string prop)
	{
		return (Dictionary<string, int>)Get(o, prop);
	}

	public static object NormalizeWardrobe(object old)
	{
		string[] owned = Strings(old, "Unlocked");
		bool flag = owned.Contains<string>("sailor-hat", StringComparer.Ordinal);
		bool flag2 = owned.Contains<string>("sailor-collar", StringComparer.Ordinal);
		string h = (string)Get(old, "Head");
		string b = (string)Get(old, "Body");
		Rules.Outfit? outfit = Rules.Outfits.FirstOrDefault((Rules.Outfit x) => h == x.Key && b == x.Body && owned.Contains(x.Key) && owned.Contains(x.Body));
		bool flag3 = (flag || flag2) && (h == "sailor-hat" || b == "sailor-collar");
		string text = outfit?.Key ?? (flag3 ? "sailor-hat" : null);
		string text2 = outfit?.Body ?? (flag3 ? "sailor-collar" : null);
		if (flag == flag2 && h == text && b == text2)
		{
			return old;
		}
		object obj = Clone(old);
		if (flag != flag2)
		{
			Set(obj, "Unlocked", owned.Union<string>(new string[2] { "sailor-hat", "sailor-collar" }, StringComparer.Ordinal).ToArray());
		}
		Set(obj, "Head", text);
		Set(obj, "Body", text2);
		return obj;
	}

	private static bool Load(object core, out object farm, out object caps, out object wardrobe, out Rules.State state)
	{
		farm = Get(core, "State");
		caps = Get(core, "CapsuleCollection");
		wardrobe = Get(core, "Wardrobe");
		state = new Rules.State((int)Get(farm, "Coins"), Strings(caps, "Owned"), (int)Get(caps, "Fragments"), (Dictionary<string, int>)Get(caps, "CardCounts"), Map(wardrobe, "Shards"), Strings(wardrobe, "Unlocked"), (string)Get(wardrobe, "Head"), (string)Get(wardrobe, "Body"));
		bool flag = (bool)core.GetType().Assembly.GetType("Doulong.CapsuleCatalog").GetMethod("Valid", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, new object[1] { Get(farm, "Capsules") });
		return (bool)Get(core, "Ready") && flag;
	}

	private static bool Commit(object core, object farm, object caps, object wardrobe, Rules.State state, object? last, string success, out string message)
	{
		object obj = Clone(wardrobe);
		Set(obj, "Shards", state.Shards);
		Set(obj, "Unlocked", state.Unlocked);
		Set(obj, "Head", state.Head);
		Set(obj, "Body", state.Body);
		object obj2 = Clone(caps);
		Set(obj2, "Owned", state.Owned);
		Set(obj2, "CardCounts", state.CardCounts);
		Set(obj2, "Fragments", state.StarFragments);
		Set(obj2, "Wardrobe", obj);
		Set(obj2, "Last", last);
		object obj3 = Clone(farm);
		Set(obj3, "Coins", state.Gold);
		Set(obj3, "Capsules", obj2);
		bool flag = (bool)Call(core, "Save", obj3);
		message = (flag ? success : "存档未写入，金币、卡片和碎片都没有变。");
		return flag;
	}

	public static bool Draw(object core, int count, Random rng, out Array drops, out string message)
	{
		Type type = core.GetType().Assembly.GetType("Doulong.CapsuleDrop");
		drops = Array.CreateInstance(type, 0);
		if (!Load(core, out object farm, out object caps, out object wardrobe, out Rules.State state))
		{
			message = "扭蛋机暂时不可用，没有扣金币。";
			return false;
		}
		Rules.Move move = Rules.Draw(state, count, rng, Released);
		if (!move.Applied)
		{
			message = move.Message;
			return false;
		}
		Dictionary<string, int> dictionary = Rules.Inventory(state);
		Array array = Array.CreateInstance(type, count);
		for (int i = 0; i < count; i++)
		{
			Rules.Reward reward = move.Rewards[i];
			bool flag = dictionary.ContainsKey(reward.Card);
			object value = Activator.CreateInstance(type, reward.Card, flag, 0, reward.OutfitShard, reward.OutfitShard != null);
			array.SetValue(value, i);
			dictionary[reward.Card] = dictionary.GetValueOrDefault(reward.Card) + 1;
		}
		if (!Commit(core, farm, caps, wardrobe, move.State, array, move.Message, out message))
		{
			return false;
		}
		drops = array;
		return true;
	}

	public static bool RedeemCardSet(object core, out string message)
	{
		if (!Load(core, out object farm, out object caps, out object wardrobe, out Rules.State state))
		{
			message = "收藏册暂不可兑换，卡片未变。";
			return false;
		}
		if (state.Gold > 31550)
		{
			message = "金币余额将超过上限，未兑换。";
			return false;
		}
		Rules.Move move = Rules.RedeemCardSet(state);
		if (!move.Applied)
		{
			message = move.Message;
			return false;
		}
		return Commit(core, farm, caps, wardrobe, move.State, null, move.Message, out message);
	}

	public static bool RedeemOutfit(object core, string key, out string message)
	{
		if (!Load(core, out object farm, out object caps, out object wardrobe, out Rules.State state))
		{
			message = "衣柜暂不可兑换，碎片未变。";
			return false;
		}
		Rules.Move move = Rules.RedeemOutfit(state, key, Released);
		if (!move.Applied)
		{
			message = move.Message;
			return false;
		}
		return Commit(core, farm, caps, wardrobe, move.State, Get(caps, "Last"), move.Message, out message);
	}

	public static void SyncStarRedeem(object caps, string key)
	{
		if (Get(caps, "CardCounts") is Dictionary<string, int> dictionary)
		{
			Dictionary<string, int> dictionary2 = new Dictionary<string, int>(dictionary, StringComparer.Ordinal);
			dictionary2[key] = Math.Max(1, dictionary2.GetValueOrDefault(key));
			Set(caps, "CardCounts", dictionary2);
		}
	}

	public static int OutfitProgress(Dictionary<string, int> shards, string key)
	{
		Rules.Outfit outfit = Rules.Outfits.SingleOrDefault((Rules.Outfit o) => o.Key == key);
		return Math.Min(6, shards.GetValueOrDefault(key) + (((object)outfit != null && !(key != "sailor-hat")) ? shards.GetValueOrDefault(outfit.Body) : 0));
	}

	public static string ResultDuplicateLabel(object drop)
	{
		int num = (int)Get(drop, "Fragments");
		if (num <= 0)
		{
			return "重复 · 已保留";
		}
		return $"重复 · 星星碎片 ＋{num}";
	}

	public static string CardCountLabel(object caps, string key)
	{
		Dictionary<string, int> dictionary = (Dictionary<string, int>)Get(caps, "CardCounts");
		return $"持有 {dictionary?.GetValueOrDefault(key) ?? (Strings(caps, "Owned").Contains(key) ? 1 : 0)} 张";
	}

	public static void AddCardSetButton(StackPanel stack, TextBlock message, object window)
	{
		FieldInfo field = window.GetType().GetField("_capsuleCollectionRedraw", F);
		MethodInfo? method = window.GetType().GetMethod("BookButton", F | BindingFlags.Static);
		Button button = (Button)method.Invoke(method.IsStatic ? null : window, new object[2] { "兑换整套 · 450 金币", true });
		stack.Children.Add(button);
		button.Click += delegate
		{
			string message2;
			bool num = RedeemCardSet(Call(window, "FarmCore"), out message2);
			message.Text = message2;
			if (num)
			{
				(field.GetValue(window) as Action)?.Invoke();
			}
		};
	}
}
