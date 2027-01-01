using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

[CreateAssetMenu(fileName = "StudentNPCBehaviorPool", menuName = "School/Student NPC Behavior Pool")]
public class StudentNPCBehaviorPool : ScriptableObject
{
	[Serializable]
	public class CleaningSettings
	{
		[InspectorName("每次行为的活动半径（米）")]
		[Min(0f)]
		public float actionRadius = 5f;

		[InspectorName("去有垃圾的地方清扫权重")]
		[Min(0f)]
		public float litterWeight = 4f;

		[InspectorName("去任意地方清扫权重")]
		[Min(0f)]
		public float sweepWeight = 2f;

		[InspectorName("去任意地方发呆权重")]
		[Min(0f)]
		public float idleWeight = 2f;

		[InspectorName("归还扫帚权重")]
		[Min(0f)]
		public float returnWeight = 1f;

		[InspectorName("归还扫帚前等待（秒）")]
		public Vector2 returnDelay = new Vector2(0.3f, 1f);

		[InspectorName("关闭抽屉权重")]
		[Min(0f)]
		public float drawerWeight = 2f;

		[InspectorName("检查抽屉权重")]
		[Min(0f)]
		public float inspectDrawerWeight = 2f;

		[InspectorName("距全开抽屉前缘的交互距离（米）")]
		[Min(0f)]
		public float drawerInteractionDistance = 0.3f;

		[InspectorName("抽屉与 NPC 身体的预留间隙（米）")]
		[Min(0f)]
		public float drawerBodyMargin = 0.05f;

		[InspectorName("检查抽屉时长（秒）")]
		public Vector2 inspectDrawerDuration = new Vector2(1f, 3f);

		[InspectorName("行为间隔（秒）")]
		public Vector2 interval = new Vector2(1f, 3f);

		[InspectorName("单轮清扫时长（秒）")]
		public Vector2 sweepDuration = new Vector2(4f, 8f);

		[InspectorName("发呆时长（秒）")]
		public Vector2 idleDuration = new Vector2(2f, 5f);
	}

	[Serializable]
	private sealed class RadioExerciseSettings
	{
		[Range(0f, 1f)]
		[Tooltip("每名 NPC 每轮在正负该秒数之间取一个动作起播偏移，换节时沿用，设为 0 可关闭。")]
		public float startOffsetSeconds = 1f;

		[Range(0f, 1f)]
		[Tooltip("以白标为圆心，入列和做操换位时均在此半径内随机选点。")]
		public float positionRadius = 1f;

		[Range(0f, 100f)]
		[Tooltip("入列时相对白标朝向的单侧最大偏角。")]
		public float facingJitterDegrees = 100f;

		[Range(0.1f, 5f)]
		[Tooltip("归队途中每隔多少秒检查目标白标是否被占用。学生站好后保持当前白标。")]
		public float occupancyCheckInterval = 0.5f;

		[Range(0.1f, 1f)]
		[Tooltip("以白标中心为圆心，在此水平距离内判定占用。仍在归队途中的学生会寻找其他空位。")]
		public float occupancyRadius = 0.45f;
	}

	[InspectorName("大扫除教室")]
	public CleaningSettings cleaning = new CleaningSettings();

	[Tooltip("宿舍模式：开课后寻找床位，床上行为使用此池。原教室资产保持关闭。")]
	[SerializeField]
	private bool dormitory;

	[Header("体育课活动")]
	[SerializeField]
	[Min(0f)]
	private float playgroundWanderWeight = 1f;

	internal const float DefaultWanderArrivalTurnChance = 0.3f;

	[SerializeField]
	[Range(0f, 1f)]
	private float wanderArrivalTurnChance = 0.3f;

	internal static readonly Vector2 DefaultWanderArrivalTurnDelay = new Vector2(0f, 1f);

	[SerializeField]
	private Vector2 wanderArrivalTurnDelay = DefaultWanderArrivalTurnDelay;

	internal static readonly Vector2 DefaultWanderArrivalTurnDuration = new Vector2(0.1f, 0.5f);

	[SerializeField]
	private Vector2 wanderArrivalTurnDuration = DefaultWanderArrivalTurnDuration;

	[SerializeField]
	[Min(0f)]
	private float playgroundExerciseWeight = 1f;

	[Tooltip("X 为最短时长，Y 为最长时长。")]
	[SerializeField]
	private Vector2 playgroundExerciseDuration = new Vector2(8f, 15f);

	[SerializeField]
	[Min(0f)]
	private float playgroundRunWeight = 1f;

	[SerializeField]
	private Vector2 playgroundRunDuration = new Vector2(15f, 30f);

	public const float DefaultRadioExerciseStartOffsetSeconds = 1f;

