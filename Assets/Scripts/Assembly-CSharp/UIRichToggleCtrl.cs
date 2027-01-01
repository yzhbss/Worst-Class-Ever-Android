using UnityEngine.UI;

public class UIRichToggleCtrl : UIToggleCtrl
{
	private Text[] m_TextNames;

	protected override void Initialize()
	{
		base.Initialize();
	}

	public void SetName(string name)
	{
		if (m_TextNames == null)
		{
			m_TextNames = GetComponentsInChildren<Text>();
		}
		if (m_TextNames != null)
		{
			Text[] textNames = m_TextNames;
			for (int i = 0; i < textNames.Length; i++)
			{
				textNames[i].text = name;
			}
		}
	}
}
