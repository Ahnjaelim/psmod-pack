using UnityEngine;

namespace PenLabelerAssist;

internal sealed class DrJacksonTabletPlacement : MonoBehaviour
{
	private const float LeftMargin = 24f;

	private RectTransform _rect;

	private bool _captured;

	private bool _canAnchorLeft;

	private bool _activeAtJackson;

	private Vector2 _defaultAnchorMin;

	private Vector2 _defaultAnchorMax;

	private Vector2 _defaultPivot;

	private Vector2 _defaultPosition;

	private void Awake()
	{
		ref RectTransform rect = ref _rect;
		Transform transform = ((Component)this).transform;
		rect = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		CaptureDefault();
	}

	private void OnEnable()
	{
		if (_rect == null)
		{
			return;
		}
		if (!_captured)
		{
			CaptureDefault();
		}
		if (!ModSettings.JacksonTabletLeft || !IsDrJackson())
		{
			if (_activeAtJackson)
			{
				RestoreDefault();
				_activeAtJackson = false;
			}
		}
		else if (!_activeAtJackson && ApplyLeft())
		{
			_activeAtJackson = true;
		}
	}

	private void CaptureDefault()
	{
		if (!(_rect == null) && !_captured)
		{
			_captured = true;
			_defaultAnchorMin = _rect.anchorMin;
			_defaultAnchorMax = _rect.anchorMax;
			_defaultPivot = _rect.pivot;
			_defaultPosition = _rect.anchoredPosition;
			_canAnchorLeft = Mathf.Abs(_defaultAnchorMax.x - _defaultAnchorMin.x) < 0.001f;
		}
	}

	private static bool IsDrJackson()
	{
		try
		{
			MapUIManager instance = MapUIManager.Instance;
			return instance != null && instance.Current != null && instance.Current.Id == "dr_jackson";
		}
		catch
		{
			return false;
		}
	}

	private bool ApplyLeft()
	{
		if (!_canAnchorLeft)
		{
			return false;
		}
		try
		{
			_rect.anchorMin = new Vector2(0f, _defaultAnchorMin.y);
			_rect.anchorMax = new Vector2(0f, _defaultAnchorMax.y);
			_rect.pivot = new Vector2(0f, _defaultPivot.y);
			_rect.anchoredPosition = new Vector2(24f, _defaultPosition.y);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private void RestoreDefault()
	{
		if (!_captured || _rect == null)
		{
			return;
		}
		try
		{
			_rect.anchorMin = _defaultAnchorMin;
			_rect.anchorMax = _defaultAnchorMax;
			_rect.pivot = _defaultPivot;
			_rect.anchoredPosition = _defaultPosition;
		}
		catch
		{
		}
	}
}
