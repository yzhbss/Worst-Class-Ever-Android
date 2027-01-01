using System;

public class SingletonT<T> : IDisposable where T : SingletonT<T>, new()
{
	private static T _instance;

	public static T Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = new T();
				_instance.OnInit();
			}
			return _instance;
		}
	}

	public static void Init()
	{
		if (_instance == null)
		{
			_instance = new T();
			_instance.OnInit();
		}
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
			_instance.OnDestroy();
			_instance.Dispose();
		}
		_instance = null;
	}

	protected virtual void OnInit()
	{
	}

	protected virtual void OnReset()
	{
	}

	protected virtual void OnDestroy()
	{
	}

	public virtual void Dispose()
	{
	}
}
