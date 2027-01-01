public class TimerNexter : IRecycle
{
	public int frameIdx;

	public object Param { get; private set; }

	public TimeManager.TimerParammHandlerArgs callback { get; private set; }

	public void Init(int frameIdx, TimeManager.TimerParammHandlerArgs callback, object param)
	{
		this.frameIdx = frameIdx;
		this.callback = callback;
		Param = param;
	}

	public void Recycle()
	{
		frameIdx = 0;
		callback = null;
		Param = null;
	}
}
