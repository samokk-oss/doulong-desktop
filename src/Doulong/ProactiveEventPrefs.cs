using System.Text.Json;

namespace Doulong;

internal sealed record ProactiveEventPrefs(bool Enabled = true, int FarmChance = 15, int PondChance = 10, int TravelChance = 5)
{
	private sealed record PreferenceWire(bool? Enabled = null, int? FarmChance = null, int? PondChance = null, int? TravelChance = null, int? Chance = null);

	internal static ProactiveEventPrefs Read(string json)
	{
		PreferenceWire preferenceWire = JsonSerializer.Deserialize<PreferenceWire>(json);
		bool? flag = preferenceWire?.Enabled;
		if (flag.HasValue)
		{
			bool valueOrDefault = flag == true;
			int? farmChance = preferenceWire.FarmChance;
			if (farmChance.HasValue)
			{
				int valueOrDefault2 = farmChance.GetValueOrDefault();
				farmChance = preferenceWire.PondChance;
				if (farmChance.HasValue)
				{
					int valueOrDefault3 = farmChance.GetValueOrDefault();
					farmChance = preferenceWire.TravelChance;
					if (farmChance.HasValue)
					{
						int valueOrDefault4 = farmChance.GetValueOrDefault();
						if (valueOrDefault2 >= 0 && valueOrDefault2 <= 100 && valueOrDefault3 >= 0 && valueOrDefault3 <= 100 && valueOrDefault4 >= 0 && valueOrDefault4 <= 100)
						{
							return new ProactiveEventPrefs(valueOrDefault, valueOrDefault2, valueOrDefault3, valueOrDefault4);
						}
					}
				}
			}
			int valueOrDefault5 = default(int);
			int num2;
			if (!preferenceWire.FarmChance.HasValue && !preferenceWire.PondChance.HasValue && !preferenceWire.TravelChance.HasValue)
			{
				farmChance = preferenceWire.Chance;
				int num;
				if (farmChance.HasValue)
				{
					valueOrDefault5 = farmChance.GetValueOrDefault();
					num = 1;
				}
				else
				{
					num = 0;
				}
				num2 = ((num == 0) ? 1 : 0);
			}
			else
			{
				num2 = 1;
			}
			bool flag2 = (byte)num2 != 0;
			if (!flag2)
			{
				bool flag3 = ((valueOrDefault5 < 0 || valueOrDefault5 > 100) ? true : false);
				flag2 = flag3;
			}
			if (flag2)
			{
				return new ProactiveEventPrefs(Enabled: false);
			}
			if (valueOrDefault5 != 0)
			{
				return new ProactiveEventPrefs(valueOrDefault);
			}
			return new ProactiveEventPrefs(valueOrDefault, 0, 0, 0);
		}
		return new ProactiveEventPrefs(Enabled: false);
	}
}
