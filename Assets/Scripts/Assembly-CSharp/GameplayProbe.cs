using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;

internal sealed class GameplayProbe
{
	internal sealed class Group
	{
		private readonly string prefix;

		private readonly Dictionary<Type, GameplayProbe> probes = new Dictionary<Type, GameplayProbe>();

		internal Group(string prefix)
		{
			this.prefix = prefix;
		}

		internal Scope Begin(Type type, LogicObject owner = null)
		{
			if (!probes.TryGetValue(type, out var value))
			{
				value = new GameplayProbe(prefix + type.FullName);
				probes.Add(type, value);
			}
			return value.Auto(owner);
		}
	}

	internal readonly struct Scope : IDisposable
	{
		private readonly GameplayProbe probe;

		private readonly GameplayPerformanceLog session;

		private readonly long start;

		private readonly int unitId;

		private readonly ulong uid;

		private readonly string asset;

		internal Scope(GameplayProbe probe, LogicObject owner, string asset)
		{
			this.probe = probe;
			this.asset = asset;
			session = GameplayPerformanceLog.Active;
			unitId = owner?.ID ?? 0;
			uid = owner?.UID ?? 0;
			start = ((session != null) ? Stopwatch.GetTimestamp() : 0);
		}

		public void Dispose()
		{
			if (probe != null)
			{
				long ticks = ((start != 0L) ? (Stopwatch.GetTimestamp() - start) : 0);
				if (start != 0L && session == GameplayPerformanceLog.Active)
				{
					session.RecordGameplay(probe.Name, ticks, unitId, uid, asset);
				}
			}
		}
	}

	private readonly ProfilerMarker marker;

	internal readonly string Name;

	internal static bool Enabled => GameplayPerformanceLog.Active != null;

	internal GameplayProbe(string name)
	{
		Name = name;
		marker = new ProfilerMarker(name);
	}

	internal Scope Auto(LogicObject owner = null, string asset = null)
	{
		return new Scope(this, owner, asset);
	}
}
