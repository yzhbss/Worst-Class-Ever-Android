using UnityEngine;

public class MonoObject : MonoBehaviour, IRecycle
{
	[HideInInspector]
	public bool markDestroy;

	public ulong m_uID { get; set; }

	public int m_ID { get; set; }

	protected virtual void Awake()
	{
		Initialize();
	}

	public void SetVisible(bool value)
	{
		base.gameObject.SafeSetActive(value);
		if (value)
		{
			OnActive();
		}
		else
		{
			OnPassive();
		}
	}

	public bool GetVisible()
	{
		return base.gameObject.activeSelf;
	}

	protected virtual void Initialize()
	{
	}

	protected virtual void OnActive()
	{
	}

	protected virtual void OnPassive()
	{
	}

	protected virtual void OnRecycle()
	{
	}

	public void Recycle()
	{
		OnRecycle();
	}

	public void Back()
	{
		if (markDestroy)
		{
			try
			{
				SetVisible(value: false);
				OnRecycle();
				return;
			}
			finally
			{
				Object.Destroy(base.gameObject);
			}
		}
		try
		{
			SetVisible(value: false);
		}
		finally
		{
			ObjectManager.PushMonoObj(this);
		}
	}

	protected virtual void Update()
	{
		OnUpdate(Time.deltaTime);
	}

	protected virtual void FixedUpdate()
	{
		OnFixedUpdate(Time.fixedDeltaTime);
	}

	protected virtual void LateUpdate()
	{
		OnLateUpdate(Time.deltaTime);
	}

	protected virtual void OnUpdate(float iDt)
	{
	}

	protected virtual void OnFixedUpdate(float iDt)
	{
	}

	protected virtual void OnLateUpdate(float iDt)
	{
	}
}
