using System;
using UnityEngine;

namespace PenLabelerAssist;

internal static class TabSwitcher
{
	private static GameObject _handlerObject;

	private static MachineryTabs _lastTabs;

	public static MachineryTabs LastTabs
	{
		get
		{
			if (_lastTabs == null)
			{
				return null;
			}
			try
			{
				if (_lastTabs.handler == null || _lastTabs.count <= 1)
				{
					_lastTabs = null;
					return null;
				}
			}
			catch
			{
				_lastTabs = null;
				return null;
			}
			return _lastTabs;
		}
	}

	public static void Remember(MachineryTabs tabs)
	{
		if (tabs != null)
		{
			_lastTabs = tabs;
		}
	}

	public static void RememberFromWindow(PixelWindow window)
	{
		try
		{
			if (window == null || window.handler == null)
			{
				return;
			}
			TreeNodeRender[] componentsInChildren = ((Component)window.handler).GetComponentsInChildren<TreeNodeRender>(true);
			foreach (TreeNodeRender val in componentsInChildren)
			{
				if (!(val == null))
				{
					PixelElement element = val.element;
					MachineryTabs val2 = (MachineryTabs)(object)((element is MachineryTabs) ? element : null);
					if (val2 != null && val2.count > 1)
					{
						_lastTabs = val2;
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn("tab switch window lookup failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	public static void Ensure()
	{
		try
		{
			if (!(_handlerObject != null))
			{
				if (InputActionManager.current == null)
				{
					Log.Debug("tab switch: input manager not ready");
					return;
				}
				_handlerObject = new GameObject("PenQoL_TabSwitch");
				_handlerObject.AddComponent<QoLTabInputHandler>();
				Log.Debug("tab switch handler created");
			}
		}
		catch (Exception ex)
		{
			Log.Warn("tab switch handler failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	public static void Dispose()
	{
		try
		{
			if (_handlerObject != null)
			{
				Object.Destroy(_handlerObject);
			}
		}
		catch
		{
		}
		_handlerObject = null;
		_lastTabs = null;
	}
}
