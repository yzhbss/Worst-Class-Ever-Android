using UnityEngine;

public enum ERoomRuleId
{
	[InspectorName("未设置")]
	None = 0,
	[InspectorName("老师数量")]
	ClassTeacherCount = 1,
	[InspectorName("课堂时长")]
	ClassDuration = 2,
	[InspectorName("完成捣蛋度")]
	ClassWZDDD = 3,
	[InspectorName("机关捣蛋度百分比")]
	ClassMechanismGrantPercent = 4,
	[InspectorName("是否启用机关")]
	ClassMechanismEnabled = 6,
	[InspectorName("道具 汉堡包")]
	PropsHBB = 7,
	[InspectorName("教师速度")]
	TeacherSpeed = 8,
	[InspectorName("粉笔体力消耗")]
	TeacherFBXHTI = 9,
	[InspectorName("抓捕体力消耗")]
	TeacherZBTLXH = 10,
	[InspectorName("攻击眩晕时间倍率（粉笔、横砍、竖劈、黑板擦共用）")]
	TeacherFBXYSJ = 11,
	[InspectorName("体力衰减速度")]
	TeacherTLXJSD = 12,
	[InspectorName("体力恢复速度")]
	TeacherTLHFSD = 13,
	[InspectorName("学生移动速度")]
	StudentSpeed = 14,
	[InspectorName("学生匍匐速度倍率")]
	StudentPFSD = 15,
	[InspectorName("进食耗时倍率")]
	StudentCSWSD = 16,
	[InspectorName("救援基础时间")]
	StudentJYJCSJ = 17,
	[InspectorName("救援时间修正")]
	StudentJYSJXZ = 18,
	[InspectorName("气球冷却处理")]
	StudentQQLQCL = 19,
	[InspectorName("使用粉笔CD")]
	UseFBCD = 20,
	[InspectorName("横砍攻击间隔")]
	UseSwordCD = 21,
	[InspectorName("横砍体力消耗")]
	TeacherHorizontalEnergyCost = 22,
	[InspectorName("竖劈体力消耗")]
	TeacherVerticalEnergyCost = 23,
	[InspectorName("黑板擦体力消耗")]
	TeacherEraserEnergyCost = 24,
	[InspectorName("黑板擦冷却时间")]
	TeacherEraserCooldown = 25,
	[InspectorName("竖劈冷却时间")]
	TeacherVerticalCooldown = 26,
	[InspectorName("奔跑速度倍率")]
	TeacherSprintSpeedMultiplier = 27,
	[InspectorName("奔跑体力消耗（点/秒）")]
	TeacherSprintEnergyPerSecond = 28
}
