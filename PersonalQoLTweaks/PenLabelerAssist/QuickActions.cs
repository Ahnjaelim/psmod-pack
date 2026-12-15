using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace PenLabelerAssist;

internal static class QuickActions
{
	public static bool Prefix()
	{
		try
		{
			bool flag = QoLKeyBindings.IsBoundKeyDown(QoLKeyBindings.QuickAppraisal);
			bool flag2 = QoLKeyBindings.IsBoundKeyDown(QoLKeyBindings.QuickConfront);
			bool flag3 = QoLKeyBindings.IsBoundKeyDown(QoLKeyBindings.QuickSell);
			bool flag4 = QoLKeyBindings.IsBoundKeyDown(QoLKeyBindings.QuickBuy);
			if (!flag && !flag2 && !flag3 && !flag4)
			{
				return true;
			}
			if (KeyBindHelper.SuppressHotkeys)
			{
				return true;
			}
			StoreUIManager instance = StoreUIManager.Instance;
			if (instance == null || instance.IsTyping())
			{
				return true;
			}
			if (IsDialogueActive())
			{
				return true;
			}
			if (ModSettings.QuickAppraisal && flag && TryQuickAppraisal())
			{
				return false;
			}
			if (ModSettings.QuickConfront && flag2 && TryQuickConfront())
			{
				return false;
			}
			if (ModSettings.QuickSell && flag3 && TryQuickSell())
			{
				return false;
			}
			if (ModSettings.QuickBuy && flag4 && TryQuickBuy())
			{
				return false;
			}
		}
		catch (Exception ex)
		{
			Log.Debug("quick action failed: " + ex.Message);
		}
		return true;
	}

	private static bool IsDialogueActive()
	{
		try
		{
			DialogUIManager instance = DialogUIManager.Instance;
			return instance != null && (instance.currentDialog != null || instance.isWaitingForManualAdvance);
		}
		catch
		{
			return true;
		}
	}

	private static bool TryQuickAppraisal()
	{
		try
		{
			InspectionUIManager instance = InspectionUIManager.Instance;
			if (instance == null || instance.appraisalPanel == null)
			{
				return false;
			}
			if (!instance.appraisalPanel.activeSelf)
			{
				return false;
			}
			if (instance.currentInspectingItem == null)
			{
				return false;
			}
			if (instance.isEditingAppraisalField)
			{
				return false;
			}
			StoreClient val = CurrentClient();
			if (val == null || (int)val.clientIntent != 14)
			{
				return false;
			}
			instance.OnAppraisalServiceEstimated();
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool TryQuickConfront()
	{
		try
		{
			InspectionUIManager instance = InspectionUIManager.Instance;
			if (instance == null || instance.confrontPanel == null)
			{
				return false;
			}
			if (!instance.confrontPanel.activeSelf)
			{
				return false;
			}
			if (instance.currentInspectingItem == null)
			{
				return false;
			}
			if (!instance.IsAtLeastOneIssueSelected())
			{
				return false;
			}
			if (InspectionUIManager.IsConfrontLocked())
			{
				return false;
			}
			if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
			{
				return false;
			}
			instance.OnConfront();
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool TryQuickSell()
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if (instance == null || !instance.IsOpen)
			{
				return false;
			}
			if (NegociationUIManager.IsTradeLocked())
			{
				return false;
			}
			StoreClient val = CurrentClient();
			if (val == null)
			{
				return false;
			}
			if ((int)val.clientIntent != 1 && (int)val.clientIntent != 3)
			{
				return false;
			}
			if (!IsBuyingMode(instance))
			{
				return false;
			}
			NegotiationTabletFrame val2 = ((instance.uiObject != null) ? instance.uiObject.GetComponent<NegotiationTabletFrame>() : null);
			if (val2 != null && val2.confirmRoot != null && val2.confirmRoot.activeSelf)
			{
				instance.OnConfirmPanelYes();
				return true;
			}
			instance.OnSellAllClick();
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool TryQuickBuy()
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if (instance == null || !instance.IsOpen)
			{
				return false;
			}
			if (NegociationUIManager.IsTradeLocked())
			{
				return false;
			}
			StoreClient val = CurrentClient();
			if (val == null)
			{
				return false;
			}
			if ((int)val.clientIntent != 2 && (int)val.clientIntent != 3)
			{
				return false;
			}
			if (!IsSellingMode(instance))
			{
				Log.Debug("quick buy skipped: mode=" + ReadMode(instance) + " intent=" + val.clientIntent.ToString());
				return false;
			}
			TabletButton val2 = ReadButton(instance, "primaryButton");
			if (val2 != null && val2.Interactable)
			{
				instance.OnBuyAllClick();
				return true;
			}
			TabletButton val3 = ReadButton(instance, "secondaryButton");
			if (val3 != null && val3.Interactable && val.isOfferWholesale && PlayerStore.Instance != null && PlayerStore.Instance.playerCash >= PlayerStore.Instance.GetWholesalePrice())
			{
				instance.OnWholesaleClick();
				return true;
			}
			Log.Debug("quick buy skipped: primary/secondary unavailable intent=" + val.clientIntent.ToString() + " mode=" + ReadMode(instance));
			return false;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsSellingMode(NegociationUIManager nego)
	{
		string text = ReadMode(nego);
		if (!string.IsNullOrEmpty(text))
		{
			return text == "Selling";
		}
		StoreClient val = CurrentClient();
		if (val != null)
		{
			return (int)val.clientIntent == 2;
		}
		return false;
	}

	private static bool IsBuyingMode(NegociationUIManager nego)
	{
		string text = ReadMode(nego);
		if (!string.IsNullOrEmpty(text))
		{
			return text == "Buying";
		}
		StoreClient val = CurrentClient();
		if (val != null)
		{
			return (int)val.clientIntent == 1;
		}
		return false;
	}

	private static string ReadMode(NegociationUIManager nego)
	{
		try
		{
			FieldInfo fieldInfo = AccessTools.Field(typeof(NegociationUIManager), "mode");
			return ((fieldInfo != null) ? fieldInfo.GetValue(nego) : null)?.ToString();
		}
		catch
		{
			return null;
		}
	}

	private static TabletButton ReadButton(NegociationUIManager nego, string fieldName)
	{
		try
		{
			FieldInfo fieldInfo = AccessTools.Field(typeof(NegociationUIManager), fieldName);
			return (fieldInfo != null) ? (fieldInfo.GetValue(nego) as TabletButton) : null;
		}
		catch
		{
			return null;
		}
	}

	private static StoreClient CurrentClient()
	{
		try
		{
			if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
			{
				return null;
			}
			return PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
		}
		catch
		{
			return null;
		}
	}
}
