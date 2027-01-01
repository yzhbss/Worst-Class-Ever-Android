using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.U2D;
using UnityEngine.UI;
using cfg;
using libx;

public sealed class BackpackSlotBar : MonoBehaviour
{
	private sealed class Slot
	{
		internal RectTransform root;

		internal Image background;

		internal Color idleBackgroundColor;

		internal Sprite idleSprite;

		internal RectTransform namePlate;

		internal GameObject idleOutline;

		internal Image icon;

		internal int itemId;

		internal string iconPath;

		internal bool isPeel;

		internal bool selected;

		internal Text key;

		internal Outline keyOutline;

		internal Color idleKeyColor;

		internal Text name;
	}

	[SerializeField]
	private RectTransform slotTemplate;

	[SerializeField]
	private RectTransform campusTemplate;

	[SerializeField]
	private Sprite campusSelected;

	[SerializeField]
	private GameObject campusShade;

	private bool usingCampusStyle;

	[SerializeField]
	private Color selectedBackgroundColor;

	[SerializeField]
	private Color selectedKeyColor;

	[SerializeField]
	[Min(1f)]
	private float selectedScale = 1.08f;

	[SerializeField]
	private CanvasGroup canvasGroup;

	[FormerlySerializedAs("corridorItemIcons")]
	[SerializeField]
	private Sprite[] hudItemIcons;

	[SerializeField]
	[Min(0.01f)]
	private float showDuration = 0.14f;

	[SerializeField]
	[Min(0.01f)]
	private float hideDuration = 0.09f;

	private readonly List<Slot> views = new List<Slot>();

	private Dictionary<string, Sprite> hudIconLookup;

	private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

	private AssetRequest atlasRequest;

	private RectTransform barRect;

	private Vector2 restPosition;

	private Sequence visibilityTween;

	private bool visible;

	private int visibleSlotCount;

	private RectTransform speakerIcon;

	private Vector3 iconRestScale;

	private ulong speakerUID;

	private void Awake()
	{
		barRect = (RectTransform)base.transform;
		restPosition = barRect.anchoredPosition;
	}

	internal Image GetSlotIcon(int index)
	{
		if ((uint)index >= views.Count)
		{
			return null;
		}
		return views[index].icon;
	}

	internal void PrepareHudIcons()
	{
		if (hudIconLookup != null || hudItemIcons == null || hudItemIcons.Length == 0)
		{
			return;
		}
		hudIconLookup = new Dictionary<string, Sprite>(hudItemIcons.Length);
		Sprite[] array = hudItemIcons;
		foreach (Sprite sprite in array)
		{
			if (sprite != null)
			{
				hudIconLookup.Add(sprite.name, sprite);
			}
		}
	}

	internal bool Matches(Unit[] items, Unit held, bool campus = false)
	{
		if (!visible || usingCampusStyle != campus || visibleSlotCount != items.Length)
		{
			return false;
		}
		for (int i = 0; i < items.Length; i++)
		{
			Slot slot = views[i];
			Unit unit = items[i];
			if (slot.itemId != (unit?.ID ?? 0) || slot.isPeel != BackpackComponent.IsUsablePeel(unit) || slot.selected != (unit != null && unit == held))
			{
				return false;
			}
			if (campus && unit != null && unit.ID == 6124 && speakerUID != unit.UID)
			{
				return false;
			}
			if (unit == null)
			{
				if (slot.icon.enabled || slot.icon.sprite != null)
				{
					return false;
				}
			}
			else if (!slot.icon.enabled || slot.icon.sprite == null)
			{
				return false;
			}
		}
		return true;
	}

