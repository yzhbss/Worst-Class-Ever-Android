using UnityEngine;

public class MonoSingletonT<T> : MonoBehaviour where T : MonoSingletonT<T>
{
	private static T _instance;

	private static bool _shutdown;

	private static bool _pause;

	public static bool Pause
	{
		get
		{
			return _pause;
		}
		set
		{
			_pause = value;
		}
	}

	public static T Instance
	{
		get
		{
			if (_instance == null)
			{
				GameObject gameObject = new GameObject($"[{typeof(T).Name}-ST]");
				if (GameRoot.Inst != null)
				{
					gameObject.transform.parent = GameRoot.Inst.gameObject.transform;
				}
				_instance = gameObject.AddComponent<T>();
			}
			return _instance;
		}
	}

	public static void Init()
	{
		Instance.OnInit();
	}

	public static void Reset()
	{
		if (_instance != null)
		{
			_instance.OnReset();
		}
	}

	public static void Destroy()
	{
		if (_instance != null)
		{
			GameObject obj = _instance.gameObject;
			if (!Application.isPlaying)
			{
				_instance.OnSingletonDestroy();
			}
			if (Application.isPlaying)
			{
				_instance.OnSingletonDestroy();
				Object.Destroy(obj);
			}
			else
			{
				Object.DestroyImmediate(obj);
			}
		}
		_instance = null;
		_shutdown = true;
	}

	private void OnApplicationQuit()
	{
		_shutdown = true;
	}

	protected virtual void Awake()
	{
		_instance = (T)this;
		if (Application.isPlaying && base.gameObject.transform.parent == null)
		{
			Object.DontDestroyOnLoad(base.gameObject);
		}
	}

	protected virtual void OnInit()
	{
	}

	protected virtual void OnReset()
	{
	}

	protected virtual void OnSingletonDestroy()
	{
	}

	private void Update()
	{
		OnUpdate(Time.deltaTime);
	}

	private void FixedUpdate()
	{
		OnFixedUpdate(Time.fixedDeltaTime);
	}

	private void LateUpdate()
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

	public static bool IsSingletonActive()
	{
		return _instance != null;
	}
}
