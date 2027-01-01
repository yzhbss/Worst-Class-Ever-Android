using System;
using System.Collections.Generic;
using UnityEngine;
using cfg;

public class FxInstance : MonoObject
{
	private struct FlashParticleState
	{
		public ParticleSystem system;

		public bool emissionEnabled;

		public ParticleSystemSimulationSpace simulationSpace;
	}

	protected int m_Length;

	protected float m_Timer;

	protected bool m_Loop;

	protected Animator m_Animator;

	protected Action<FxInstance> m_Callback;

	private float _duration;

	private float? lifetimeEndTime;

	private bool stunLifetimeManaged;

	private float stunRemaining;

	private ParticleSystem[] stunParticles;

	private bool[] stunParticleLoops;

	private float flashRemaining;

	private float flashDuration;

	private bool flashBurst;

	private float flashBurstFadeDuration;

	private List<FlashFaceTiming> flashFaceTimings;

	private Renderer[] flashRenderers;

	private Color[] flashColors;

	private MaterialPropertyBlock[] flashOriginalBlocks;

	private MaterialPropertyBlock flashBlock;

	private static readonly int FlashColorId = Shader.PropertyToID("_Color");

	private FlashParticleState[] flashParticleStates;

	public ulong OwerUID;

	public bool m_Inited { get; private set; }

	public bool m_bAwake { get; private set; }

	public Unit m_Owner { get; protected set; }

	public event Action<FxInstance> Recycled;

	public void SetStunLifetime(float duration)
	{
		if (base.m_ID != 100004)
		{
			return;
		}
		stunLifetimeManaged = true;
		stunRemaining = duration;
		_duration = 0f;
		if (stunParticles == null)
		{
			stunParticles = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			stunParticleLoops = new bool[stunParticles.Length];
			for (int i = 0; i < stunParticles.Length; i++)
			{
				stunParticleLoops[i] = stunParticles[i].main.loop;
			}
		}
		ParticleSystem[] array = stunParticles;
		foreach (ParticleSystem particleSystem in array)
		{
			if (!(particleSystem == null))
			{
				ParticleSystem.MainModule main = particleSystem.main;
				main.loop = true;
				if (!particleSystem.isPlaying)
				{
					particleSystem.Play(withChildren: false);
				}
			}
		}
	}

	private void RestoreStunParticles()
	{
		if (stunParticles != null)
		{
			for (int i = 0; i < stunParticles.Length; i++)
			{
				if (!(stunParticles[i] == null))
				{
					stunParticles[i].Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
					ParticleSystem.MainModule main = stunParticles[i].main;
					main.loop = stunParticleLoops[i];
				}
			}
		}
		stunParticles = null;
		stunParticleLoops = null;
		stunLifetimeManaged = false;
		stunRemaining = 0f;
	}

	private void RestoreFlashParticles()
	{
		if (flashParticleStates == null)
		{
			return;
		}
		FlashParticleState[] array = flashParticleStates;
		for (int i = 0; i < array.Length; i++)
		{
			FlashParticleState flashParticleState = array[i];
			if (!(flashParticleState.system == null))
			{
				flashParticleState.system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = flashParticleState.system.main;
				main.simulationSpace = flashParticleState.simulationSpace;
				ParticleSystem.EmissionModule emission = flashParticleState.system.emission;
				emission.enabled = flashParticleState.emissionEnabled;
			}
		}
		flashParticleStates = null;
	}