	internal void Show(Unit[] items, Unit held, bool showKeys = true, bool campus = false)
	{
		if (items.Length == 0)
		{
			Hide();
			return;
		}
		ResetSpeakerIcon();
		bool flag = campus && campusTemplate != null;
		if (usingCampusStyle != flag)
		{
			foreach (Slot view in views)
			{
				view.root.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(view.root.gameObject);
			}
			views.Clear();
			usingCampusStyle = flag;
			if (campusShade != null)
			{
				campusShade.SetActive(flag);
			}
		}
		RectTransform rectTransform = (flag ? campusTemplate : slotTemplate);
		while (views.Count < items.Length)
		{
			RectTransform rectTransform2 = UnityEngine.Object.Instantiate(rectTransform, rectTransform.parent);
			Transform transform = (flag ? rectTransform2.Find("Face") : rectTransform2);
			Image component = transform.GetComponent<Image>();
			Text component2 = transform.Find("Key").GetComponent<Text>();
			component2.text = (views.Count + 1).ToString();
			views.Add(new Slot
			{
				root = rectTransform2,
				background = component,
				idleBackgroundColor = component.color,
				idleSprite = component.sprite,
				idleOutline = (flag ? null : rectTransform2.Find("IdleOutline").gameObject),
				namePlate = (flag ? ((RectTransform)transform.Find("NamePlate")) : null),
				icon = transform.Find("Icon").GetComponent<Image>(),
				key = component2,
				keyOutline = component2.GetComponent<Outline>(),
				idleKeyColor = component2.color,
				name = transform.Find(flag ? "NamePlate/Name" : "Name").GetComponent<Text>()
			});
		}
		visibleSlotCount = items.Length;
		for (int i = 0; i < views.Count; i++)
		{
			Slot slot = views[i];
			slot.root.gameObject.SetActive(i < items.Length);
			if (i >= items.Length)
			{
				continue;
			}
			Unit unit = items[i];
			Item item = ((unit == null) ? null : Tables.TbItem.GetOrDefault(unit.ID));
			bool flag2 = unit != null && unit == held;
			slot.itemId = unit?.ID ?? 0;
			if (flag && slot.itemId == 6124)
			{
				speakerUID = unit.UID;
				speakerIcon = slot.icon.rectTransform;
				iconRestScale = speakerIcon.localScale;
			}
			slot.isPeel = BackpackComponent.IsUsablePeel(unit);
			slot.selected = flag2;
			if (flag)
			{
				SetCampusSelection(slot, flag2);
			}
			else
			{
				slot.root.localScale = (flag2 ? (Vector3.one * selectedScale) : Vector3.one);
				slot.background.color = (flag2 ? selectedBackgroundColor : slot.idleBackgroundColor);
				slot.idleOutline.SetActive(!flag2);
				slot.key.color = (flag2 ? selectedKeyColor : slot.idleKeyColor);
				slot.keyOutline.enabled = !flag2;
			}
			string text = item?.IconPath;
			slot.iconPath = (slot.isPeel ? (text + "_peel") : text);
			slot.icon.sprite = GetIcon(slot.iconPath);
			slot.icon.enabled = slot.icon.sprite != null;
			bool flag3 = flag2 && item != null;
			(flag ? slot.namePlate.gameObject : slot.name.gameObject).SetActive(flag3);
			if (flag3)
			{
				slot.name.SetLocalizedContent(SingletonT<LocalizationMgr>.Instance.GetText(slot.isPeel ? (item.Name + "_peel") : item.Name));
				if (flag)
				{
					slot.namePlate.sizeDelta = new Vector2(Mathf.Max(66f, Mathf.Ceil(slot.name.preferredWidth) + 26f), 30f);
				}
			}
		}
		if (!visible)
		{
			bool num = visibilityTween != null;
			visibilityTween?.Kill();
			base.gameObject.SetActive(value: true);
			visible = true;
			if (!num)
			{
				barRect.anchoredPosition = restPosition + Vector2.down * 20f;
				barRect.localScale = Vector3.one * 0.92f;
				canvasGroup.alpha = 0f;
			}
			visibilityTween = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
			visibilityTween.Append(barRect.DOAnchorPos(restPosition, showDuration).SetEase(Ease.OutCubic));
			visibilityTween.Join(barRect.DOScale(1f, showDuration).SetEase(Ease.OutBack));
			visibilityTween.Join(canvasGroup.DOFade(1f, showDuration).SetEase(Ease.OutQuad));
			visibilityTween.OnComplete(() =>
			{
				visibilityTween = null;
			});
		}
	}

