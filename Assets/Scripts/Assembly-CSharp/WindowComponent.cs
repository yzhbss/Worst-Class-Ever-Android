using System.Collections.Generic;
using UnityEngine;

public sealed class WindowComponent : UnitComponent
{
	private sealed class GlassState
	{
		public Renderer Renderer { get; }

		public int MaterialIndex { get; }

		public Material OriginalMaterial { get; }

		public SharedGlassMaterial ClassMaterial { get; set; }

		public SharedGlassMaterial IdleMaterial { get; set; }

		public GlassState(Renderer renderer, int materialIndex, Material originalMaterial)
		{
			Renderer = renderer;
			MaterialIndex = materialIndex;
			OriginalMaterial = originalMaterial;
		}
	}

	private sealed class SharedGlassMaterial
	{
		private int mReferenceCount;

		private int mColorFrame = -1;

		public (Material Source, int ColorProperty, int Alpha) Key { get; }

		public Material Material { get; }

		public void RefreshColor(bool force)
		{
			int frameCount = Time.frameCount;
			if (force || mColorFrame != frameCount)
			{
				mColorFrame = frameCount;
				Color color = Key.Source.GetColor(Key.ColorProperty);
				color.a = (float)Key.Alpha / 255f;
				if (Material.GetColor(Key.ColorProperty) != color)
				{
					Material.SetColor(Key.ColorProperty, color);
				}
			}
		}

		public SharedGlassMaterial((Material Source, int ColorProperty, int Alpha) key)
		{
			Key = key;
			Material = new Material(key.Source)
			{
				name = $"{key.Source.name} (Window Alpha {key.Alpha})",
				hideFlags = HideFlags.DontSave
			};
		}

		public void Retain()
		{
			mReferenceCount++;
		}

		public bool ReleaseReference()
		{
			mReferenceCount--;
			return mReferenceCount == 0;
		}
	}

	private static readonly Dictionary<(Material Source, int ColorProperty, int Alpha), SharedGlassMaterial> mSharedMaterials = new Dictionary<(Material, int, int), SharedGlassMaterial>();

	private readonly List<GlassState> mGlasses = new List<GlassState>();

	private readonly List<Material> mMaterialBuffer = new List<Material>();

	private int mColorPropertyID;

	public ClassroomWindowConfig Config { get; private set; }

	public override void OnActive()
	{
		if (base.owner?.model != null)
		{
			OnBindObj(base.owner.model);
		}
	}

	public override void OnPassive()
	{
		Release();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		Release();
	}

	public override void OnRecycle()
	{
		Release();
		base.owner = null;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		Release();
		if (obj == null)
		{
			return;
		}
		Config = obj.GetComponent<ClassroomWindowConfig>();
		if (Config == null)
		{
			return;
		}
		string text = (string.IsNullOrEmpty(Config.colorProperty) ? "_BaseColor" : Config.colorProperty);
		mColorPropertyID = Shader.PropertyToID(text);
		HashSet<(Renderer, int)> hashSet = new HashSet<(Renderer, int)>();
		foreach (ClassroomWindowConfig.GlassRenderer renderer in Config.rendererList)
		{
			if (renderer == null || renderer.renderer == null)
			{
				continue;
			}
			mMaterialBuffer.Clear();
			renderer.renderer.GetSharedMaterials(mMaterialBuffer);
			if (renderer.materialIndex < 0 || renderer.materialIndex >= mMaterialBuffer.Count)
			{
				Debug.LogWarning("窗户的玻璃材质槽超出范围。", renderer.renderer);
				continue;
			}
			Material material = mMaterialBuffer[renderer.materialIndex];
			if (material == null || !material.HasProperty(mColorPropertyID))
			{
				Debug.LogWarning("窗户材质没有 " + text + " 颜色属性。", renderer.renderer);
			}
			else if (hashSet.Add((renderer.renderer, renderer.materialIndex)))
			{
				mGlasses.Add(new GlassState(renderer.renderer, renderer.materialIndex, material));
			}
		}
		mMaterialBuffer.Clear();
		MsgCenter.Register<EClassroomState>(301, ApplyState);
		ApplyState(MonoSingletonT<ClassroomManager>.Instance.curState);
	}

