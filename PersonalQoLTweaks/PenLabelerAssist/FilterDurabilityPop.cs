using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PenLabelerAssist;

internal static class FilterDurabilityPop
{
	private sealed class Layer
	{
		public TreeNodeRender Node;

		public float Dx;

		public float Dy;
	}

	public static void Show(string message, GameItem filter, GameItem owner, bool requireWarningSetting = true)
	{
		if (string.IsNullOrEmpty(message))
		{
			return;
		}
		try
		{
			if (requireWarningSetting && !ModSettings.FilterDurabilityWarning)
			{
				return;
			}
			if (RenderHandler.current == null || RenderHandler.current.overlayRoot == null)
			{
				Fallback(message);
				return;
			}
			float scale = Scale();
			if (!TryGetAnchor(filter, owner, out var position))
			{
				position = StartPosition();
			}
			if (!TryScreenToOverlay(position, out var localPosition))
			{
				localPosition = Vector2.zero;
			}
			localPosition.y += 22f;
			List<Layer> list = new List<Layer>();
			AddLayer(list, message, new Color(0.05f, 0.03f, 0.03f, 1f), -1f, -1f);
			AddLayer(list, message, new Color(0.05f, 0.03f, 0.03f, 1f), 1f, -1f);
			AddLayer(list, message, new Color(0.95f, 0.25f, 0.18f, 1f), 0f, 0f);
			if (list.Count == 0)
			{
				Fallback(message);
			}
			else
			{
				ModHelper.StartCoroutine("personal-qol-tweak", Animate(list, localPosition, scale));
			}
		}
		catch (Exception ex)
		{
			Log.Debug("filter pop failed: " + ex.Message);
			Fallback(message);
		}
	}

	private static bool TryGetAnchor(GameItem filter, GameItem owner, out Vector2 position)
	{
		position = Vector2.zero;
		GameItemElement val = (GameItemElement)(object)((filter is GameItemElement) ? filter : null);
		if (val != null && val.middle != null && val.middle.rectTransform != null && val.handler != null && ((Component)val.handler).gameObject.activeInHierarchy)
		{
			return TryWorldToScreen(val.middle.rectTransform, out position);
		}
		GameItemElement val2 = (GameItemElement)(object)((owner is GameItemElement) ? owner : null);
		if (val2 != null && val2.middle != null && val2.middle.rectTransform != null && val2.handler != null && ((Component)val2.handler).gameObject.activeInHierarchy)
		{
			return TryWorldToScreen(val2.middle.rectTransform, out position);
		}
		if (owner != null && owner.contentWindow != null && owner.contentWindow.IsVisible())
		{
			return TryWorldToScreen(owner.contentWindow.rectTransform, out position);
		}
		return false;
	}

	private static bool TryScreenToOverlay(Vector2 screenPosition, out Vector2 localPosition)
	{
		localPosition = Vector2.zero;
		try
		{
			TreeNodeRender val = ((RenderHandler.current != null) ? RenderHandler.current.overlayRoot : null);
			RectTransform val2 = ((val != null) ? val.rectTransform : null);
			if (val2 == null)
			{
				return false;
			}
			Canvas componentInParent = ((Component)val2).GetComponentInParent<Canvas>();
			Camera val3 = ((componentInParent != null && (int)componentInParent.renderMode != 0) ? componentInParent.worldCamera : null);
			return RectTransformUtility.ScreenPointToLocalPointInRectangle(val2, screenPosition, val3, out localPosition);
		}
		catch
		{
			return false;
		}
	}

