public class OpenLoadingUIJob : SceneJob
{
	public OpenLoadingUIJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		GameRoot.Inst.LoadingUI?.SafeSetActive(active: true);
		mProgress = 1f;
	}

	public override void Finish()
	{
	}

	public override void Update()
	{
	}
}
