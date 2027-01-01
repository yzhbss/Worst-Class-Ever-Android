using UnityEngine;

internal static class DebugPerformanceComparison
{
	private static SimulationMode? previousPhysicsMode;

	internal static bool PauseCleaning { get; set; }

	internal static bool PauseWander { get; set; }

	internal static bool PauseEquipment { get; set; }

	internal static bool PauseRun { get; set; }

	internal static bool PauseItemSamples { get; set; }

	internal static bool AnyPaused
	{
		get
		{
			if (!PauseCleaning && !PauseWander && !PauseEquipment && !PauseRun && !PauseItemSamples)
			{
				return PausePhysics;
			}
			return true;
		}
	}

	internal static bool PausePhysics
	{
		get
		{
			return previousPhysicsMode.HasValue;
		}
		set
		{
			if (value != PausePhysics)
			{
				if (value)
				{
					previousPhysicsMode = Physics.simulationMode;
					Physics.simulationMode = SimulationMode.Script;
				}
				else
				{
					Physics.simulationMode = previousPhysicsMode.Value;
					previousPhysicsMode = null;
				}
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	internal static void Reset()
	{
		bool num = (PauseRun = false);
		PauseEquipment = num;
		PauseWander = num;
		PauseCleaning = num;
		PauseItemSamples = false;
		PausePhysics = false;
	}
}
