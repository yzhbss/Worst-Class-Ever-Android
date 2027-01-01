public class StudentComputerExpressionComponent : UnitComponent
{
	private bool playingGame;

	private bool? lastSent;

	public bool IsPlayingGame
	{
		get
		{
			if (playingGame)
			{
				return CanPlayGame;
			}
			return false;
		}
	}

	private bool CanPlayGame
	{
		get
		{
			if (base.IsActive && base.owner != null && base.owner.isActived && base.owner.isPlayer && base.owner.UnitSubType == EUnitSubType.Student && !base.owner.IsDead && !base.owner.IsStun && base.owner.transform != null && base.owner.IsSitting && MonoSingletonT<ClassroomManager>.Instance != null)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	public override void OnActive()
	{
		playingGame = false;
		lastSent = null;
	}

	public override void OnLateUpdate(float iDt)
	{
		if (!base.IsActive || base.owner == null || !base.owner.isLocalPlayer)
		{
			return;
		}
		StudentComputerControlComponent component = base.owner.GetComponent<StudentComputerControlComponent>();
		bool flag = (playingGame = CanPlayGame && component != null && component.currentComputer?.IsGameForeground == true);
		if (lastSent != flag && NetRuntime.IsConnected && MonoSingletonT<RoomManager>.Instance?.CurrentRoom != null)
		{
			lastSent = flag;
			StudentGameStateRequest_C2S studentGameStateRequest_C2S = new StudentGameStateRequest_C2S
			{
				playerUID = base.owner.UID,
				isPlayingGame = flag
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnStudentGameStateRequest(null, studentGameStateRequest_C2S);
			}
			else if (NetRuntime.IsClientOnly)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(studentGameStateRequest_C2S);
			}
		}
	}

	public void ApplyPlayingGameState(bool value)
	{
		playingGame = value;
	}

	public override void OnResetData()
	{
		playingGame = false;
		lastSent = null;
	}

	public override void OnPassive()
	{
		playingGame = false;
		lastSent = null;
	}

	public override void OnRecycle()
	{
		playingGame = false;
		base.owner = null;
	}
}