	public const float DefaultRadioExercisePositionRadius = 1f;

	public const float DefaultRadioExerciseFacingJitterDegrees = 100f;

	public const float DefaultRadioExerciseOccupancyCheckInterval = 0.5f;

	public const float DefaultRadioExerciseOccupancyRadius = 0.45f;

	private const float MinRadioExerciseOccupancyCheckInterval = 0.1f;

	private const float MaxRadioExerciseOccupancyCheckInterval = 5f;

	private const float MinRadioExerciseOccupancyRadius = 0.1f;

	private const float MaxRadioExerciseOccupancyRadius = 1f;

	[SerializeField]
	private RadioExerciseSettings radioExercise = new RadioExerciseSettings();

	[SerializeField]
	[Min(0f)]
	private float initialDelayMin;

	[SerializeField]
	[Min(0f)]
	private float initialDelayMax = 5f;

	[SerializeField]
	[Min(0f)]
	private float repeatDelayMin = 1f;

	[SerializeField]
	[Min(0f)]
	private float repeatDelayMax = 3f;

	[Tooltip("允许同一行为连续触发：开启后，上一次行为也按权重参与下一轮抽取。关闭时优先选择其他行为，仅剩一个可选行为时仍允许重复。")]
	[SerializeField]
	private bool allowConsecutiveBehavior;

	[Header("看老师行为")]
	[Tooltip("NPC 与老师的距离小于等于该值时，提高“看老师”行为的抽取权重。")]
	[SerializeField]
	[Min(0f)]
	private float teacherAttentionDistance = 5f;

	[Tooltip("NPC 位于老师附近时，“看老师”行为的权重倍率。")]
	[SerializeField]
	[Min(0f)]
	private float lookTeacherWeightMultiplier = 10f;

	[SerializeField]
	private List<StudentNPCBehaviorDefinition> behaviors = new List<StudentNPCBehaviorDefinition>();

	public bool IsDormitory => dormitory;

	public float WanderArrivalTurnChance => wanderArrivalTurnChance;

	public Vector2 WanderArrivalTurnDelay => wanderArrivalTurnDelay;

	public Vector2 WanderArrivalTurnDuration => wanderArrivalTurnDuration;

	public float PlaygroundRunWeight => Mathf.Max(0f, playgroundRunWeight);

	public float PlaygroundWanderWeight => Mathf.Max(0f, playgroundWanderWeight);

	public float PlaygroundExerciseWeight => Mathf.Max(0f, playgroundExerciseWeight);

	public float RadioExerciseStartOffsetSeconds => Mathf.Clamp(radioExercise?.startOffsetSeconds ?? 1f, 0f, 1f);

	public float RadioExercisePositionRadius => Mathf.Clamp(radioExercise?.positionRadius ?? 1f, 0f, 1f);

	public float RadioExerciseFacingJitterDegrees => Mathf.Clamp(radioExercise?.facingJitterDegrees ?? 100f, 0f, 100f);

	public float RadioExerciseOccupancyCheckInterval => Mathf.Clamp(radioExercise?.occupancyCheckInterval ?? 0.5f, 0.1f, 5f);

	public float RadioExerciseOccupancyRadius => Mathf.Clamp(radioExercise?.occupancyRadius ?? 0.45f, 0.1f, 1f);

	public IReadOnlyList<StudentNPCBehaviorDefinition> Behaviors => behaviors;

	public float GetPlaygroundRunDuration()
	{
		return Mathf.Max(0.1f, StudentNPCBehaviorRandom.Range(playgroundRunDuration.x, playgroundRunDuration.y));
	}

	public float GetPlaygroundExerciseDuration()
	{
		return Mathf.Max(0.1f, StudentNPCBehaviorRandom.Range(playgroundExerciseDuration.x, playgroundExerciseDuration.y));
	}

	public float GetRandomInitialDelay()
	{
		return GetRandomDelay(initialDelayMin, initialDelayMax);
	}

	public float GetRandomRepeatDelay()
	{
		return GetRandomDelay(repeatDelayMin, repeatDelayMax);
	}

	public virtual StudentNPCBehaviorDefinition GetRandomAvailableBehavior(StudentNPCBehaviorDefinition previousBehavior, StudentNPCComponent requester)
	{
		if (allowConsecutiveBehavior)
		{
			return SelectBehavior(null, requester);
		}
		StudentNPCBehaviorDefinition studentNPCBehaviorDefinition = SelectBehavior(previousBehavior, requester);
		if (studentNPCBehaviorDefinition == null)
		{
			if (previousBehavior == null)
			{
				return null;
			}
			studentNPCBehaviorDefinition = SelectBehavior(null, requester);
		}
		return studentNPCBehaviorDefinition;
	}

