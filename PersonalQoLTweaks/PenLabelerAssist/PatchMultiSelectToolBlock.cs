using System.Collections.Generic;
using UnityEngine;

namespace PenLabelerAssist;

internal static class PatchMultiSelectToolBlock
{
	private static bool Prefix(ItemSelectHandler __instance, ISet<KeyCode> keysPressed)
	{
		try
		{
			if (__instance == null || keysPressed == null)
			{
				return true;
			}
			if (!keysPressed.Contains(__instance.key))
			{
				return true;
			}
			if (ItemPinHelper.BlocksClicks)
			{
				return true;
			}
			return !MultiSelectCompat.ShouldToggleItem();
		}
		catch
		{
			return true;
		}
	}
}
