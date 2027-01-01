using System;

public class InputData : IRecycle, IDisposable
{
	private float m_longClickTime = 0.3f;

	private float m_recycleTime = 0.2f;

	public eCmdType cmdType { get; private set; }

	public eClickType clickType { get; set; }

	public bool isRelase { get; private set; }

	public float m_timer { get; private set; }

	public InputData()
	{
	}

	public InputData(eCmdType input)
	{
		Init(input);
	}

	public void Init(eCmdType input)
	{
		cmdType = input;
	}

	public void OnClickEnter()
	{
		clickType = eClickType.Down;
	}

	public void OnClicking(float iDt)
	{
		m_timer += iDt;
		if (m_timer >= m_longClickTime)
		{
			clickType = eClickType.Hold;
		}
	}

	public void OnClickExit()
	{
		if (!isRelase)
		{
			clickType = ((clickType == eClickType.Hold) ? eClickType.LongClick : eClickType.Click);
			isRelase = true;
		}
	}

	public void RecycleReady()
	{
		m_timer = 0f;
	}

	public bool RecycleWait(float iDt)
	{
		m_timer += iDt;
		return m_timer >= m_recycleTime;
	}

	public void Recycle()
	{
		m_timer = 0f;
		isRelase = false;
		cmdType = eCmdType.Direct;
		clickType = eClickType.Down;
	}

	public void Dispose()
	{
	}
}