	public void RefreshAlpha()
	{
		if (Config != null)
		{
			ApplyState(MonoSingletonT<ClassroomManager>.Instance.curState, force: true);
		}
	}

	private void ApplyState(EClassroomState state)
	{
		ApplyState(state, force: false);
	}

	private void ApplyState(EClassroomState state, bool force)
	{
		if (Config == null)
		{
			return;
		}
		bool flag = state == EClassroomState.Classing;
		bool flag2 = !flag && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 15;
		int alpha = Mathf.Clamp(Config.classAlpha, 0, 255);
		int num = Mathf.Clamp(flag ? Config.classAlpha : Config.idleAlpha, 0, 255);
		foreach (GlassState mGlass in mGlasses)
		{
			if (mGlass.Renderer == null || mGlass.OriginalMaterial == null)
			{
				continue;
			}
			mMaterialBuffer.Clear();
			mGlass.Renderer.GetSharedMaterials(mMaterialBuffer);
			if (mGlass.MaterialIndex < mMaterialBuffer.Count)
			{
				SharedGlassMaterial sharedGlassMaterial = (flag ? mGlass.ClassMaterial : mGlass.IdleMaterial);
				SharedGlassMaterial sharedGlassMaterial2 = sharedGlassMaterial;
				if (sharedGlassMaterial2 == null || sharedGlassMaterial2.Key.Alpha != num)
				{
					sharedGlassMaterial2 = AcquireMaterial(mGlass.OriginalMaterial, mColorPropertyID, num);
				}
				sharedGlassMaterial2.RefreshColor(force);
				if (flag2 && mGlass.ClassMaterial == null)
				{
					mGlass.ClassMaterial = AcquireMaterial(mGlass.OriginalMaterial, mColorPropertyID, alpha);
				}
				if (mMaterialBuffer[mGlass.MaterialIndex] != sharedGlassMaterial2.Material)
				{
					mMaterialBuffer[mGlass.MaterialIndex] = sharedGlassMaterial2.Material;
					mGlass.Renderer.SetSharedMaterials(mMaterialBuffer);
				}
				if (flag)
				{
					mGlass.ClassMaterial = sharedGlassMaterial2;
				}
				else
				{
					mGlass.IdleMaterial = sharedGlassMaterial2;
				}
				if (sharedGlassMaterial != sharedGlassMaterial2)
				{
					ReleaseMaterial(sharedGlassMaterial);
				}
			}
		}
		mMaterialBuffer.Clear();
	}

	private static SharedGlassMaterial AcquireMaterial(Material source, int colorProperty, int alpha)
	{
		(Material, int, int) key = (source, colorProperty, alpha);
		if (!mSharedMaterials.TryGetValue(key, out var value))
		{
			value = new SharedGlassMaterial(key);
			mSharedMaterials.Add(key, value);
		}
		value.Retain();
		return value;
	}

	private static void ReleaseMaterial(SharedGlassMaterial shared)
	{
		if (shared != null && shared.ReleaseReference())
		{
			mSharedMaterials.Remove(shared.Key);
			if (Application.isPlaying)
			{
				Object.Destroy(shared.Material);
			}
			else
			{
				Object.DestroyImmediate(shared.Material);
			}
		}
	}

	private void Release()
	{
		MsgCenter.UnRegister(301, this);
		foreach (GlassState mGlass in mGlasses)
		{
			if (mGlass.Renderer != null)
			{
				mMaterialBuffer.Clear();
				mGlass.Renderer.GetSharedMaterials(mMaterialBuffer);
				if (mGlass.MaterialIndex < mMaterialBuffer.Count)
				{
					Material material = mMaterialBuffer[mGlass.MaterialIndex];
					if ((mGlass.ClassMaterial != null && material == mGlass.ClassMaterial.Material) || (mGlass.IdleMaterial != null && material == mGlass.IdleMaterial.Material))
					{
						mMaterialBuffer[mGlass.MaterialIndex] = mGlass.OriginalMaterial;
						mGlass.Renderer.SetSharedMaterials(mMaterialBuffer);
					}
				}
			}
			ReleaseMaterial(mGlass.ClassMaterial);
			ReleaseMaterial(mGlass.IdleMaterial);
		}
		mGlasses.Clear();
		mMaterialBuffer.Clear();
		Config = null;
	}
}
