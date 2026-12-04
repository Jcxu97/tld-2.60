using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace RarityRework.Components;

[RegisterTypeInIl2Cpp(false)]
internal class RainbowEffect : MonoBehaviour
{
	private UILabel? label;

	private Color originalColor;

	private float hue;

	private void OnDisable()
	{
		if (label != null)
		{
			label.color = originalColor;
		}
	}

	private void Start()
	{
		label = GetComponent<UILabel>();
		originalColor = label.color;
	}

	private void Update()
	{
		if (label != null)
		{
			hue = (hue + Time.unscaledDeltaTime * 0.4f) % 1f;
			Color c = Color.HSVToRGB(hue, 0.75f, 1f);
			c.a = originalColor.a;
			label.color = c;
		}
	}
}
