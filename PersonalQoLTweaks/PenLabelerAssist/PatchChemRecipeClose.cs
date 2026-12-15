using System;
using UnityEngine;

namespace PenLabelerAssist;

internal static class PatchChemRecipeClose
{
	private static void Postfix(ChemFinisherUIManager __instance)
	{
		try
		{
			if (!(__instance == null) && ModSettings.ChemCloseRecipe && !(__instance.UIPanel == null) && __instance.UIPanel.activeSelf)
			{
				__instance.HideUI();
			}
		}
		catch (Exception ex)
		{
			Log.Debug("chem recipe close failed: " + ex.Message);
		}
	}
}
