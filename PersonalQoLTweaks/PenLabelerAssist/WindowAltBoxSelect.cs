using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenLabelerAssist;

internal static class WindowAltBoxSelect
{
	private static bool _bypassDragSurface;

	public static bool Active { get; private set; }

	public static bool BypassDragSurface => _bypassDragSurface;

	public static bool CanStart(ItemMultiSelectHandler handler, ISet<KeyCode> keysPressed)
	{
		try
		{
			if (!ModSettings.WindowAltBoxSelect)
			{
				return false;
			}
			if (handler == null || keysPressed == null)
			{
				return false;
			}
			if (MultiSelectCompat.HasSelection())
			{
				return false;
			}
			if (!keysPressed.Contains(handler.key))
			{
				return false;
			}
			if (ItemPinHelper.BlocksClicks)
			{
				return false;
			}
			if (UIDragHandler.isDraggingAnyUI)
			{
				return false;
			}
			if (!QoLKeyBindings.IsBoxSelectModifierDown())
			{
				return false;
			}
			if (QoLKeyBindings.SnapConflictsWithBoxSelect())
			{
				return false;
			}
			if (QoLKeyBindings.IsSnapModifierDown())
			{
				return false;
			}
			Vector2 screenPoint = (Vector2)(Input.mousePosition);
			if (!IsPointerInsideWindow(screenPoint))
			{
				return false;
			}
			return !IsPointerOverInteractive(screenPoint);
		}
		catch
		{
			return false;
		}
	}

	public static void SetDragSurfaceBypass(bool value)
	{
		_bypassDragSurface = value;
	}

	public static void MarkActive(ItemMultiSelectHandler handler)
	{
		Active = handler != null && handler.HasSelection;
	}

	public static bool ShouldBypassMove(ItemMultiSelectHandler handler)
	{
		if (!Active)
		{
			return false;
		}
		if (handler == null || !handler.HasSelection)
		{
			Active = false;
			return false;
		}
		if (StoreUIManager.Instance != null)
		{
			return StoreUIManager.Instance.hoveringStoreUI;
		}
		return false;
	}

	public static bool ShouldBlockWindowDrag(TreeNodeRender render)
	{
		if (!Active || render == null)
		{
			return false;
		}
		try
		{
			if (render.FindParentElement<GameItemElement>() != null)
			{
				return false;
			}
			if (render.FindParentElement<GameInventory>() != null)
			{
				return false;
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static void RestoreUi()
	{
		try
		{
			if (StoreUIManager.Instance != null)
			{
				StoreUIManager.Instance.hoveringStoreUI = true;
			}
		}
		catch
		{
		}
	}

	public static void Clear()
	{
		Active = false;
		_bypassDragSurface = false;
	}

	private static bool IsPointerInsideWindow(Vector2 screenPoint)
	{
		try
		{
			return RenderHandler.RaycastFindParentElement<PixelWindow>(screenPoint, (TreeNodeRender)null) != null;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsPointerOverInteractive(Vector2 screenPoint)
	{
		try
		{
			EventSystem current = EventSystem.current;
			if (current == null)
			{
				return false;
			}
			PointerEventData val = new PointerEventData(current)
			{
				position = screenPoint
			};
			List<RaycastResult> list = new List<RaycastResult>();
			current.RaycastAll(val, list);
			if (list.Count == 0)
			{
				return false;
			}
			RaycastResult val2 = list[0];
			GameObject gameObject = val2.gameObject;
			if (gameObject == null)
			{
				return false;
			}
			if (gameObject.GetComponentInParent<UIDragHandler>() != null)
			{
				return true;
			}
			if (gameObject.GetComponentInParent<Selectable>() != null)
			{
				return true;
			}
			TreeNodeRender component = gameObject.GetComponent<TreeNodeRender>();
			if (component == null)
			{
				return false;
			}
			PixelElement val3 = component.FindParentElement();
			if (val3 is GameItemElement)
			{
				return true;
			}
			if (val3 is SelectableElement)
			{
				return true;
			}
			if (val3 is MachinerySlider)
			{
				return true;
			}
			if (component.eventHandler == null)
			{
				return false;
			}
			if (component.eventHandler.mouseClickFunc.Count > 0 || component.eventHandler.mouseUpFunc.Count > 0)
			{
				return true;
			}
			if (val3 == null)
			{
				return false;
			}
			if (!(val3 is PixelWindow) && (component.eventHandler.mouseBeginDragFunc.Count > 0 || component.eventHandler.mouseDragFunc.Count > 0))
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}
}
