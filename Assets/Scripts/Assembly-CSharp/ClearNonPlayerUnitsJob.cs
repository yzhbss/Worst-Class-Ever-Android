public class ClearNonPlayerUnitsJob : SceneJob
{
	public ClearNonPlayerUnitsJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		mProgress = 0f;
		if (MonoSingletonT<StudentNPCManager>.IsSingletonActive())
		{
			MonoSingletonT<StudentNPCManager>.Instance.Clear();
		}
		MonoSingletonT<UnitManager>.Instance?.ClearNonPlayerUnits();
		mProgress = 1f;
	}

	public override void Update()
	{
	}

	public override void Finish()
	{
	}
}
