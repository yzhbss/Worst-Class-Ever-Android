using System;
using UnityEngine;

[Serializable]
public class NPCReleaseSettings
{
	[Header("原有寻路优先：释放、途中、到座位只做有上限的小动作")]
	[InspectorName("启用释放小动作")]
	[Tooltip("关闭后立即交回原有回座寻路；不影响寻路本身。")]
	public bool enabled = true;

	[Header("鼠标输入毛刺：只影响主动观察，不改流程和寻路")]
	[InspectorName("启用不规则鼠标输入")]
	[Tooltip("关闭可对比原平滑曲线；开启后分段改变X/Y力度、加入微小误差和少量松手。")]
	public bool mouseInputEnabled = true;
}
