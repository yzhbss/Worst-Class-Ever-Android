using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using cfg;

public class ExpressionItem : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[SerializeField]
	[Tooltip("表情图标，选中时通过变色显示高亮")]
	private Image mIconImg;

	[SerializeField]
	[Tooltip("表情背景，不可用时与图标一起通过灰度材质去色")]
	private Image mBgImg;

	[SerializeField]
	[Tooltip("未选中表情时的图标颜色")]
	private Color mUnSelectedColor = new Color(1f, 0.85f, 0.3f, 1f);

	[SerializeField]
	[Tooltip("选中表情时的图标颜色")]
	private Color mSelectedColor = new Color(1f, 0.85f, 0.3f, 1f);

	[SerializeField]
	[Tooltip("不可用时供背景和图标共同使用的灰度材质")]
	private Material mGrayMaterial;

	[SerializeField]
	[Min(1f)]
	[Tooltip("选中时整个表情项相对原始尺寸的放大倍数")]
	private float mSelectedScale = 1.15f;

	[SerializeField]
	[Min(0f)]
	[Tooltip("选中放大及取消恢复的动画时长，单位为秒")]
	private float mScaleDuration = 0.12f;

	private Transform mItemTransform;

	private Vector3 mOriginalItemScale;

	private Tween mScaleTween;

	private bool mIsSelected;

	private Material mOriginalIconMaterial;

	private Material mOriginalBgMaterial;

	private bool mGrayMaterialApplied;

	public Expression Data { get; private set; }

	public bool IsHovered { get; private set; }

	public bool IsAvailable { get; private set; }

	public void SetData(Expression expression)
	{
		Data = expression;
		IsAvailable = expression != null;
		ResetSelection();
		if (mIconImg != null && expression != null)
		{
			mIconImg.SetSprite(expression.Icon, EUIAtlasType.Expression);
			// ===== 移植补丁：图集为空时直载表情示范图 =====
			if (mIconImg.sprite == null)
			{
				Expression current = expression;
				PortExpressionSpriteCache.Bind(mIconImg, expression.Icon, () => Data == current);
			}
		}
	}

	public void SetSelected(bool selected)
	{
		selected = selected && Data != null;
		mIsSelected = selected;
		RefreshColor();
		CacheItemScale();
		if (!base.isActiveAndEnabled)
		{
			ResetSelection();
			return;
		}
		if (mScaleDuration <= 0f)
		{
			mScaleTween?.Pause();
			mItemTransform.localScale = (selected ? (mOriginalItemScale * Mathf.Max(1f, mSelectedScale)) : mOriginalItemScale);
			return;
		}
		if (mScaleTween == null || !mScaleTween.IsActive())
		{
			mItemTransform.localScale = mOriginalItemScale;
			if (!selected)
			{
				return;
			}
			mScaleTween = mItemTransform.DOScale(mOriginalItemScale * Mathf.Max(1f, mSelectedScale), mScaleDuration).SetEase(Ease.OutSine).SetAutoKill(autoKillOnCompletion: false)
				.SetRecyclable(recyclable: false)
				.SetUpdate(isIndependentUpdate: true)
				.Pause();
		}
		if (selected)
		{
			mScaleTween.PlayForward();
		}
		else
		{
			mScaleTween.PlayBackwards();
		}
	}

	public void SetAvailable(bool available)
	{
		available = available && Data != null;
		if (IsAvailable != available)
		{
			IsAvailable = available;
			RefreshColor();
		}
	}

	private void RefreshColor()
	{
		if (mIconImg != null)
		{
			mIconImg.color = ((IsAvailable && mIsSelected) ? mSelectedColor : mUnSelectedColor);
		}
		RefreshGrayMaterial();
	}

	private void RefreshGrayMaterial()
	{
		bool flag = Data != null && !IsAvailable && mGrayMaterial != null;
		if (mGrayMaterialApplied == flag)
		{
			return;
		}
		if (!flag)
		{
			RestoreOriginalMaterials();
		}
		else if (!(mIconImg == null) || !(mBgImg == null))
		{
			mOriginalIconMaterial = ((mIconImg != null) ? mIconImg.material : null);
			mOriginalBgMaterial = ((mBgImg != null) ? mBgImg.material : null);
			if (mIconImg != null)
			{
				mIconImg.material = mGrayMaterial;
			}
			if (mBgImg != null)
			{
				mBgImg.material = mGrayMaterial;
			}
			mGrayMaterialApplied = true;
		}
	}

	private void RestoreOriginalMaterials()
	{
		if (mGrayMaterialApplied)
		{
			mGrayMaterialApplied = false;
			if (mIconImg != null)
			{
				mIconImg.material = mOriginalIconMaterial;
			}
			if (mBgImg != null)
			{
				mBgImg.material = mOriginalBgMaterial;
			}
			mOriginalIconMaterial = null;
			mOriginalBgMaterial = null;
		}
	}

	private void CacheItemScale()
	{
		if (!(mItemTransform != null))
		{
			mItemTransform = base.transform;
			mOriginalItemScale = mItemTransform.localScale;
		}
	}

	private void ResetSelection()
	{
		IsHovered = false;
		mIsSelected = false;
		RefreshColor();
		CacheItemScale();
		if (mScaleTween != null && mScaleTween.IsActive())
		{
			mScaleTween.Rewind();
		}
		if (mItemTransform != null)
		{
			mItemTransform.localScale = mOriginalItemScale;
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		IsHovered = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		IsHovered = false;
	}

	private void OnDisable()
	{
		ResetSelection();
	}

	private void OnDestroy()
	{
		RestoreOriginalMaterials();
		mScaleTween?.Kill();
		mScaleTween = null;
	}
}
