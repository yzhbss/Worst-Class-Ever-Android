using UnityEngine;

public class ExamPaperConfig : MonoBehaviour
{
	public Renderer paperRenderer;

	public ExamPaperView view;

	public Font font;

	[Min(1f)]
	[Tooltip("题干固定字号，超宽自动换行。")]
	public int questionFontSize = 30;

	[Min(1f)]
	[Tooltip("答案固定字号，超宽自动换行。")]
	public int answerFontSize = 30;

	[Min(0f)]
	[Tooltip("题干与独立答案区域之间的间距（卷面像素）。")]
	public float answerSpacing = 16f;

	[Tooltip("language 表中的标题 key；未找到对应条目时原样显示，兼容旧标题。")]
	public string title = "考试试卷";

	[Header("答题测试")]
	[Tooltip("开启后可在查看试卷时按 G 获取演示灵感；正式关卡保持关闭。")]
	public bool enableDemoInspiration;

	[Min(0.1f)]
	[Tooltip("演示灵感持续时间；正常小抄、答题册使用 Item 表 Effect 中的时间。")]
	public float inspirationSeconds = 30f;

	[Tooltip("开启后默认拥有全部题目的永久灵感；关闭后重新开始考试恢复正常规则。")]
	public bool testUnlimitedInspiration = true;

	[Tooltip("可选的镜头位置与朝向；未配置时根据试卷尺寸和倾斜角度自动取景。")]
	public Transform cameraAnchor;

	[Header("题目：选择题 / 填空题 → 简答题 → 问答题")]
	[Tooltip("MultipleChoice 选择题，FillInBlank 填空题，ShortAnswer 简答题，LongAnswer 问答题。Prompt Language Key 和 Answer Language Key 分别填写 language 表的题干、答案 key；答案在答完后显示。不填则保留异世界文字。题干不要包含题号，填空位置用 {blank}。")]
	public ExamQuestion[] questions = new ExamQuestion[0];
}