	protected StudentNPCBehaviorDefinition SelectBehavior(StudentNPCBehaviorDefinition previousBehavior, StudentNPCComponent requester, Predicate<StudentNPCBehaviorType> include = null)
	{
		ChairComponent chairComponent = requester?.owner?.currentSitUnit?.GetComponent<ChairComponent>();
		bool flag = requester != null && requester.owner?.IsOnBed == true;
		if (chairComponent == null && !flag)
		{
			return null;
		}
		StudentNPCBehaviorChairType currentChairType = (flag ? StudentNPCBehaviorChairType.Bed : ((chairComponent is ToiletComponent) ? StudentNPCBehaviorChairType.Toilet : ((chairComponent is ComputerChairComponent) ? StudentNPCBehaviorChairType.ComputerChair : StudentNPCBehaviorChairType.NormalChair)));
		float teacherMultiplier = 1f;
		List<StudentNPCBehaviorDefinition> value;
		using (CollectionPool<List<StudentNPCBehaviorDefinition>, StudentNPCBehaviorDefinition>.Get(out value))
		{
			float num = 0f;
			for (int i = 0; i < behaviors.Count; i++)
			{
				StudentNPCBehaviorDefinition studentNPCBehaviorDefinition = behaviors[i];
				if (IsAvailable(studentNPCBehaviorDefinition, previousBehavior, currentChairType, requester) && (include == null || include(studentNPCBehaviorDefinition.BehaviorType)))
				{
					if (studentNPCBehaviorDefinition.BehaviorType == StudentNPCBehaviorType.LookTeacher && lookTeacherWeightMultiplier != 1f)
					{
						teacherMultiplier = ((requester.FindNearbyTeacher() != null) ? lookTeacherWeightMultiplier : 1f);
					}
					value.Add(studentNPCBehaviorDefinition);
					num += GetEffectiveWeight(studentNPCBehaviorDefinition, teacherMultiplier);
				}
			}
			if (num <= 0f)
			{
				return null;
			}
			float num2 = UnityEngine.Random.Range(0f, num);
			foreach (StudentNPCBehaviorDefinition item in value)
			{
				num2 -= GetEffectiveWeight(item, teacherMultiplier);
				if (num2 <= 0f)
				{
					return item;
				}
			}
			return null;
		}
	}

	private bool IsAvailable(StudentNPCBehaviorDefinition behavior, StudentNPCBehaviorDefinition previousBehavior, StudentNPCBehaviorChairType currentChairType, StudentNPCComponent requester)
	{
		if (behavior == null || !behavior.IsSelectable || behavior == previousBehavior || behavior.BehaviorType == StudentNPCBehaviorType.GoToBusToilet)
		{
			return false;
		}
		if (behavior.IsAvailableForChair(currentChairType))
		{
			return requester.CanUseBehaviorItems(behavior.BehaviorType);
		}
		return false;
	}

	private static float GetEffectiveWeight(StudentNPCBehaviorDefinition behavior, float teacherMultiplier)
	{
		return behavior.Weight * ((behavior.BehaviorType == StudentNPCBehaviorType.LookTeacher) ? teacherMultiplier : 1f);
	}

	internal Unit FindNearbyTeacher(StudentNPCComponent requester, float maxAngle = 140f)
	{
		if (requester?.owner?.transform == null || MonoSingletonT<UnitManager>.Instance?.unitsDict == null || teacherAttentionDistance <= 0f)
		{
			return null;
		}
		if (requester.UsesDormitoryBehavior)
		{
			return requester.FindVisibleDormitoryTeacher(maxAngle, teacherAttentionDistance);
		}
		Unit result = null;
		float num = teacherAttentionDistance * teacherAttentionDistance;
		foreach (Unit npcTeacher in MonoSingletonT<UnitManager>.Instance.NpcTeachers)
		{
			if (npcTeacher == null || !npcTeacher.IsTeacher || !npcTeacher.isActived || npcTeacher.IsDead || npcTeacher.transform == null)
			{
				continue;
			}
			float sqrMagnitude = (npcTeacher.Position - requester.owner.Position).sqrMagnitude;
			if (!(sqrMagnitude > num))
			{
				Vector3 targetPosition = npcTeacher.GetPartRoot(EUnitPartType.HeadPosition)?.position ?? (npcTeacher.Position + Vector3.up);
				if (requester.IsHeadTargetWithinAngle(targetPosition, maxAngle))
				{
					result = npcTeacher;
					num = sqrMagnitude;
				}
			}
		}
		return result;
	}

	private float GetRandomDelay(float min, float max)
	{
		return UnityEngine.Random.Range(Mathf.Min(min, max), Mathf.Max(min, max));
	}
}
