using System;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class StudentNPCBehaviorDefinition
{
	public StudentNPCLookConveyorItemBehavior.Configuration conveyorLook = new StudentNPCLookConveyorItemBehavior.Configuration();

	[SerializeField]
	private StudentNPCBehaviorType behaviorType;

	[Tooltip("自动按行为类型区分座位；通用行为可额外限制座位。书、笔、抽屉行为只用于普通椅，电脑动作只用于电脑椅。")]
	[SerializeField]
	private StudentNPCBehaviorChairType chairType;

	[SerializeField]
	[Min(0f)]
	private float weight = 1f;

	[FormerlySerializedAs("minDuration")]
	[SerializeField]
	[Min(0f)]
	private float durationMin = 3f;

	[FormerlySerializedAs("maxDuration")]
	[SerializeField]
	[Min(0f)]
	private float durationMax = 6f;

	[SerializeField]
	private Vector2 busToiletPickInterval = new Vector2(30f, 45f);

	[SerializeField]
	private bool interruptible = true;

	[SerializeField]
	private StudentNPCLookBlackBoardBehavior.Configuration lookBlackBoard = new StudentNPCLookBlackBoardBehavior.Configuration();

	[SerializeField]
	private StudentNPCLookTeacherBehavior.Configuration lookTeacher = new StudentNPCLookTeacherBehavior.Configuration();

	[SerializeField]
	private StudentNPCReadBookBehavior.Configuration readBook = new StudentNPCReadBookBehavior.Configuration();

	[SerializeField]
	private StudentNPCWriteBehavior.Configuration write = new StudentNPCWriteBehavior.Configuration();

	[SerializeField]
	private StudentNPCTurnBookPageBehavior.Configuration turnBookPage = new StudentNPCTurnBookPageBehavior.Configuration();

	[SerializeField]
	private StudentNPCLookAroundBehavior.Configuration lookAround = new StudentNPCLookAroundBehavior.Configuration();

	[SerializeField]
	private StudentNPCExamPaperBehavior.Configuration examPaper = new StudentNPCExamPaperBehavior.Configuration();

	public StudentNPCBehaviorType BehaviorType => behaviorType;

	public float Weight => weight;

	public bool Interruptible => interruptible;

	public StudentNPCLookBlackBoardBehavior.Configuration LookBlackBoard => lookBlackBoard;

	public StudentNPCLookTeacherBehavior.Configuration LookTeacher => lookTeacher;

	public StudentNPCReadBookBehavior.Configuration ReadBook => readBook;

	public StudentNPCWriteBehavior.Configuration Write => write;

	public StudentNPCExamPaperBehavior.Configuration ExamPaper => examPaper;

	public StudentNPCTurnBookPageBehavior.Configuration TurnBookPage => turnBookPage;

	public StudentNPCLookAroundBehavior.Configuration LookAround => lookAround;

	public bool IsSelectable => weight > 0f;

	internal static StudentNPCBehaviorDefinition CreateLightControlledSleep()
	{
		return new StudentNPCBehaviorDefinition
		{
			behaviorType = StudentNPCBehaviorType.BedSleep
		};
	}

	public static StudentNPCBehaviorChairType GetRequiredChairType(StudentNPCBehaviorType type)
	{
		switch (type)
		{
		case StudentNPCBehaviorType.BedSleep:
			return StudentNPCBehaviorChairType.Bed;
		case StudentNPCBehaviorType.ReadBook:
		case StudentNPCBehaviorType.Write:
		case StudentNPCBehaviorType.TurnBookPage:
		case StudentNPCBehaviorType.PenSpinning:
		case StudentNPCBehaviorType.CheckDrawer:
		case StudentNPCBehaviorType.ExamPaper:
		case StudentNPCBehaviorType.GoToBusToilet:
		case StudentNPCBehaviorType.Sketch:
		case StudentNPCBehaviorType.InspectSketch:
			return StudentNPCBehaviorChairType.NormalChair;
		case StudentNPCBehaviorType.ComputerIdle2:
		case StudentNPCBehaviorType.ComputerIdle3:
		case StudentNPCBehaviorType.ComputerIdle4:
			return StudentNPCBehaviorChairType.ComputerChair;
		default:
			return StudentNPCBehaviorChairType.Any;
		}
	}

	public bool IsAvailableForChair(StudentNPCBehaviorChairType currentChairType)
	{
		if (currentChairType == StudentNPCBehaviorChairType.Bed)
		{
			StudentNPCBehaviorType studentNPCBehaviorType = behaviorType;
			if (studentNPCBehaviorType == StudentNPCBehaviorType.Idle || studentNPCBehaviorType == StudentNPCBehaviorType.LookAround || studentNPCBehaviorType == StudentNPCBehaviorType.LookTeacher || studentNPCBehaviorType == StudentNPCBehaviorType.CheckDrawer || studentNPCBehaviorType == StudentNPCBehaviorType.BedSleep)
			{
				StudentNPCBehaviorChairType studentNPCBehaviorChairType = chairType;
				return studentNPCBehaviorChairType == StudentNPCBehaviorChairType.Auto || studentNPCBehaviorChairType == StudentNPCBehaviorChairType.Any || studentNPCBehaviorChairType == StudentNPCBehaviorChairType.Bed;
			}
			return false;
		}
		if (behaviorType == StudentNPCBehaviorType.BedSleep)
		{
			return false;
		}
		if (currentChairType != StudentNPCBehaviorChairType.NormalChair && currentChairType != StudentNPCBehaviorChairType.ComputerChair && currentChairType != StudentNPCBehaviorChairType.Toilet)
		{
			return false;
		}
		StudentNPCBehaviorChairType requiredChairType = GetRequiredChairType(behaviorType);
		if (currentChairType == StudentNPCBehaviorChairType.Toilet)
		{
			StudentNPCBehaviorType studentNPCBehaviorType = behaviorType;
			if (studentNPCBehaviorType == StudentNPCBehaviorType.Idle || studentNPCBehaviorType == StudentNPCBehaviorType.LookAround || studentNPCBehaviorType == StudentNPCBehaviorType.LookTeacher || studentNPCBehaviorType == StudentNPCBehaviorType.CheckDrawer)
			{
				StudentNPCBehaviorChairType studentNPCBehaviorChairType = chairType;
				return studentNPCBehaviorChairType == StudentNPCBehaviorChairType.Auto || studentNPCBehaviorChairType == StudentNPCBehaviorChairType.Any || studentNPCBehaviorChairType == StudentNPCBehaviorChairType.Toilet;
			}
			return false;
		}
		if (requiredChairType != StudentNPCBehaviorChairType.Any && requiredChairType != currentChairType)
		{
			return false;
		}
		if (chairType != StudentNPCBehaviorChairType.Auto && chairType != StudentNPCBehaviorChairType.Any)
		{
			return chairType == currentChairType;
		}
		return true;
	}

	public float GetRandomDuration()
	{
		return UnityEngine.Random.Range(Mathf.Min(durationMin, durationMax), Mathf.Max(durationMin, durationMax));
	}

	internal float GetRandomBusToiletPickInterval()
	{
		return StudentNPCBehaviorRandom.Range(Mathf.Max(1f, busToiletPickInterval.x), Mathf.Max(1f, busToiletPickInterval.y));
	}
}
