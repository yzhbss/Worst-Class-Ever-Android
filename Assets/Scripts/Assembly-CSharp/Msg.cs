using System;
using System.Collections.Generic;

public class Msg : IDisposable, IRecycle
{
	private readonly struct ListenerEntry
	{
		public Delegate Original { get; }

		public Delegate Safe { get; }

		public ListenerEntry(Delegate original, Delegate safe)
		{
			Original = original;
			Safe = safe;
		}
	}

	private readonly List<ListenerEntry> mListeners = new List<ListenerEntry>();

	private Delegate mHandlers;

	public int Count => mListeners.Count;

	public Delegate Handlers => mHandlers;

	public void Add(Delegate original, Delegate safe)
	{
		if ((object)original == null)
		{
			throw new ArgumentNullException("original");
		}
		if ((object)safe == null)
		{
			throw new ArgumentNullException("safe");
		}
		Delegate obj = Delegate.Combine(safe, mHandlers);
		mListeners.Add(new ListenerEntry(original, safe));
		mHandlers = obj;
	}

	public void Remove(Delegate callback)
	{
		for (int i = 0; i < mListeners.Count; i++)
		{
			if (!(mListeners[i].Original != callback))
			{
				mHandlers = Delegate.Remove(mHandlers, mListeners[i].Safe);
				mListeners.RemoveAt(i);
				break;
			}
		}
	}

	public void RemoveObjFuncs(object target)
	{
		for (int num = mListeners.Count - 1; num >= 0; num--)
		{
			ListenerEntry listenerEntry = mListeners[num];
			if (listenerEntry.Original.Target == target)
			{
				mHandlers = Delegate.Remove(mHandlers, listenerEntry.Safe);
				mListeners.RemoveAt(num);
			}
		}
	}

	public void Recycle()
	{
		mHandlers = null;
		mListeners.Clear();
	}

	public void Dispose()
	{
		Recycle();
	}
}
