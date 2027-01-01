using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

internal static class EdgegapApiSessionCache
{
	internal sealed class Entry
	{
		internal (string, string, string, string) Key { get; }

		internal string Account => Key.Item4;

		internal string Actor { get; set; }

		internal string Credential { get; set; }

		internal SemaphoreSlim Gate { get; } = new SemaphoreSlim(1, 1);

		internal int References { get; set; }

		internal bool IsCurrent { get; set; } = true;

		internal bool CredentialRejected { get; set; }

		internal string AccessToken { get; set; }

		internal double Deadline { get; set; }

		internal double? ServerOffsetMs { get; set; }

		internal double LifetimeSeconds { get; set; } = 60.0;

		internal double RenewAheadSeconds { get; }

		internal Entry((string, string, string, string) key, double renewAheadSeconds)
		{
			Key = key;
			RenewAheadSeconds = renewAheadSeconds;
		}

		internal void Invalidate(string token)
		{
			if (AccessToken == token)
			{
				AccessToken = null;
				Deadline = 0.0;
			}
		}
	}

	private static readonly object mSync = new object();

	private static readonly Dictionary<(string, string, string, string), Entry> mEntries = new Dictionary<(string, string, string, string), Entry>();

	private static readonly System.Random mRandom = new System.Random();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		lock (mSync)
		{
			foreach (Entry value in mEntries.Values)
			{
				value.IsCurrent = false;
				value.Invalidate(value.AccessToken);
				value.Credential = null;
				value.Actor = null;
			}
			mEntries.Clear();
		}
	}

	internal static Entry Acquire(string origin, string identity, string slot, string actor)
	{
		(string, string, string, string) key = (origin, identity, slot, actor);
		lock (mSync)
		{
			if (!mEntries.TryGetValue(key, out var value))
			{
				value = new Entry(key, 5.0 + mRandom.NextDouble() * 10.0);
				mEntries.Add(key, value);
			}
			value.References++;
			return value;
		}
	}

	internal static void RejectCredential(Entry entry)
	{
		lock (mSync)
		{
			if (mEntries.TryGetValue(entry.Key, out var value) && value == entry)
			{
				mEntries.Remove(entry.Key);
			}
			entry.CredentialRejected = true;
			entry.IsCurrent = false;
			entry.Credential = null;
			entry.AccessToken = null;
			entry.Deadline = 0.0;
		}
	}

	internal static void Release(Entry entry)
	{
		if (entry == null)
		{
			return;
		}
		lock (mSync)
		{
			if (--entry.References == 0)
			{
				if (mEntries.TryGetValue(entry.Key, out var value) && value == entry)
				{
					mEntries.Remove(entry.Key);
				}
				entry.AccessToken = null;
				entry.Credential = null;
				entry.Actor = null;
				entry.IsCurrent = false;
				entry.Deadline = 0.0;
			}
		}
	}
}
