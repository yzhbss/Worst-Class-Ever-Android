using UnityEngine;
using UnityEngine.UI;

public class ComputerRenderConfig : MonoBehaviour
{
	public Texture goldMinerStaticTexture;

	public GameObject goldMinerAppView;

	public Image[] goldMinerNuggets;

	public Image[] goldMinerItemIcons;

	public RectTransform goldMinerRope;

	public RectTransform goldMinerHook;

	public Text goldMinerStatus;

	public Text goldMinerTips;

	public Texture breakoutStaticTexture;

	public GameObject breakoutAppView;

	public Image[] breakoutBricks;

	public Image[] breakoutItemIcons;

	public RectTransform breakoutPaddle;

	public RectTransform breakoutBall;

	public Text breakoutStatus;

	public Text breakoutTips;

	public Sprite tetrisItemIcon;

	public Texture tetrisStaticTexture;

	public GameObject tetrisAppView;

	public Image[] tetrisCells;

	public Image[] tetrisItemCells;

	public Text tetrisStatus;

	public Text tetrisTips;

	public Camera rendererCamera;

	public Canvas rendererCanvas;

	public Image[] desktopIcons;

	public GameObject[] studyAppViews;

	public ComputerStudyAppConfig[] studyAppConfigs;

	public GameObject snakeAppView;

	public Image[] snakeSegments;

	public Image snakeFood;

	public Image snakeBackground;

	public Text snakeEnd;

	public Text tips;
}
