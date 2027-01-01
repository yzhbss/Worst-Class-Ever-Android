using UnityEngine;

public class StudentComputerControlComponent : UnitComponent
{
	public ComputerStationComponent currentComputer;

	public InputComponent inputComp;

	private Unit cachedSeat;

	private ulong cachedSeatUID;

	private int chairIndexVersion;

	private float _nextMoveTime;

	private int _computerEnteredFrame = -1;

	private int _computerAnimationIndex = -1;

	private float _computerAnimationTimeRemaining;

	private static readonly string[] ComputerAnimationParameters = new string[3] { "ComputerIdle2", "ComputerIdle3", "ComputerIdle4" };

	public override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		base.OnUpdate(iDt);
		if (base.IsActive && base.owner != null && base.owner.isLocalPlayer)
		{
			bool num = TryRefreshComputer(immediate: false);
			if (num)
			{
				UpdateComputerAnimation(iDt);
			}
			if (!num || !MonoSingletonT<InputManager>.Instance.CanUseItemInput)
			{
				currentComputer?.tetris?.SetSoftDrop(enabled: false);
				currentComputer?.breakout?.ClearInput();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (PortDllVm.HasHookMethod("OnDisBindObj")) PortDllVm.PrefixByMethod("OnDisBindObj", this, new object[] { obj });
		ClearComputerState();
		base.OnDisBindObj(obj);
	
		if (PortDllVm.HasHookMethod("OnDisBindObj")) PortDllVm.PostfixByMethod("OnDisBindObj", this, new object[] { obj }, null);}

	public override void OnResetData()
	{
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PrefixByMethod("OnResetData", this, null);
		ClearComputerState();
		_nextMoveTime = 0f;
		base.OnResetData();
	
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PostfixByMethod("OnResetData", this, null, null);}

	public override void OnActive()
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, null);
		base.OnActive();
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
			MsgCenter.Register<eCmdType, float>(150, GetAxisInput);
		}
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, null, null);}

	public override void OnPassive()
	{
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PrefixByMethod("OnPassive", this, null);
		MsgCenter.UnRegister(100, this);
		MsgCenter.UnRegister(150, this);
		ClearComputerState();
		base.OnPassive();
	
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PostfixByMethod("OnPassive", this, null, null);}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (PortDllVm.HasHookMethod("GetCmdInput")) PortDllVm.PrefixByMethod("GetCmdInput", this, new object[] { cmdType, clickType, holdTime });
		if (!TryRefreshComputer())
		{
			return;
		}
		if (cmdType == eCmdType.Jump && clickType == eClickType.Release && !MonoSingletonT<InputManager>.Instance.JumpStartedOnGamepad)
		{
			ClearComputerState();
		}
		else
		{
			if (clickType != eClickType.Down)
			{
				return;
			}
			switch (cmdType)
			{
			case eCmdType.Interect1:
			{
				if (_computerEnteredFrame == Time.frameCount)
				{
					return;
				}
				TargetComponent component = base.owner.GetComponent<TargetComponent>();
				if (component != null && component.HasItemInteractionTarget)
				{
					return;
				}
				if (currentComputer.IsGoldMinerForeground)
				{
					currentComputer.goldMiner?.Interact();
				}
				else if (currentComputer.IsBreakoutForeground)
				{
					currentComputer.breakout?.Launch();
				}
				else if (currentComputer.IsTetrisForeground)
				{
					TetrisComponent tetris = currentComputer.tetris;
					if (tetris != null && tetris.game.IsDead)
					{
						currentComputer.tetris.StartOrResume();
					}
					else
					{
						currentComputer.tetris?.RotateClockwise();
					}
				}
				else
				{
					currentComputer.OpenSelectedApp();
				}
				break;
			}
			case eCmdType.ThrowItem:
				currentComputer.tetris?.SetSoftDrop(enabled: false);
				currentComputer.breakout?.ClearInput();
				currentComputer.ShowDesktop();
				break;
			}
			UpdateComputerAnimation(0f);
		}
	
		if (PortDllVm.HasHookMethod("GetCmdInput")) PortDllVm.PostfixByMethod("GetCmdInput", this, new object[] { cmdType, clickType, holdTime }, null);}

	private void GetAxisInput(eCmdType cmdType, float value)
	{
		if (PortDllVm.HasHookMethod("GetAxisInput")) PortDllVm.PrefixByMethod("GetAxisInput", this, new object[] { cmdType, value });
		if (cmdType == eCmdType.MoveBack && value <= 0.5f)
		{
			currentComputer?.tetris?.SetSoftDrop(enabled: false);
		}
		if (!TryRefreshComputer(value != 0f))
		{
			currentComputer?.breakout?.ClearInput();
		}
		else
		{
			if (currentComputer.IsGoldMinerForeground)
			{
				return;
			}
			if (currentComputer.IsBreakoutForeground)
			{
				if (cmdType == eCmdType.MoveLeft || cmdType == eCmdType.MoveRight)
				{
					currentComputer.breakout?.SetMoveInput(cmdType == eCmdType.MoveLeft, value);
				}
			}
			else
			{
				if (value <= 0.5f)
				{
					return;
				}
				if (currentComputer.IsTetrisForeground && cmdType == eCmdType.MoveBack)
				{
					currentComputer.tetris?.SetSoftDrop(enabled: true);
				}
				else
				{
					if (Time.unscaledTime < _nextMoveTime)
					{
						return;
					}
					int num;
					int num2;
					switch (cmdType)
					{
					default:
						return;
					case eCmdType.MoveForward:
						num = -1;
						num2 = 0;
						break;
					case eCmdType.MoveBack:
						num = 1;
						num2 = 0;
						break;
					case eCmdType.MoveRight:
						num = 0;
						num2 = 1;
						break;
					case eCmdType.MoveLeft:
						num = 0;
						num2 = -1;
						break;
					}
					_nextMoveTime = Time.unscaledTime + 0.15f;
					if (currentComputer.IsSnakeForeground)
					{
						currentComputer.snake?.ChangeDirection(num2, -num);
					}
					else if (currentComputer.IsTetrisForeground)
					{
						if (num2 != 0)
						{
							currentComputer.tetris?.Move(num2);
						}
						else if (num < 0)
						{
							currentComputer.tetris?.RotateClockwise();
						}
					}
					else
					{
						currentComputer.MoveDesktopSelection(num, num2);
					}
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("GetAxisInput")) PortDllVm.PostfixByMethod("GetAxisInput", this, new object[] { cmdType, value }, null);}

	private bool TryRefreshComputer(bool immediate = true)
	{
		if (PortDllVm.HasHookMethod("TryRefreshComputer")) PortDllVm.PrefixByMethod("TryRefreshComputer", this, new object[] { immediate });
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (instance != null && instance.curState == EClassroomState.Prepare)
		{
			StopComputerAnimation();
			return false;
		}
		if (base.owner == null || !base.owner.isLocalPlayer || base.owner.CurState() != 100)
		{
			ClearComputerState();
			return false;
		}
		if (base.owner.IsStun)
		{
			StopComputerAnimation();
			return false;
		}
		Unit currentSitUnit = base.owner.currentSitUnit;
		ClassroomComputerManager instance2 = MonoSingletonT<ClassroomComputerManager>.Instance;
		ComputerStationComponent computerStationComponent = ((currentComputer != null && instance2 != null && currentSitUnit != null && currentSitUnit == cachedSeat && currentSitUnit.UID == cachedSeatUID && chairIndexVersion == instance2.ChairIndexVersion) ? currentComputer : instance2?.FindByChair(currentSitUnit?.GetComponent<ChairComponent>(), immediate));
		if (computerStationComponent == null)
		{
			ClearComputerState();
			return false;
		}
		if (currentComputer != computerStationComponent)
		{
			ClearComputerState();
			currentComputer = computerStationComponent;
			_computerEnteredFrame = Time.frameCount;
			currentComputer.SetSeatedPlayer(base.owner.UID);
			currentComputer.SetLocalRealtime(enabled: true);
		}
		else if (computerStationComponent.computerManager?.activeComputer != computerStationComponent)
		{
			currentComputer.SetLocalRealtime(enabled: true);
		}
		cachedSeat = currentSitUnit;
		cachedSeatUID = currentSitUnit.UID;
		chairIndexVersion = instance2.ChairIndexVersion;
		return true;
	}

	private void ClearComputerState()
	{
		if (PortDllVm.HasHookMethod("ClearComputerState")) PortDllVm.PrefixByMethod("ClearComputerState", this, null);
		cachedSeat = null;
		_computerEnteredFrame = -1;
		StopComputerAnimation();
		currentComputer?.tetris?.SetSoftDrop(enabled: false);
		currentComputer?.breakout?.ClearInput();
		if (currentComputer != null)
		{
			currentComputer.ShowDesktop();
			currentComputer.SetSeatedPlayer(0uL);
			currentComputer.SetLocalRealtime(enabled: false);
			currentComputer = null;
		}
	
		if (PortDllVm.HasHookMethod("ClearComputerState")) PortDllVm.PostfixByMethod("ClearComputerState", this, null, null);}

	private void UpdateComputerAnimation(float deltaTime)
	{
		if (PortDllVm.HasHookMethod("UpdateComputerAnimation")) PortDllVm.PrefixByMethod("UpdateComputerAnimation", this, new object[] { deltaTime });
		if (base.owner == null || !base.owner.isLocalPlayer || currentComputer?.data == null || currentComputer.data.ForegroundAppID <= 0)
		{
			StopComputerAnimation();
			return;
		}
		AnimationComponent component = base.owner.GetComponent<AnimationComponent>();
		if (!(component?.animator == null))
		{
			_computerAnimationTimeRemaining -= deltaTime;
			if (_computerAnimationIndex < 0 || !(_computerAnimationTimeRemaining > 0f))
			{
				int computerAnimationIndex = _computerAnimationIndex;
				StopComputerAnimation();
				int num = ((computerAnimationIndex < 0) ? Random.Range(0, ComputerAnimationParameters.Length) : ((computerAnimationIndex + Random.Range(1, ComputerAnimationParameters.Length)) % ComputerAnimationParameters.Length));
				component.PlayAnimSync(ComputerAnimationParameters[num], ESyncAnimType.Bool, true.ToString());
				_computerAnimationIndex = num;
				_computerAnimationTimeRemaining = Random.Range(3f, 12f);
			}
		}
	
		if (PortDllVm.HasHookMethod("UpdateComputerAnimation")) PortDllVm.PostfixByMethod("UpdateComputerAnimation", this, new object[] { deltaTime }, null);}

	private void StopComputerAnimation()
	{
		if (PortDllVm.HasHookMethod("StopComputerAnimation")) PortDllVm.PrefixByMethod("StopComputerAnimation", this, null);
		if (_computerAnimationIndex >= 0 && base.owner != null && base.owner.isLocalPlayer)
		{
			base.owner.GetComponent<AnimationComponent>()?.PlayAnimSync(ComputerAnimationParameters[_computerAnimationIndex], ESyncAnimType.Bool, false.ToString());
		}
		_computerAnimationIndex = -1;
		_computerAnimationTimeRemaining = 0f;
	
		if (PortDllVm.HasHookMethod("StopComputerAnimation")) PortDllVm.PostfixByMethod("StopComputerAnimation", this, null, null);}

	public override void OnRecycle()
	{
		if (PortDllVm.HasHookMethod("OnRecycle")) PortDllVm.PrefixByMethod("OnRecycle", this, null);
		ClearComputerState();
		inputComp = null;
		_nextMoveTime = 0f;
		base.owner = null;
		base.OnRecycle();
	
		if (PortDllVm.HasHookMethod("OnRecycle")) PortDllVm.PostfixByMethod("OnRecycle", this, null, null);}
}
