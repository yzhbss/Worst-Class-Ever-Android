using UnityEngine;

public abstract class StudentNPCBehaviorBase : IStudentNPCBehavior
{
	protected struct HeadMouseStroke
	{
		private Quaternion endRotation;

		private float speed;

		private float releaseAfter;

		private float pauseRemaining;

		private bool turning;

		private Quaternion startRotation;

		private float minimumTravel;

		public bool Active
		{
			get
			{
				if (!turning)
				{
					return pauseRemaining > 0f;
				}
				return true;
			}
		}

		public bool TryBegin(StudentNPCComponent npc, Vector3 point, float turnSpeed, float maxAngle, bool correction, bool pauseAfterTurn = true, float minimumTravelBeforeRelease = 0f, Vector2? axisLimits = null)
		{
			if (turnSpeed <= 0f || !npc.TryGetHeadLookOffset(point, out var offset))
			{
				return false;
			}
			Quaternion currentHeadRotation = npc.CurrentHeadRotation;
			Quaternion headAimRotation = npc.GetHeadAimRotation(npc.DefaultHeadLocalEulerAngles + offset, maxAngle, axisLimits);
			float num = Quaternion.Angle(currentHeadRotation, headAimRotation);
			if (num < (correction ? Random.Range(6f, 13f) : 2f))
			{
				return false;
			}
			float a = (correction ? Random.Range(0.4f, 0.85f) : Random.Range(0.52f, 1.08f));
			float num2 = (correction ? Random.Range(12f, 26f) : Random.Range(30f, 65f));
			endRotation = npc.GetHeadAimRotation(Quaternion.SlerpUnclamped(currentHeadRotation, headAimRotation, Mathf.Min(a, num2 / num)).eulerAngles, maxAngle, axisLimits);
			startRotation = currentHeadRotation;
			minimumTravel = Mathf.Min(minimumTravelBeforeRelease, Quaternion.Angle(currentHeadRotation, endRotation));
			speed = turnSpeed;
			releaseAfter = ((!correction && Random.value < 0.22f) ? Random.Range(0.14f, 0.38f) : float.PositiveInfinity);
			pauseRemaining = ((!pauseAfterTurn) ? 0f : (correction ? Random.Range(0.2f, 0.65f) : Random.Range(0.25f, 1.2f)));
			turning = true;
			return true;
		}

		public void Update(StudentNPCComponent npc, float deltaTime)
		{
			if (turning)
			{
				releaseAfter -= deltaTime;
				bool flag = npc.MoveHeadTowards(endRotation, speed, deltaTime);
				turning = !flag && (releaseAfter > 0f || Quaternion.Angle(startRotation, npc.CurrentHeadRotation) < minimumTravel);
			}
			else
			{
				pauseRemaining -= deltaTime;
			}
		}
	}

	protected StudentNPCBehaviorContext Context { get; private set; }

	public abstract StudentNPCBehaviorType BehaviorType { get; }

	public StudentNPCBehaviorDefinition Definition => Context?.Definition;

	public virtual void Start(StudentNPCBehaviorContext context)
	{
		Context = context;
	}

	public virtual void Update(float deltaTime)
	{
	}

	public virtual void Stop(bool interrupted)
	{
		Context?.RestoreAnimationSpeed();
		Context?.RequestHeadReset(GetHeadResetSpeed());
		Context = null;
	}

	protected virtual float GetHeadResetSpeed()
	{
		return 180f;
	}

	protected void SetHeadLocalEulerAngles(Vector3 eulerAngles)
	{
		Context?.SetHeadLocalEulerAngles(eulerAngles);
	}

	protected void MoveHeadToLocalEulerAngles(Vector3 targetEulerAngles, float speed, float deltaTime)
	{
		Context?.MoveHeadToLocalEulerAngles(targetEulerAngles, speed, deltaTime);
	}

	protected bool RotateHeadTowards(Vector3 targetPosition, float speed, float maxAngle, float deltaTime)
	{
		if (Context != null)
		{
			return Context.RotateHeadTowards(targetPosition, speed, maxAngle, deltaTime);
		}
		return false;
	}

	protected static float SampleSideLookHold()
	{
		return Random.Range(3f, 6f);
	}
}
