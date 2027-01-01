public class StudentExamComponent : UnitComponent
{
	private PenComponent pen;

	private bool ending;

	public StudentExamState State { get; private set; }

	public ExamPaperComponent Paper { get; private set; }

	public bool Begin(ExamPaperComponent paper)
	{
		if (State != StudentExamState.None || paper == null || !paper.CanBeUsedBy(base.owner))
		{
			return false;
		}
		TableConfig table = paper.Table;
		if (table == null || !table.IsExamDesk)
		{
			return false;
		}
		PenComponent usablePen = SeatInteractionUtility.GetUsablePen(base.owner, table);
		StudentItemUseComponent component = base.owner.GetComponent<StudentItemUseComponent>();
		if (usablePen == null || component == null || !usablePen.CanBeHeldBy(base.owner))
		{
			return false;
		}
		component.HoldItem(usablePen.owner);
		if (component.currentHoldUnit != usablePen.owner)
		{
			return false;
		}
		usablePen.OnItemBeHeld(base.owner);
		if (!usablePen.IsHeldBy(base.owner))
		{
			return false;
		}
		usablePen.owner.GetComponent<StudentItemComponent>().holder = base.owner;
		pen = usablePen;
		Paper = paper;
		State = StudentExamState.Viewing;
		return true;
	}

	public void SetWriting(bool writing)
	{
		if (State == StudentExamState.None || pen == null)
		{
			return;
		}
		StudentExamState studentExamState = ((!writing) ? StudentExamState.Viewing : StudentExamState.Writing);
		if (State != studentExamState)
		{
			if (writing)
			{
				pen.OnItemStartUse(base.owner, EStudentItemUseType.Type1);
				PlaySoundRequest request = new PlaySoundRequest
				{
					AudioName = AudioEvents.sfx_WriteTest_sfx,
					PlaySoundType = EPlaySoundType.OneShoot,
					Position = Paper.owner.Position,
					UserUID = base.owner.UID
				};
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_WriteTest_sfx, request.Position, request);
			}
			else
			{
				pen.OnItemStopUse(base.owner, EStudentItemUseType.Type1);
			}
			State = studentExamState;
		}
	}

	public void End()
	{
		if (!ending && State != StudentExamState.None)
		{
			ending = true;
			ExamPaperComponent paper = Paper;
			SetWriting(writing: false);
			State = StudentExamState.None;
			Paper = null;
			paper?.config?.view?.Exit();
			StudentItemUseComponent studentItemUseComponent = base.owner?.GetComponent<StudentItemUseComponent>();
			if (pen != null)
			{
				pen.EndHolding(base.owner, pen.HoldVersion);
			}
			if (pen != null && studentItemUseComponent?.currentHoldUnit == pen.owner)
			{
				studentItemUseComponent.ClearHandItem(backItem: false, stopUseAction: false);
			}
			pen = null;
			ending = false;
		}
	}

	public override void OnUpdate(float delta)
	{
		if (State != StudentExamState.None && (Paper == null || !Paper.CanBeUsedBy(base.owner) || pen == null || !pen.IsHeldBy(base.owner)))
		{
			End();
		}
	}

	public override void OnPassive()
	{
		End();
		base.OnPassive();
	}

	public override void OnResetData()
	{
		End();
		base.OnResetData();
	}

	public override void OnRecycle()
	{
		End();
		base.OnRecycle();
	}
}
