using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using Il2CppTLD.Gear;
using MelonLoader;
using TldHacks;

[assembly: MelonInfo(typeof(CraftingSearchPinyin.Mod), "CraftingSearchPinyin", "1.0.0", "Jcxu97")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonAdditionalDependencies("CraftingSearch")]

namespace CraftingSearchPinyin;

// Add-on for CraftingSearch (Nexus 170): the search box also matches pinyin initials (bd) and full pinyin (bengdai),
// same rules as the TldHacks item spawner. CraftingSearch itself is not modified.
public sealed class Mod : MelonMod
{
}

[HarmonyPatch]
internal static class MatchesPatch
{
	private sealed class Index
	{
		internal string NameFull, NameInit;
		internal string[] IngFull, IngInit;
	}

	private static readonly ConditionalWeakTable<object, Index> indexes = new ConditionalWeakTable<object, Index>();
	private static MethodInfo getEntry;
	private static FieldInfo nameField, ingField;

	private static bool Prepare()
	{
		Type cache = AccessTools.TypeByName("CraftingSearch.SearchCache");
		Type entry = AccessTools.TypeByName("CraftingSearch.SearchCache+Entry");
		getEntry = cache == null ? null : AccessTools.Method(cache, "Get");
		nameField = entry == null ? null : AccessTools.Field(entry, "displayedName");
		ingField = entry == null ? null : AccessTools.Field(entry, "ingredients");
		bool ok = getEntry != null && nameField != null && ingField != null && AccessTools.Method(cache, "Matches") != null;
		if (!ok)
		{
			MelonLogger.Warning("CraftingSearch 1.1.x not found, pinyin search is off");
		}
		return ok;
	}

	private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("CraftingSearch.SearchCache"), "Matches");

	// mode: 0 both, 1 name only, 2 ingredients only (CraftingSearch.SearchMode)
	private static void Postfix(BlueprintData bp, string term, object[] __args, ref bool __result)
	{
		if (__result || string.IsNullOrEmpty(term))
		{
			return;
		}
		string q = Compact(term);
		if (q == null)
		{
			return;
		}
		object entry = getEntry.Invoke(null, new object[] { bp });
		if (entry == null)
		{
			return;
		}
		Index idx = indexes.GetValue(entry, Build);
		int mode = Convert.ToInt32(__args[1]);
		if (mode != 2 && (idx.NameInit.Contains(q) || idx.NameFull.Contains(q)))
		{
			__result = true;
			return;
		}
		if (mode != 1)
		{
			for (int i = 0; i < idx.IngFull.Length; i++)
			{
				if (idx.IngInit[i].Contains(q) || idx.IngFull[i].Contains(q))
				{
					__result = true;
					return;
				}
			}
		}
	}

	// Only latin letters, digits and spaces count as a pinyin query. Spaces are dropped so "beng dai" also works.
	private static string Compact(string term)
	{
		var sb = new StringBuilder(term.Length);
		foreach (char ch in term)
		{
			char c = ch >= 'A' && ch <= 'Z' ? (char)(ch + 32) : ch;
			if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
			{
				sb.Append(c);
			}
			else if (c != ' ')
			{
				return null;
			}
		}
		return sb.Length == 0 ? null : sb.ToString();
	}

	private static Index Build(object entry)
	{
		var idx = new Index();
		ToPinyin(nameField.GetValue(entry) as string, out idx.NameFull, out idx.NameInit);
		string[] ing = ingField.GetValue(entry) as string[] ?? Array.Empty<string>();
		idx.IngFull = new string[ing.Length];
		idx.IngInit = new string[ing.Length];
		for (int i = 0; i < ing.Length; i++)
		{
			ToPinyin(ing[i], out idx.IngFull[i], out idx.IngInit[i]);
		}
		return idx;
	}

	private static string[] syllables;

	// Same as TldHacks PinyinSearch.Build: Chinese characters become pinyin, latin letters and digits stay, the rest is dropped.
	private static void ToPinyin(string name, out string full, out string initials)
	{
		var f = new StringBuilder();
		var i = new StringBuilder();
		if (!string.IsNullOrEmpty(name))
		{
			foreach (char ch in name)
			{
				string syl = Syllable(ch);
				if (syl != null)
				{
					f.Append(syl);
					i.Append(syl[0]);
					continue;
				}
				char c = ch >= 'A' && ch <= 'Z' ? (char)(ch + 32) : ch;
				if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
				{
					f.Append(c);
					i.Append(c);
				}
			}
		}
		full = f.ToString();
		initials = i.ToString();
	}

	private static string Syllable(char c)
	{
		if (c < PinyinData.First || c > PinyinData.Last)
		{
			return null;
		}
		int v = PinyinData.Index[c - PinyinData.First] - PinyinData.Base;
		if (v <= 0)
		{
			return null;
		}
		syllables ??= PinyinData.Syllables.Split(',');
		return v <= syllables.Length ? syllables[v - 1] : null;
	}
}
