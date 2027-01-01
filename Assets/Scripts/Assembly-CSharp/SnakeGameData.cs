public class SnakeGameData : IUnitData
{
	public bool IsRunning;

	public bool IsDead;

	public int Score;

	public int DirectionX;

	public int DirectionY;

	protected override void OnRecycle()
	{
		IsRunning = false;
		IsDead = false;
		Score = 0;
		DirectionX = 1;
		DirectionY = 0;
	}
}
