using Steamworks;
using UnityEngine;

public class ConstantDefine
{
	public const string INGORE_PHYSICS_LAYER = "IngorePhysics";

	public const string PLAYER_LAYER = "Player";

	public const string PLAYER_SELF_LAYER = "PlayerSelf";

	public const string INTERACTION_PHYSICS_LAYER = "Interaction";

	public const string INGORE_CHAIR_COLLISION_LAYER = "IgnoreChairCollision";

	public const string LONG_PRESS_FLAG = "1";

	public static readonly bool PlayerClimbingEnabled = false;

	public const uint STEAM_MAIN_APPID = 5175310u;

	public const uint STEAM_DEMO_APPID = 5354030u;

	public const uint STEAM_LOCAL_APPID = 5175310u;

	public static AppId_t STEAM_APPID = (AppId_t)5175310u;

	public const string JOIN_CODE = "Steam_Lobby_Data_Key_JoinCode";

	public const int STEAM_LOBBY_MEMBER_LIMIT = 16;

	public const int TEACHER_PLAYER_ID = 1001;

	public const int TEACHER2_PLAYER_ID = 1002;

	public const int STUDENT_PLAYER_ID = 2001;

	public const int STUDENT_NPC_ID = 2002;

	public const int BALLOON_ID = 6017;

	public const int BUBBLE_GUM_ID = 6014;

	public const int HAMBURGER_ITEM_ID = 6002;

	public const int BLACKBOARD_ID = 4001;

	public const string NO_HIGH_LIGHT_TAG = "NoHighLight";

	public const string PRE_LOCAL_JOIN_CODE = "LC_";

	public const string PRE_STEAM_JOIN_CODE = "ST_";

	public const string PRE_UOS_JOIN_CODE = "UOS_";

	public const string LANGUAGE_ATLAS_PATH = "Assets/Pack/UI/Atlas/Icons/Language.spriteatlas";

	public const string ITEM_ICON_ATLAS_PATH = "Assets/Pack/Item/ItemIcons.spriteatlasv2";

	public const float DIG_MAX_DISTANCE = 30f;

	public static LayerMask DigLayerMask = LayerMask.GetMask("Ground");

	public const string VOXEL_DIG_TAG = "VoxelDig";

	public const string GRASS_TAG = "Grass";

	public static LayerMask ROOF_LAYER_NAME = LayerMask.GetMask("Roof");

	public const float DETECT_MAX_DISTANCE = 1000f;

	public static readonly LayerMask MouseAimMask = ~LayerMask.GetMask("IngorePhysics");

	private static readonly LayerMask InteractionLayerMask_StudentDefault = LayerMask.GetMask("Interaction", "Interect_Collision", "Player", "HitBox", "Wall");

	private static readonly LayerMask InteractionLayerMask_StudentWithGround = (int)InteractionLayerMask_StudentDefault | LayerMask.GetMask("Ground");

	private static readonly LayerMask InteractionLayerMask_TeacherDefault = LayerMask.GetMask("Interaction", "Interect_Collision", "Player", "IgnoreChairCollision", "HitBox", "Wall", "Door");

	private static readonly LayerMask InteractionLayerMask_TeacherWithGround = (int)InteractionLayerMask_TeacherDefault | LayerMask.GetMask("Ground");

	public static readonly LayerMask GroundLayerMask = LayerMask.GetMask("Ground", "Obstacle", "Wall");

	public static readonly LayerMask ChalkColliderMask = ~LayerMask.GetMask("Interaction", "Player", "PlayerSelf");

	public static readonly LayerMask CameraMask = ~LayerMask.GetMask("PlayerSelf");

	public static readonly LayerMask CameraMask_Catch = -1;

	public const float VOLUME_MIN_VIGNETTE = 0.2f;

	public const float VOLUME_MAX_VIGNETTE = 1f;

	public static LayerMask InteractionLayerMask_Student
	{
		get
		{
			if (!MonoSingletonT<ClassroomManager>.IsSingletonActive() || MonoSingletonT<ClassroomManager>.Instance.currentFloor != 11)
			{
				return InteractionLayerMask_StudentDefault;
			}
			return InteractionLayerMask_StudentWithGround;
		}
	}

	public static LayerMask InteractionLayerMask_Teacher
	{
		get
		{
			if (!MonoSingletonT<ClassroomManager>.IsSingletonActive() || MonoSingletonT<ClassroomManager>.Instance.currentFloor != 11)
			{
				return InteractionLayerMask_TeacherDefault;
			}
			return InteractionLayerMask_TeacherWithGround;
		}
	}
}
