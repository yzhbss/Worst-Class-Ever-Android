using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusScannerConfig : AutoSyncObject
{
	[InspectorName("安检范围")]
	public BoxCollider zone;

	[InspectorName("校门安检（用于报警提示）")]
	public bool isSchoolGate;

	[InspectorName("门框警示灯")]
	public Renderer[] strips;

	[InspectorName("报警光幕")]
	public Renderer field;

	[Min(0.1f)]
	[InspectorName("报警持续时间（秒）")]
	public float alarmSeconds = 1.5f;

	[Min(0.05f)]
	[InspectorName("闪光间隔（秒）")]
	public float alarmFlashInterval = 0.3f;
}
