using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PenLabelerAssist;

internal static class Patches
{
	private const string HarmonyId = "personal-qol-tweak.patches";

	private static Harmony _harmony;

	private static bool _coreApplied;

	private static bool _dropdownApplied;

	private static bool _dropdownFailed;

	private static int _ok;

	private static int _failed;

	internal static void ApplyCore()
	{
		if (!_coreApplied)
		{
			_coreApplied = true;
			_ok = 0;
			_failed = 0;
			if (_harmony == null)
			{
				_harmony = new Harmony("personal-qol-tweak.patches");
			}
			Add("1 ItemMultiSelectHandler.OnEventPress", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchArmBand), "Prefix")), null);
			Add("2 ItemMultiSelectHandler.FinalizeBand", AccessTools.Method(typeof(ItemMultiSelectHandler), "FinalizeBand", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchFinalizeBand), "Postfix")));
			Add("35 ItemMultiSelectHandler.OnEventPress alt select", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectPress), "Prefix")), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectPress), "Postfix")), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectPress), "Finalizer")));
			Add("36 ItemMultiSelectHandler.OnEventMouseMove alt select", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventMouseMove", new Type[2]
			{
				typeof(Vector3),
				typeof(Vector3)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectMove), "Prefix")), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectMove), "Postfix")), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectMove), "Finalizer")));
			Add("37 ItemMultiSelectHandler.OnEventRelease alt select", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectReset), "ClearPostfix")));
			Add("38 ItemMultiSelectHandler.OnEventReset alt select", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventReset", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectReset), "ClearPostfix")));
			Add("39 ItemMultiSelectHandler.IsPointerOverDragSurface alt select", AccessTools.Method(typeof(ItemMultiSelectHandler), "IsPointerOverDragSurface", new Type[1] { typeof(Vector2) }), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectDragSurface), "Prefix")), null);
			Add("40 TreeNodeRender.OnBeginDrag alt select", AccessTools.Method(typeof(TreeNodeRender), "OnBeginDrag", new Type[1] { typeof(PointerEventData) }), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectWindowDrag), "Prefix")), null);
			Add("41 TreeNodeRender.OnDrag alt select", AccessTools.Method(typeof(TreeNodeRender), "OnDrag", new Type[1] { typeof(PointerEventData) }), new HarmonyMethod(AccessTools.Method(typeof(PatchWindowAltBoxSelectWindowDrag), "Prefix")), null);
			Add("42 ItemMultiSelectHandler.OnEventPress multi-select toggle", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectToggle), "Prefix")), null);
			Add("43 ItemMouseDragHandler.OnEventPress multi-select toggle", AccessTools.Method(typeof(ItemMouseDragHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectToggleDrag), "PressPrefix")), null);
			Add("44 ItemMouseDragHandler.OnEventMouseMove multi-select toggle", AccessTools.Method(typeof(ItemMouseDragHandler), "OnEventMouseMove", new Type[2]
			{
				typeof(Vector3),
				typeof(Vector3)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectToggleDrag), "MovePrefix")), null);
			Add("45 ItemQuickTransferAltHandler.OnEventPress multi-select toggle", AccessTools.Method(typeof(ItemQuickTransferAltHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectQuickTransfer), "ShowcasePrefix")), null);
			Add("46 ItemQuickTransferAltHandler1.OnEventPress multi-select toggle", AccessTools.Method(typeof(ItemQuickTransferAltHandler1), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectQuickTransfer), "StoragePrefix")), null);
			Add("47 ItemQuickTransferHandler.OnEventPress multi-select toggle", AccessTools.Method(typeof(ItemQuickTransferHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectQuickTransfer), "InventoryPrefix")), null);
			Add("48 ItemSelectHandler.OnEventPress multi-select toggle", AccessTools.Method(typeof(ItemSelectHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMultiSelectToolBlock), "Prefix")), null);
			Add("3 LabelerUIManager.OpenUI", AccessTools.Method(typeof(LabelerUIManager), "OpenUI", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(PatchLabelerOpen), "Prefix")), new HarmonyMethod(AccessTools.Method(typeof(PatchLabelerOpen), "Postfix")));
			Add("4 LabelerUIManager.CloseUI", AccessTools.Method(typeof(LabelerUIManager), "CloseUI", Type.EmptyTypes), new HarmonyMethod(AccessTools.Method(typeof(PatchLabelerClose), "Prefix")), null);
			Add("5 ItemSelectHandler.OnEventPress", AccessTools.Method(typeof(ItemSelectHandler), "OnEventPress", new Type[1] { typeof(ISet<KeyCode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchRightClick), "Prefix")), null);
			Add("9b ItemSelectHandler.OnEventUpdate", AccessTools.Method(typeof(ItemSelectHandler), "OnEventUpdate", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchItemSelectUpdate), "Postfix")));
			Add("10 SaveManager.DecodeNodes", AccessTools.Method(typeof(SaveManager), "DecodeNodes", new Type[1] { typeof(List<SaveItemNode>) }), new HarmonyMethod(AccessTools.Method(typeof(PatchDecodeNodes), "Prefix")), null);
			Add("11 MachineHelper.LoadUpgrade", AccessTools.Method(typeof(MachineHelper), "LoadUpgrade", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(PatchMachineLoad), "Prefix")), null);
			Add("14 PlayerStore.TryAddDirectSellingItemToTable", AccessTools.Method(typeof(PlayerStore), "TryAddDirectSellingItemToTable", new Type[5]
			{
				typeof(GameItem),
				typeof(bool),
				typeof(bool),
				typeof(bool),
				typeof(int)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchDiscardOnTableAdd), "Postfix")));
			Add("15 GraphUtils.EmporiumTryAdd", AccessTools.Method(typeof(GraphUtils), "EmporiumTryAdd", new Type[2]
			{
				typeof(GraphNodeStorage),
				typeof(GameItem)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchDiscardOnEmporiumAdd), "Postfix")));
			Add("16 TransitUI.BuildEventList", AccessTools.Method(typeof(TransitUI), "BuildEventList", new Type[3]
			{
				typeof(RectTransform),
				typeof(AfterhourLocation),
				typeof(float)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchTransitCard), "Postfix")));
			Add("18 MachineryTabs.Select", AccessTools.Method(typeof(MachineryTabs), "Select", new Type[2]
			{
				typeof(int),
				typeof(bool)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchTabsSelect), "Postfix")));
			Add("19 PixelWindow.Show", AccessTools.Method(typeof(PixelWindow), "Show", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowTabs), "ShowPostfix")));
			Add("20 PixelWindow.Show(mouse)", AccessTools.Method(typeof(PixelWindow), "Show", new Type[3]
			{
				typeof(Vector2),
				typeof(Vector2),
				typeof(bool)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowTabs), "ShowPostfix")));
			Add("21 PixelWindow.ToFront", AccessTools.Method(typeof(PixelWindow), "ToFront", new Type[1] { typeof(bool) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowTabs), "ToFrontPostfix")));
			Add("23 PixelWindow.Hide", AccessTools.Method(typeof(PixelWindow), "Hide", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowFollow), "HidePostfix")));
			Add("24 ItemMouseDragHandler.EndDrag", AccessTools.Method(typeof(ItemMouseDragHandler), "EndDrag", new Type[1] { typeof(bool) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowFollow), "EndDragPostfix")));
			Add("25 GameItem.RestoreContentWindowPosition", AccessTools.Method(typeof(GameItem), "RestoreContentWindowPosition", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowFollow), "RestorePositionPostfix")));
			Add("26 PixelWindow.FixBounds", AccessTools.Method(typeof(PixelWindow), "FixBounds", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchWindowSnap), "FixBoundsPostfix")));
			Add("28 MachineryButton.SetCallback", AccessTools.Method(typeof(MachineryButton), "SetCallback", new Type[1] { typeof(Action) }), new HarmonyMethod(AccessTools.Method(typeof(PatchChemBatch), "CallbackPrefix")), null);
			Add("29 MachineChemFinisher.CreateMachineInventoryWindow", AccessTools.Method(typeof(MachineChemFinisher), "CreateMachineInventoryWindow", new Type[5]
			{
				typeof(int),
				typeof(int),
				typeof(bool),
				typeof(bool),
				typeof(int)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchChemBatch), "CreatePostfix")));
			Add("30 MachineChemFinisher.ChemFinisher", AccessTools.Method(typeof(MachineChemFinisher), "ChemFinisher", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchChemBatch), "MachinePostfix")));
			Add("31 MachineChemFinisher.CanOutput", AccessTools.Method(typeof(MachineChemFinisher), "CanOutput", new Type[2]
			{
				typeof(GameItem),
				typeof(GameSlotInventory)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchChemBatch), "CanOutputPostfix")));
			Add("32 CustomUIManager.CreateWindow", AccessTools.Method(typeof(CustomUIManager), "CreateWindow", new Type[5]
			{
				typeof(string),
				typeof(string),
				typeof(string),
				typeof(GameObject),
				typeof(CustomUIManager.Style)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchNegotiationTablet), "CreateWindowPostfix")));
			Add("33 WaterFeatureHelper.UpdateWaterFeature", AccessTools.Method(typeof(WaterFeatureHelper), "UpdateWaterFeature", new Type[2]
			{
				typeof(GameItem),
				typeof(bool)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchWaterLabelSync), "Prefix")), new HarmonyMethod(AccessTools.Method(typeof(PatchWaterLabelSync), "Postfix")));
			Add("34 WaterHelper.HandleFilter", AccessTools.Method(typeof(WaterHelper), "HandleFilter", new Type[4]
			{
				typeof(string),
				typeof(int),
				typeof(GameItem),
				typeof(GameItem)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchFilterDurability), "Prefix")), new HarmonyMethod(AccessTools.Method(typeof(PatchFilterDurability), "Postfix")));
			Add("49 MachineHydroponic.GrowOneCycle hydroponic auto replant", AccessTools.Method(typeof(MachineHydroponic), "GrowOneCycle", new Type[3]
			{
				typeof(GameItem),
				typeof(GameItem),
				typeof(GameGridInventory)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchHydroponicReplant), "Postfix")));
			Add("50 StoreUIManager.Update space quick actions", AccessTools.Method(typeof(StoreUIManager), "Update", Type.EmptyTypes), new HarmonyMethod(AccessTools.Method(typeof(PatchQuickActions), "Prefix")), null);
			Add("51 PowerHelper.DrawPowerSource auto battery swap", AccessTools.Method(typeof(PowerHelper), "DrawPowerSource", new Type[2]
			{
				typeof(GameItem),
				typeof(int)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchBatteryAutoSwap), "Prefix")), null);
			Add("52 PowerHelper.CanDrawPowerSource battery swap log", AccessTools.Method(typeof(PowerHelper), "CanDrawPowerSource", new Type[2]
			{
				typeof(GameItem),
				typeof(int)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchBatteryAutoSwap), "CanDrawPostfix")));
			Add("53 PowerHelper.DrawPowerSource battery state refresh", AccessTools.Method(typeof(PowerHelper), "DrawPowerSource", new Type[2]
			{
				typeof(GameItem),
				typeof(int)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchBatteryAutoSwap), "DrawPostfix")));
			Add("54 ChemFinisherUIManager.OnChemRecipeSelected close recipe picker", AccessTools.Method(typeof(ChemFinisherUIManager), "OnChemRecipeSelected", new Type[1] { typeof(string) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchChemRecipeClose), "Postfix")));
			Add("55 WineHelper.InitInfiniteYeast bioreactor equip effect", AccessTools.Method(typeof(WineHelper), "InitInfiniteYeast", new Type[2]
			{
				typeof(GameItem),
				typeof(int)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(YeastBioreactor), "Postfix")));
			Add("56 ItemSelectHandler.TryEquipItem bioreactor equip effect", AccessTools.Method(typeof(ItemSelectHandler), "TryEquipItem", new Type[1] { typeof(GameItem) }), null, new HarmonyMethod(AccessTools.Method(typeof(YeastBioreactor), "OnEquipped")));
			Add("57 GameItem.MayTarget bioreactor fallback", AccessTools.Method(typeof(GameItem), "MayTarget", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(YeastBioreactorPatches), "MayTargetPrefix")), null);
			Add("58 GameItem.CanTarget bioreactor fallback", AccessTools.Method(typeof(GameItem), "CanTarget", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(YeastBioreactorPatches), "CanTargetPrefix")), null);
			Add("59 GameItem.Target bioreactor fallback", AccessTools.Method(typeof(GameItem), "Target", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(YeastBioreactorPatches), "TargetPrefix")), null);
			Add("61 StoreUIManager.Update pin shortcut", AccessTools.Method(typeof(StoreUIManager), "Update", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(ItemPinShortcut), "Postfix")));
			Add("62 ChemicalHelper.TransferLiquidToChem batch defer", AccessTools.Method(typeof(ChemicalHelper), "TransferLiquidToChem", new Type[3]
			{
				typeof(GameItem),
				typeof(GameItem),
				typeof(int)
			}), new HarmonyMethod(AccessTools.Method(typeof(BatchLiquidTransferPatch), "Prefix")), null);
			Add("63 LabelerBlueUIManager.OpenUI batch capture", AccessTools.Method(typeof(LabelerBlueUIManager), "OpenUI", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(PatchBlueLabeler), "OpenPrefix")), new HarmonyMethod(AccessTools.Method(typeof(PatchBlueLabeler), "OpenPostfix")));
			Add("64 LabelerBlueUIManager.OnEditEnd batch apply", AccessTools.Method(typeof(LabelerBlueUIManager), "OnEditEnd", new Type[1] { typeof(string) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchBlueLabeler), "EditEndPostfix")));
			Add("65 LabelerBlueUIManager.CloseUI clear batch", AccessTools.Method(typeof(LabelerBlueUIManager), "CloseUI", Type.EmptyTypes), new HarmonyMethod(AccessTools.Method(typeof(PatchBlueLabeler), "ClosePrefix")), null);
			Add("66 LabelerBlueUIManager.OnClearButtonClick clear batch", AccessTools.Method(typeof(LabelerBlueUIManager), "OnClearButtonClick", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchBlueLabeler), "ClearPostfix")));
			Add("67 LabelerBlueUIManager.OpenUI external clear batch", AccessTools.Method(typeof(LabelerBlueUIManager), "OpenUI", new Type[4]
			{
				typeof(string),
				typeof(Action<string>),
				typeof(Action),
				typeof(int)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchBlueLabeler), "ExternalOpenPrefix")), null);
			Add("68 ItemMouseDragHandler.Drag tab chooser", AccessTools.Method(typeof(ItemMouseDragHandler), "Drag", new Type[1] { typeof(Vector3) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "DragPostfix")));
			Add("69 ItemMouseDragHandler.EndDrag tab chooser cleanup", AccessTools.Method(typeof(ItemMouseDragHandler), "EndDrag", new Type[1] { typeof(bool) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "EndDragPostfix")));
			Add("70 MachineryTabs.FindDropInventoryAt tab chooser", AccessTools.Method(typeof(MachineryTabs), "FindDropInventoryAt", new Type[3]
			{
				typeof(Vector2),
				typeof(TreeNodeRender),
				typeof(PixelElement)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "FindDropPrefix")), null);
			Add("71 GameItem.MayHaveValidInventorySlot tab chooser", AccessTools.Method(typeof(GameItem), "MayHaveValidInventorySlot", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "MayHavePrefix")), null);
			Add("72 GameItem.TryFindOneValidInventorySlot tab chooser", AccessTools.Method(typeof(GameItem), "TryFindOneValidInventorySlot", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "FindOneSlotPrefix")), null);
			Add("73 ItemMultiSelectHandler.OnEventMouseMove tab chooser", AccessTools.Method(typeof(ItemMultiSelectHandler), "OnEventMouseMove", new Type[2]
			{
				typeof(Vector3),
				typeof(Vector3)
			}), null, new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "DragPostfix")));
			Add("74 ItemMultiSelectHandler.EndGroupDrag tab chooser cleanup", AccessTools.Method(typeof(ItemMultiSelectHandler), "EndGroupDrag", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchTabDropChooser), "EndDragPostfix")));
			Add("75 GameSlotInventory.TryInventorySlot drag replace", AccessTools.Method(typeof(GameSlotInventory), "TryInventorySlot", new Type[5]
			{
				typeof(GameItem),
				typeof(int),
				typeof(Vector2),
				typeof(GridShape),
				typeof(TagSystem)
			}), new HarmonyMethod(AccessTools.Method(typeof(PatchDragSlotReplace), "TryInventorySlotPrefix")), null);
			Add("76 GameSlotInventory.TryFindOneValidInventorySlot drag replace", AccessTools.Method(typeof(GameSlotInventory), "TryFindOneValidInventorySlot", new Type[1] { typeof(GameItem) }), new HarmonyMethod(AccessTools.Method(typeof(PatchDragSlotReplace), "TryFindOneSlotPrefix")), null);
			Add("77 SlotMarker.TryAcceptOnce drag replace", AccessTools.Method(typeof(SlotMarker), "TryAcceptOnce", new Type[1] { typeof(int) }), new HarmonyMethod(AccessTools.Method(typeof(PatchDragSlotReplace), "TryAcceptOncePrefix")), null);
			Add("78 ItemMouseDragHandler.StartDrag drag replace activate", AccessTools.Method(typeof(ItemMouseDragHandler), "StartDrag", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchDragSlotReplace), "StartPostfix")));
			Add("79 ItemMouseDragHandler.EndDrag drag replace deactivate", AccessTools.Method(typeof(ItemMouseDragHandler), "EndDrag", new Type[1] { typeof(bool) }), null, new HarmonyMethod(AccessTools.Method(typeof(PatchDragSlotReplace), "EndPostfix")));
			Log.Info("core patches: " + _ok + " applied, " + _failed + " skipped");
		}
	}

	internal static void EnsureDropdownPatch()
	{
		if (!_dropdownApplied && !_dropdownFailed)
		{
			if (_harmony == null)
			{
				ApplyCore();
			}
			if (_harmony == null)
			{
				_dropdownFailed = true;
				return;
			}
			if (Add("7 LabelerElement.OnDropdownValueChanged", AccessTools.Method(typeof(LabelerElement), "OnDropdownValueChanged", Type.EmptyTypes), null, new HarmonyMethod(AccessTools.Method(typeof(PatchDropdownChanged), "Postfix"))))
			{
				_dropdownApplied = true;
				return;
			}
			_dropdownFailed = true;
			Log.Warn("dropdown patch unavailable - live memory will update on panel close only");
		}
	}

	internal static void Remove()
	{
		try
		{
			if (_harmony != null)
			{
				_harmony.UnpatchAll("personal-qol-tweak.patches");
			}
		}
		catch
		{
		}
		_harmony = null;
		_coreApplied = false;
		_dropdownApplied = false;
		_dropdownFailed = false;
	}

	private static bool Add(string label, MethodBase target, HarmonyMethod prefix, HarmonyMethod postfix)
	{
		return Add(label, target, prefix, postfix, null);
	}

	private static bool Add(string label, MethodBase target, HarmonyMethod prefix, HarmonyMethod postfix, HarmonyMethod finalizer)
	{
		try
		{
			if (target == null)
			{
				_failed++;
				Log.Warn("[patch " + label + "] target not found - skipped");
				return false;
			}
			_harmony.Patch(target, prefix, postfix, (HarmonyMethod)null, finalizer);
			_ok++;
			return true;
		}
		catch (Exception ex)
		{
			_failed++;
			Log.Warn("[patch " + label + "] failed: " + ex.Message);
			return false;
		}
	}
}