	private void SetCampusSelection(Slot slot, bool selected)
	{
		slot.background.sprite = (selected ? campusSelected : slot.idleSprite);
		slot.background.rectTransform.anchoredPosition = Vector2.up * (selected ? 17.4f : 8.4f);
		slot.icon.rectTransform.sizeDelta = Vector2.one * (selected ? 151.25f : 128.75f);
		slot.key.rectTransform.anchoredPosition = (selected ? new Vector2(-39f, 37f) : new Vector2(-35f, 34f));
		slot.key.color = (selected ? ((Color)new Color32(30, 35, 44, byte.MaxValue)) : slot.idleKeyColor);
	}

	internal void Hide()
	{
		if (!visible)
		{
			if (visibilityTween == null && base.gameObject.activeSelf)
			{
				base.gameObject.SetActive(value: false);
			}
			return;
		}
		visible = false;
		visibilityTween?.Kill();
		visibilityTween = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
		visibilityTween.Append(barRect.DOAnchorPos(restPosition + Vector2.down * 16f, hideDuration).SetEase(Ease.InQuad));
		visibilityTween.Join(barRect.DOScale(0.95f, hideDuration).SetEase(Ease.InQuad));
		visibilityTween.Join(canvasGroup.DOFade(0f, hideDuration).SetEase(Ease.OutQuad));
		visibilityTween.OnComplete(() =>
		{
			visibilityTween = null;
			base.gameObject.SetActive(value: false);
		});
	}

	private void LateUpdate()
	{
		if (!(speakerIcon == null))
		{
			CampusSpeakerComponent obj = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(speakerUID)?.GetComponent<CampusSpeakerComponent>();
			speakerIcon.localScale = iconRestScale * (1f + 0.21f * (obj?.Pulse ?? 0f));
		}
	}

	private void ResetSpeakerIcon()
	{
		if (speakerIcon != null)
		{
			speakerIcon.localScale = iconRestScale;
		}
		speakerIcon = null;
		speakerUID = 0uL;
	}

	private void OnDisable()
	{
		ResetSpeakerIcon();
		visibilityTween?.Kill();
		visibilityTween = null;
		visible = false;
		if (!(barRect == null))
		{
			barRect.anchoredPosition = restPosition;
			barRect.localScale = Vector3.one;
			canvasGroup.alpha = 1f;
		}
	}

	private Sprite GetIcon(string iconName)
	{
		if (string.IsNullOrEmpty(iconName))
		{
			return null;
		}
		if (hudIconLookup != null)
		{
			return hudIconLookup.GetValueOrDefault(iconName);
		}
		if (icons.TryGetValue(iconName, out var value) && value != null)
		{
			return value;
		}
		if (atlasRequest == null)
		{
			atlasRequest = AssetsMgr.Load<SpriteAtlas>("Assets/Pack/Item/ItemIcons.spriteatlasv2");
			AssetRequest assetRequest = atlasRequest;
			if (assetRequest != null && !assetRequest.isDone)
			{
				AssetRequest assetRequest2 = atlasRequest;
				assetRequest2.completed = (Action<AssetRequest>)Delegate.Combine(assetRequest2.completed, new Action<AssetRequest>(OnAtlasReady));
			}
		}
		value = (atlasRequest?.asset as SpriteAtlas)?.GetSprite(iconName);
		if (value != null)
		{
			icons[iconName] = value;
		}
		return value;
	}

	private void OnAtlasReady(AssetRequest request)
	{
		if (!visible || request.asset == null)
		{
			return;
		}
		for (int i = 0; i < visibleSlotCount; i++)
		{
			Slot slot = views[i];
			if (slot.itemId != 0 && !(slot.icon.sprite != null))
			{
				slot.icon.sprite = GetIcon(slot.iconPath);
				slot.icon.enabled = slot.icon.sprite != null;
			}
		}
	}

	private void OnDestroy()
	{
		foreach (Sprite value in icons.Values)
		{
			if (value != null)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		if (atlasRequest != null)
		{
			AssetRequest assetRequest = atlasRequest;
			assetRequest.completed = (Action<AssetRequest>)Delegate.Remove(assetRequest.completed, new Action<AssetRequest>(OnAtlasReady));
			AssetsMgr.Unload(atlasRequest);
		}
	}
}
