using System.Collections.Generic;
using UnityEngine;

namespace PenLabelerAssist;

internal static class PatchMultiSelectQuickTransfer
{
	private static bool ShowcasePrefix(ItemQuickTransferAltHandler __instance, ISet<KeyCode> keysPressed)
	{
		if (!(__instance == null))
		{
			return !MultiSelectCompat.IsQuickTransferConflict(__instance.quickTransferKey);
		}
		return true;
	}

	private static bool StoragePrefix(ItemQuickTransferAltHandler1 __instance, ISet<KeyCode> keysPressed)
	{
		if (!(__instance == null))
		{
			return !MultiSelectCompat.IsQuickTransferConflict(__instance.quickTransferKey);
		}
		return true;
	}

	private static bool InventoryPrefix(ItemQuickTransferHandler __instance, ISet<KeyCode> keysPressed)
	{
		if (!(__instance == null))
		{
			return !MultiSelectCompat.IsQuickTransferConflict(__instance.quickTransferKey);
		}
		return true;
	}
}
