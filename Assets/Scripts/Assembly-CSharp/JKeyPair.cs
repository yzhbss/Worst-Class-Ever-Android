using System;

[Serializable]
public class JKeyPair : IDisposable, IRecycle
{
	public int Key;

	public int Value;

	public void Init(int key, int value)
	{
		Key = key;
		Value = value;
	}

	public void Dispose()
	{
	}

	public void Recycle()
	{
		Key = 0;
		Value = 0;
	}
}