	private static bool TryWorldToScreen(RectTransform target, out Vector2 position)
	{
		position = Vector2.zero;
		try
		{
			Canvas componentInParent = ((Component)target).GetComponentInParent<Canvas>();
			Camera val = ((componentInParent != null && (int)componentInParent.renderMode != 0) ? componentInParent.worldCamera : null);
			position = RectTransformUtility.WorldToScreenPoint(val, ((Transform)target).position);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void AddLayer(List<Layer> layers, string text, Color color, float dx, float dy)
	{
		TreeNodeRender val = TreeNodeRender.InstantiateText();
		if (!(val == null) && !(val.text == null))
		{
			val = val.SetParent(RenderHandler.current.overlayRoot);
			if (!(val == null) && !(val.text == null))
			{
				((TMP_Text)val.text).text = text;
				((TMP_Text)val.text).fontSize = 16f;
				((TMP_Text)val.text).enableAutoSizing = false;
				((TMP_Text)val.text).alignment = (TextAlignmentOptions)514;
				((TMP_Text)val.text).fontStyle = (FontStyles)1;
				((Graphic)val.text).color = color;
				((Graphic)val.text).raycastTarget = false;
				((Behaviour)val.text).enabled = true;
				val.rectTransform.pivot = new Vector2(0.5f, 0.5f);
				val.rectTransform.sizeDelta = new Vector2(260f, 44f);
				((Transform)val.rectTransform).SetAsLastSibling();
				layers.Add(new Layer
				{
					Node = val,
					Dx = dx,
					Dy = dy
				});
			}
		}
	}

	private static IEnumerator Animate(List<Layer> layers, Vector2 start, float scale)
	{
		float t = 0f;
		while (t < 1.8f)
		{
			float num = Mathf.Clamp01(t / 1.8f);
			float num2 = PopScale(t);
			float num3 = (1f - Mathf.Pow(1f - num, 2.2f)) * 24f;
			float a = ((t < 1.15f) ? 1f : Mathf.Clamp01(1f - (t - 1.15f) / 0.65f));
			for (int i = 0; i < layers.Count; i++)
			{
				Layer layer = layers[i];
				if (!(layer.Node == null) && !(layer.Node.text == null))
				{
					Color color = ((Graphic)layer.Node.text).color;
					color.a = a;
					((Graphic)layer.Node.text).color = color;
					layer.Node.rectTransform.anchoredPosition = new Vector2(start.x + layer.Dx * scale * num2, start.y + (num3 + layer.Dy) * scale * num2);
					((Transform)layer.Node.rectTransform).localScale = new Vector3(num2, num2, 1f);
				}
			}
			t += Time.unscaledDeltaTime;
			yield return null;
		}
		for (int j = 0; j < layers.Count; j++)
		{
			if (layers[j].Node != null)
			{
				Object.Destroy(((Component)layers[j].Node).gameObject);
			}
		}
	}

	private static float PopScale(float t)
	{
		if (t < 0.12f)
		{
			return Mathf.Lerp(0.2f, 1.35f, t / 0.12f);
		}
		if (t < 0.3f)
		{
			return Mathf.Lerp(1.35f, 1f, (t - 0.12f) / 0.18f);
		}
		return 1f + 0.03f * Mathf.Sin((t - 0.3f) * 10f);
	}

	private static float Scale()
	{
		try
		{
			if (RenderHandler.current != null && RenderHandler.current.windowUICanvas != null)
			{
				float scaleFactor = RenderHandler.current.windowUICanvas.scaleFactor;
				if (scaleFactor > 0f)
				{
					return scaleFactor;
				}
			}
		}
		catch
		{
		}
		return 1f;
	}

	private static Vector2 StartPosition()
	{
		float num = LetterboxManager.GameAreaX;
		float num2 = LetterboxManager.GameAreaY;
		float num3 = LetterboxManager.GameAreaWidth;
		float num4 = LetterboxManager.GameAreaHeight;
		return new Vector2(num + num3 * 0.5f, num2 + num4 * 0.575f);
	}

	private static void Fallback(string message)
	{
		try
		{
			if (StoreUIManager.Instance != null)
			{
				StoreUIManager.Instance.Notify(message, "sec");
			}
		}
		catch
		{
		}
	}
}
