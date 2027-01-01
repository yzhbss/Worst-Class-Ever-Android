using System;

public sealed class SteamHostRoundTracker
{
	private bool active;

	private SteamRoundContext context;

	public bool IsActive => active;

	public SteamRoundContext Context => context;

	public bool Begin(int classroomFloor, int playerCount, bool? privateRoom, bool isCustom, SteamTelemetryTeacher teacher, bool isLan = false)
	{
		if (active)
		{
			return false;
		}
		context = new SteamRoundContext(Guid.NewGuid(), classroomFloor, playerCount, privateRoom, isCustom, teacher, isLan);
		active = true;
		return true;
	}

	public void Cancel()
	{
		active = false;
	}

	public bool TryFinish(out SteamRoundContext snapshot)
	{
		snapshot = context;
		if (!active)
		{
			return false;
		}
		active = false;
		return true;
	}
}
