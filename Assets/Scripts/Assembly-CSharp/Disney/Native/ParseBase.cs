using System.Collections.Generic;
using Mix;
using UnityEngine;
using UnityEngine.UI;

namespace Disney.Native
{
	// Hands out the int ids the native accessibility layer expects.
	// Kept outside the generic class so every ParseBase<T> shares one id space,
	// the same way GetInstanceID() values used to be unique across all of them.
	internal static class AccessibilityViewIds
	{
		private static readonly Dictionary<EntityId, int> s_Ids = new Dictionary<EntityId, int>();

		private static int s_Next = 1;

		public static int Get(Object aObj)
		{
			EntityId entityId = aObj.GetEntityId();
			int value;
			if (!s_Ids.TryGetValue(entityId, out value))
			{
				value = s_Next++;
				s_Ids.Add(entityId, value);
			}
			return value;
		}
	}

	public class ParseBase<T>
	{
		protected IAccessibilityLocalization localization;

		protected Dictionary<int, T> items = new Dictionary<int, T>();

		public ParseBase(IAccessibilityLocalization aLocalization)
		{
			localization = aLocalization;
		}

		public void Clear()
		{
			items.Clear();
		}

		public string GetTokenText(AccessibilitySettings aSettings)
		{
			string text = string.Empty;
			if (aSettings == null)
			{
				return text;
			}
			if (aSettings is ScrollerAccessibilitySettings && ((ScrollerAccessibilitySettings)aSettings).birthdateScroller != null)
			{
				return ((ScrollerAccessibilitySettings)aSettings).GetSayScrollText(0);
			}
			if (!string.IsNullOrEmpty(aSettings.DynamicText))
			{
				return aSettings.DynamicText;
			}
			if (!string.IsNullOrEmpty(aSettings.CustomToken))
			{
				text = localization.GetString(aSettings.CustomToken);
			}
			if (aSettings.ReferenceToken != null)
			{
				Text componentInChildren = aSettings.ReferenceToken.GetComponentInChildren<Text>();
				if (componentInChildren != null)
				{
					text = text + " " + componentInChildren.text;
				}
			}
			return text;
		}

		public void Parse(GameObject[] gameObjects)
		{
			List<int> list = new List<int>();
			foreach (GameObject gameObject in gameObjects)
			{
				if (!gameObject.activeSelf)
				{
					continue;
				}
				T[] componentsInChildren = gameObject.GetComponentsInChildren<T>(false);
				T[] array = componentsInChildren;
				foreach (T val in array)
				{
					Object obj = val as Object;
					if (obj == null)
					{
						continue;
					}
					AccessibilitySettings component = GetGameobject(val).GetComponent<AccessibilitySettings>();
					if (!(component != null) || component.IgnoreText || (component.VoiceOnly && MonoSingleton<NativeAccessiblityManager>.Instance.AccessibilityLevel != NativeAccessibilityLevel.VOICE) || component.DontRender)
					{
						continue;
					}
					if (GetGameobject(val).transform.parent.gameObject.activeSelf && component.VisibleOnlyForSwitchControl)
					{
						GetGameobject(val).SetActive(true);
					}
					if (!GetGameobject(val).activeSelf)
					{
						continue;
					}
					int instanceID = AccessibilityViewIds.Get(obj);
					if (MonoSingleton<NativeAccessiblityManager>.Instance.HiddenScrollItemIds.IndexOf(component) <= -1)
					{
						list.Add(instanceID);
						if (items.ContainsKey(instanceID))
						{
							Update(val, instanceID);
							continue;
						}
						Add(val, instanceID, component.VoiceOnly);
						items.Add(instanceID, val);
					}
				}
			}
			Dictionary<int, T> dictionary = new Dictionary<int, T>();
			foreach (KeyValuePair<int, T> item in items)
			{
				if (item.Value != null && list.Contains(item.Key))
				{
					dictionary.Add(item.Key, item.Value);
				}
				else
				{
					Remove(item.Key);
				}
			}
			items = dictionary;
		}

		protected virtual GameObject GetGameobject(T aItem)
		{
			return (aItem as Component).gameObject;
		}

		protected virtual void Add(T aItem, int aId, bool isVoiceOnly)
		{
			AccessibilitySettings component = GetGameobject(aItem).GetComponent<AccessibilitySettings>();
			Rect rectInPhysicalScreenSpace = Util.GetRectInPhysicalScreenSpace(GetGameobject(aItem).GetComponent<RectTransform>());
			string tokenText = GetTokenText(component);
			if (isVoiceOnly)
			{
				MonoSingleton<NativeAccessiblityManager>.Instance.Native.RenderText(aId, rectInPhysicalScreenSpace, tokenText);
			}
			else
			{
				MonoSingleton<NativeAccessiblityManager>.Instance.Native.RenderButton(aId, rectInPhysicalScreenSpace, tokenText);
			}
		}

		protected virtual void Update(T aItem, int aId)
		{
			AccessibilitySettings component = GetGameobject(aItem).GetComponent<AccessibilitySettings>();
			Rect rectInPhysicalScreenSpace = Util.GetRectInPhysicalScreenSpace(GetGameobject(aItem).GetComponent<RectTransform>());
			MonoSingleton<NativeAccessiblityManager>.Instance.Native.UpdateView(aId, rectInPhysicalScreenSpace, GetTokenText(component));
		}

		protected virtual void Remove(int aId)
		{
			MonoSingleton<NativeAccessiblityManager>.Instance.Native.RemoveView(aId);
		}
	}
}