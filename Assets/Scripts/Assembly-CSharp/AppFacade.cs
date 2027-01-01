public class AppFacade : SingletonT<AppFacade>
{
	protected override void OnInit()
	{
		base.OnInit();
		MonoSingletonT<UnitManager>.Init();
		MonoSingletonT<TargetManager>.Init();
		MonoSingletonT<GameNotifyManager>.Init();
		MonoSingletonT<ClassroomManager>.Init();
		MonoSingletonT<TimeManager>.Init();
		MonoSingletonT<ClassroomComputerManager>.Init();
		SingletonT<ExpressionDataManager>.Init();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		MonoSingletonT<UnitManager>.Destroy();
		MonoSingletonT<TargetManager>.Destroy();
		MonoSingletonT<GameNotifyManager>.Destroy();
		MonoSingletonT<ClassroomManager>.Destroy();
		MonoSingletonT<TimeManager>.Destroy();
		MonoSingletonT<ClassroomComputerManager>.Destroy();
		SingletonT<ExpressionDataManager>.Destroy();
	}
}
