using System;

public struct ClassroomPhaseClock
{
	public uint sequence;

	public uint revision;

	public uint seekSequence;

	public double anchorTime;

	public double elapsedAtAnchor;

	public float duration;

	public bool paused;

	public double ElapsedAt(double now)
	{
		return elapsedAtAnchor + (paused ? 0.0 : Math.Max(0.0, now - anchorTime));
	}

	public float RemainingAt(double now)
	{
		return (float)Math.Max(0.0, (double)duration - ElapsedAt(now));
	}

	public bool IsNewerThan(ClassroomPhaseClock previous)
	{
		if (sequence <= previous.sequence)
		{
			if (sequence != 0 && sequence == previous.sequence)
			{
				return revision > previous.revision;
			}
			return false;
		}
		return true;
	}
}
