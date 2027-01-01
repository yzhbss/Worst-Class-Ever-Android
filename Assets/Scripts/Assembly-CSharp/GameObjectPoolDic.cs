using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameObjectPoolDic<T> where T : MonoBehaviour, IRecycle
{
	public Dictionary<string, GameObjectPool<T>> _dic;

	public GameObjectPoolDic()
	{
		_dic = new Dictionary<string, GameObjectPool<T>>();
	}

	public T Get(string path)
	{
		if (!_dic.TryGetValue(path, out var value))
		{
			return null;
		}
		T val = value.Get();
		MoveToActiveScene(val);
		return val;
	}

	public void Push(string path, T v)
	{
		if (!_dic.TryGetValue(path, out var value))
		{
			value = new GameObjectPool<T>();
			value.Init(500);
			_dic.Add(path, value);
		}
		value.Push(v);
	}

	public void Dispose()
	{
		foreach (GameObjectPool<T> value in _dic.Values)
		{
			value.Dispose();
		}
		_dic = null;
	}

	private static void MoveToActiveScene(T instance)
	{
		if (!(instance == null))
		{
			instance.transform.SetParent(null);
			Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
			if (activeScene.IsValid())
			{
				UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance.gameObject, activeScene);
			}
		}
	}
}
