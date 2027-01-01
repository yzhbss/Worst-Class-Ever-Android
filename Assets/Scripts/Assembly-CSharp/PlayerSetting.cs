using UnityEngine;

[CreateAssetMenu(fileName = "PlayerSetting", menuName = "Settings/PlayerSetting")]
public class PlayerSetting : ScriptableObject
{
	[Header("NPC 学生释放后回座位")]
	public NPCReleaseSettings npcRelease = new NPCReleaseSettings();

	[Header("被绑学生的气球")]
	public BalloonSettings balloon = new BalloonSettings();

	[Tooltip("闪光恢复曲线。横轴是淡出进度，纵轴是白屏或头部白球的不透明度。")]
	public AnimationCurve flashbangFadeCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

	[Header("墨水")]
	[Tooltip("透明底的屏幕墨迹。不填时使用内置墨迹贴图。")]
	public Texture2D inkScreenTexture;

	[Tooltip("横轴是持续时间进度（0 到 1），纵轴是墨迹不透明度（0 到 1）。持续时间读取墨水 Item 表的 Effect 第一个数。")]
	public AnimationCurve inkFadeCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

	public InvisibilityPotionSettings invisibilityPotion = new InvisibilityPotionSettings();

	public ShrinkPotionSettings shrinkPotion = new ShrinkPotionSettings();

	[InspectorName("限制游戏视角范围")]
	public bool computerGameLookLimit = true;

	[Header("Shift奔跑画面效果")]
	public SprintSettings sprint = new SprintSettings();

	[Header("贴墙滑动与外凸角容错")]
	public PlayerWallSlideSettings wallSlide = new PlayerWallSlideSettings();

	[Header("剑术原型")]
	public TeacherSwordSettings teacherSword = new TeacherSwordSettings();

	public bool HotPotInterecct => ConfigManager.GameSetting.PlayerHotPotInterecct;
}
