using Mirror;

public struct LoadTableSettingSceneResponse_S2C : NetworkMessage
{
	public EBookSubject bookSubject;

	public string scenePath;

	public UnitDataNet dataNet;

	public int radioExerciseChartId;
}
