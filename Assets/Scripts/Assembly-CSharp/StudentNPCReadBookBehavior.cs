using System;
using UnityEngine;
using UnityEngine.Serialization;

public class StudentNPCReadBookBehavior : StudentNPCBehaviorBase
{
	[Serializable]
	public class Configuration
	{
		[FormerlySerializedAs("headDownAngle")]
		[SerializeField]
		[Range(0f, 90f)]
		private float headDownAngleMin = 25f;

		[SerializeField]
		[Range(0f, 90f)]
		private float headDownAngleMax = 25f;

		[FormerlySerializedAs("headDownSpeed")]
		[SerializeField]
		[Min(0f)]
		private float headDownSpeedMin = 180f;

		[SerializeField]
		[Min(0f)]
		private float headDownSpeedMax = 180f;

		[FormerlySerializedAs("headUpSpeed")]
		[SerializeField]
		[Min(0f)]
		private float headUpSpeedMin = 180f;

		[SerializeField]
		[Min(0f)]
		private float headUpSpeedMax = 180f;

		public float GetRandomHeadDownAngle()
		{
			return StudentNPCBehaviorRandom.Range(headDownAngleMin, headDownAngleMax);
		}

		public float GetRandomHeadDownSpeed()
		{
			return StudentNPCBehaviorRandom.Range(headDownSpeedMin, headDownSpeedMax);
		}

		public float GetRandomHeadUpSpeed()
		{
			return StudentNPCBehaviorRandom.Range(headUpSpeedMin, headUpSpeedMax);
		}
	}

	private Configuration configuration;

	private Unit bookUnit;

	private StudentItemUseComponent itemUse;

	private bool bookPickedUp;

	private float resetSpeed;

	private float releaseBookTimeRemaining;

	private bool releaseBookPending;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.ReadBook;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		configuration = context?.Definition?.ReadBook;
		resetSpeed = configuration?.GetRandomHeadUpSpeed() ?? 180f;
		bookUnit = FindCurrentBook();
		itemUse = context?.Owner?.GetComponent<StudentItemUseComponent>();
		TryPickUpBook();
		releaseBookPending = bookPickedUp && BehaviorType == StudentNPCBehaviorType.ReadBook && UnityEngine.Random.value < 0.2f;
		releaseBookTimeRemaining = (context?.Duration ?? 0f) * 0.5f;
	}

	public override void Update(float deltaTime)
	{
		if (!releaseBookPending || bookUnit == null || !bookUnit.isActived || itemUse == null)
		{
			return;
		}
		StudentNPCBehaviorContext context = base.Context;
		if (context == null || context.Owner?.IsSitting != true)
		{
			return;
		}
		releaseBookTimeRemaining -= deltaTime;
		if (!(releaseBookTimeRemaining > 0f))
		{
			releaseBookPending = false;
			if (itemUse.currentHoldUnit == bookUnit)
			{
				ReleaseBook();
			}
		}
	}

	public override void Stop(bool interrupted)
	{
		if (bookPickedUp && itemUse != null && itemUse.currentHoldUnit == bookUnit)
		{
			if (!interrupted && BehaviorType == StudentNPCBehaviorType.ReadBook && UnityEngine.Random.value < 0.2f)
			{
				ReleaseBook();
			}
			else
			{
				itemUse.ReturnItem();
			}
		}
		bookPickedUp = false;
		releaseBookPending = false;
		releaseBookTimeRemaining = 0f;
		bookUnit = null;
		itemUse = null;
		base.Stop(interrupted);
	}

	protected override float GetHeadResetSpeed()
	{
		return resetSpeed;
	}

	private void ReleaseBook()
	{
		bookUnit.GetComponent<BookComponent>()?.ReleaseStandingBook(base.Context.Owner);
		bookPickedUp = itemUse.currentHoldUnit == bookUnit;
	}

	protected void TurnHeldBookPage()
	{
		if (bookPickedUp && bookUnit != null && itemUse.currentHoldUnit == bookUnit)
		{
			bookUnit.GetComponent<BookComponent>()?.RequestTurnPage(base.Context.Owner);
		}
	}

	private void TryPickUpBook()
	{
		if (bookUnit != null && itemUse != null && base.Context?.Owner != null)
		{
			bookUnit.GetComponent<StudentItemComponent>()?.Interect(eCmdType.Interect1, eClickType.Down, 0f, base.Context.Owner);
			bookPickedUp = itemUse.currentHoldUnit == bookUnit;
		}
	}

	private Unit FindCurrentBook()
	{
		ObjectModel objectModel = (base.Context?.NPC?.TargetChair)?.config?.bookObject;
		if (objectModel == null || MonoSingletonT<UnitManager>.Instance == null)
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(objectModel.UID);
	}
}
