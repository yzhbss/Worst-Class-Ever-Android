using System;

[Serializable]
public class JKeyPairT<T1, T2>
{
	public T1 Key;

	public T2 Value;

	public JKeyPairT()
	{
	}

	public JKeyPairT(T1 key, T2 value)
	{
		Key = key;
		Value = value;
	}

	public void Init(T1 key, T2 value)
	{
		Key = key;
		Value = value;
	}

	public JKeyPairT<T1, T2> DeepCopy()
	{
		return new JKeyPairT<T1, T2>
		{
			Key = Key,
			Value = Value
		};
	}
}
