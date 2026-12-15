using System;
using UnityEngine;

namespace PenLabelerAssist;

internal static class PatchNegotiationTablet
{
	private static void CreateWindowPostfix(string id, string layerId, CustomUIManager __instance)
	{
		try
		{
			if (!(__instance == null) && !(id != "negotiation_tablet") && !(layerId != "paper"))
			{
				CustomUIWindow window = __instance.GetWindow(id);
				if (window != null && !(window.root == null) && !(window.root.GetComponent<DrJacksonTabletPlacement>() != null))
				{
					window.root.AddComponent<DrJacksonTabletPlacement>();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Debug("negotiation tablet placement hook failed: " + ex.Message);
		}
	}
}
