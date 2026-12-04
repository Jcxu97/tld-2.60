using System;
using System.Runtime.InteropServices;

namespace RarityRework.Utilities;

// Text built in code follows the game language. Settings labels use localization keys instead.
internal static class I18n
{
	private static bool zh;

	private static int checkedAt = int.MinValue;

	private static int windowsZh = -1;

	internal static bool Zh
	{
		get
		{
			// Descriptions are read many times per frame, so the language is read at most every two seconds.
			int now = Environment.TickCount;
			if (checkedAt == int.MinValue || unchecked(now - checkedAt) > 2000)
			{
				zh = GameIsChinese();
				checkedAt = now;
			}
			return zh;
		}
	}

	internal static string T(string zhText, string enText)
	{
		return Zh ? zhText : enText;
	}

	// The game keeps its language in PlayerPrefs, which is safe to read at any time. Localization.Language is not:
	// read at startup it loads the string table early and the game's own table then fails to load.
	private static bool GameIsChinese()
	{
		try
		{
			string language = UnityEngine.PlayerPrefs.GetString("Language", "");
			return string.IsNullOrEmpty(language) ? WindowsIsChinese() : language.ToLowerInvariant().Contains("chinese");
		}
		catch
		{
			return true;
		}
	}

	[DllImport("kernel32.dll")]
	private static extern ushort GetUserDefaultUILanguage();

	private static bool WindowsIsChinese()
	{
		if (windowsZh < 0)
		{
			try
			{
				windowsZh = (GetUserDefaultUILanguage() & 0x3FF) == 0x04 ? 1 : 0;
			}
			catch
			{
				windowsZh = 1;
			}
		}
		return windowsZh == 1;
	}
}