	private void ConfigureFlashParticles(float duration)
	{
		RestoreFlashParticles();
		ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		flashParticleStates = new FlashParticleState[componentsInChildren.Length];
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem particleSystem = componentsInChildren[i];
			ParticleSystem.MainModule main = particleSystem.main;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			flashParticleStates[i] = new FlashParticleState
			{
				system = particleSystem,
				emissionEnabled = emission.enabled,
				simulationSpace = main.simulationSpace
			};
			particleSystem.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
			emission.enabled = false;
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			particleSystem.Play(withChildren: false);
			ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
			{
				position = Vector3.zero,
				velocity = Vector3.zero,
				startLifetime = Mathf.Max(1f, duration + 1f),
				applyShapeToPosition = false
			};
			particleSystem.Emit(emitParams, 1);
		}
	}

	private void SetFlashBlindLifetime(float duration, bool burst)
	{
		flashBurst = burst;
		flashBurstFadeDuration = (burst ? Mathf.Max(0.001f, duration - FlashBlindComponent.SourceCueDuration) : 0f);
		ConfigureFlashParticles(duration);
		flashRemaining = (flashDuration = Mathf.Max(0f, duration));
		_duration = 0f;
		if (flashRenderers == null)
		{
			flashRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
			flashColors = new Color[flashRenderers.Length];
			flashOriginalBlocks = new MaterialPropertyBlock[flashRenderers.Length];
			flashBlock = new MaterialPropertyBlock();
		}
		for (int i = 0; i < flashRenderers.Length; i++)
		{
			Renderer renderer = flashRenderers[i];
			if (!(renderer == null))
			{
				if (flashOriginalBlocks[i] == null)
				{
					flashOriginalBlocks[i] = new MaterialPropertyBlock();
					renderer.GetPropertyBlock(flashOriginalBlocks[i]);
				}
				Material sharedMaterial = renderer.sharedMaterial;
				flashColors[i] = ((sharedMaterial != null && sharedMaterial.HasProperty(FlashColorId)) ? sharedMaterial.GetColor(FlashColorId) : Color.white);
			}
		}
		RefreshFlashColor();
	}

	public void SetFlashBurstLifetime(float duration)
	{
		base.transform.localScale = Vector3.one * 1.5f;
		SetFlashBlindLifetime(duration, burst: true);
	}

	public bool AddFlashFaceTiming(FlashFaceTiming timing)
	{
		float num = (float)(timing.endAt - NetRuntime.SessionTime);
		if (num <= 0f)
		{
			return false;
		}
		if (flashFaceTimings == null)
		{
			flashFaceTimings = new List<FlashFaceTiming>();
		}
		flashFaceTimings.Add(timing);
		if (num > flashRemaining)
		{
			SetFlashBlindLifetime(num, burst: false);
		}
		else
		{
			RefreshFlashColor();
		}
		return true;
	}

	private void RefreshFlashColor()
	{
		float num = (flashBurst ? Mathf.Clamp01(flashRemaining / flashBurstFadeDuration) : GetFlashFaceOpacity());
		for (int i = 0; i < flashRenderers.Length; i++)
		{
			Renderer renderer = flashRenderers[i];
			if (!(renderer == null))
			{
				renderer.GetPropertyBlock(flashBlock);
				Color value = flashColors[i];
				value.a *= num;
				flashBlock.SetColor(FlashColorId, value);
				renderer.SetPropertyBlock(flashBlock);
			}
		}
	}

	private float GetFlashFaceOpacity()
	{
		double sessionTime = NetRuntime.SessionTime;
		float num = 0f;
		foreach (FlashFaceTiming flashFaceTiming in flashFaceTimings)
		{
			if (!(sessionTime < flashFaceTiming.startAt))
			{
				float num2 = (float)(flashFaceTiming.endAt - sessionTime);
				if (num2 >= flashFaceTiming.recovery)
				{
					return 1f;
				}
				num = Mathf.Max(num, FlashBlindComponent.GetFadeAmount(num2, flashFaceTiming.recovery));
			}
		}
		return num;
	}

	protected override void Initialize()
	{
		base.Initialize();
		m_Animator = GetComponentInChildren<Animator>();
	}

	private void OnDisable()
	{
	}

	protected override void OnActive()
	{
		base.OnActive();
	}

	protected override void OnPassive()
	{
		base.OnPassive();
	}

	protected override void OnRecycle()
	{
		SingletonT<FxManager>.Instance.UnregisterFx(this);
		base.OnRecycle();
		if (m_Inited && m_Callback != null)
		{
			m_Callback(this);
			m_Callback = null;
		}
		if (flashRenderers != null)
		{
			for (int i = 0; i < flashRenderers.Length; i++)
			{
				if (flashRenderers[i] != null && flashOriginalBlocks[i] != null)
				{
					flashRenderers[i].SetPropertyBlock(flashOriginalBlocks[i]);
				}
				flashOriginalBlocks[i] = null;
			}
		}
		RestoreFlashParticles();
		RestoreStunParticles();
		if (flashBurst)
		{
			base.transform.localScale = Vector3.one;
		}
		flashBurst = false;
		flashRemaining = (flashDuration = (flashBurstFadeDuration = 0f));
		flashFaceTimings?.Clear();
		m_Timer = 0f;
		_duration = 0f;
		lifetimeEndTime = null;
		m_bAwake = false;
		m_Inited = false;
		OwerUID = 0uL;
		m_Owner = null;
		Action<FxInstance> action = Recycled;
		Recycled = null;
		action?.Invoke(this);
	}

	public virtual void SetAwake(Vector3 position, Vector3 rotation)
	{
		m_bAwake = true;
		SetLocalPosition(position);
		base.transform.localEulerAngles = rotation;
	}

	public void SetLocalPosition(Vector3 position)
	{
		vector3 offset = Tables.TbFx.Get(base.m_ID).Offset;
		base.transform.localPosition = position + new Vector3(offset.X, offset.Y, offset.Z);
	}

	public virtual void SetOwner(Unit owner)
	{
		m_Owner = owner;
	}

	public void RefreshLifetime()
	{
		if (m_Inited && m_bAwake)
		{
			m_Timer = 0f;
		}
	}

	public void Prepare(ulong uid, int cfgid, bool awake = true)
	{
		base.m_uID = uid;
		base.m_ID = cfgid;
		Fx fx = Tables.TbFx.Get(base.m_ID);
		if (fx == null)
		{
			Back();
			return;
		}
		m_Length = fx.Time;
		m_Loop = fx.Loop;
		if (!awake)
		{
			Back();
		}
		m_Inited = true;
	}

	protected override void OnUpdate(float iDt)
	{
		if (stunLifetimeManaged)
		{
			if (stunRemaining >= 0f)
			{
				stunRemaining = Mathf.Max(0f, stunRemaining - iDt);
				if (stunRemaining <= 0f)
				{
					Back();
				}
			}
			return;
		}
		if (base.m_ID == 100005 && flashDuration > 0f)
		{
			if (flashBurst)
			{
				flashRemaining = Mathf.Max(0f, flashRemaining - iDt);
			}
			else
			{
				double sessionTime = NetRuntime.SessionTime;
				flashRemaining = 0f;
				for (int num = flashFaceTimings.Count - 1; num >= 0; num--)
				{
					float num2 = (float)(flashFaceTimings[num].endAt - sessionTime);
					if (num2 <= 0f)
					{
						flashFaceTimings.RemoveAt(num);
					}
					else
					{
						flashRemaining = Mathf.Max(flashRemaining, num2);
					}
				}
			}
			RefreshFlashColor();
			if (flashRemaining <= 0f)
			{
				Back();
			}
			return;
		}
		if (lifetimeEndTime.HasValue)
		{
			if (Time.time >= lifetimeEndTime.Value)
			{
				Back();
			}
			return;
		}
		if (_duration > 0f)
		{
			_duration -= iDt;
			if (_duration <= 0f)
			{
				base.transform.SafeSetActive(active: false);
			}
		}
		if (m_bAwake && !m_Loop)
		{
			m_Timer += (int)(iDt * 1000f);
			if (m_Timer >= (float)m_Length)
			{
				Back();
			}
		}
	}

	protected override void OnFixedUpdate(float iDt)
	{
		if (m_bAwake)
		{
			_ = m_Loop;
		}
	}

	protected override void OnLateUpdate(float iDt)
	{
		if (m_bAwake)
		{
			_ = m_Loop;
		}
	}

	public void ForceBack()
	{
		Back();
	}

	public void SetDuration(float duration)
	{
		_duration = Mathf.Max(0f, duration);
	}

	public void ExtendLifetimeUntil(float endTime)
	{
		lifetimeEndTime = Mathf.Max(lifetimeEndTime ?? endTime, endTime);
	}
}
