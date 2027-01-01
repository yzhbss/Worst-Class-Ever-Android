using UnityEngine.UI;

public class UIRankItem : UILableCtrl
{
	public Text nameText;

	public Text scoreText;

	public void SetInfo(int index, string name, float score)
	{
		nameText.text = $"{index + 1}.{name}";
		scoreText.text = ClassroomManager.FormatScoreForDisplay(score);
	}
}
