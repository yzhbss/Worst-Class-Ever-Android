using System.Collections.Generic;
using UnityEngine;

public struct UnitDataNet
{
	public ulong PliersCarrierUID;

	public ulong PliersItemUID;

	public int PliersUsesCompleted;

	public MountingPointDataNet DrawerReturnMount;

	public ExamItemNet ExamItem;

	public List<int> ExamPaperCompletedQuestions;

	public ulong ExamPaperStudentUID;

	public uint ExamPaperRevision;

	public HotPotPlateNet HotPotPlate;

	public bool ToiletClogged;

	public ulong ToiletSitterUID;

	public bool ToiletDoorOpen;

	public bool ToiletDoorInitialized;

	public bool UseToiletFoodLogic;

	public bool ToiletFoodLeftovers;

	public ToiletFlushItemNet[] ToiletFlushItems;

	public double ToiletFlushPauseTime;

	public HotPotIngredientNet HotPotIngredient;

	public int ID;

	public ulong UID;

	public Vector3 Position;

	public Vector3 Rotation;

	public Vector3 BornPosition;

	public int UnitCurState;

	public bool IsCrawling;

	public bool IsInteraction;

	public MountingPointDataNet MountingPointNet;

	public ulong SourceConveyorUID;

	public string Name;

	public ulong SteamID;

	public bool FromPool;

	public bool HasArrivedFloor;

	public int LastArrivedFloor;

	public int BodyMeshIndex;

	public int CreaterItemID;

	public ulong CreaterUID;

	public ulong ProjectileUnitUID;

	public Vector3 ShootForward;

	public float ShootSpeed;

	public float EffectDuration;

	public bool IgnoreSync;

	public bool ActOnUnit;

	public int BalloonRounds;

	public bool FoodOpened;

	public int FoodBitesTaken;

	public EBookSubject BookSubject;

	public int BookPage;

	public bool BananaPeeled;

	public bool BananaThrown;

	public bool TeachingPlanReading;

	public bool FlashlightOn;

	public bool IsInvisible;

	public bool IsCloakRescuing;

	public bool WaitingForTeacherPlacement;

	public double InvisibilityPotionEndsAt;

	public SpeedPotionState SpeedPotion;

	public double ShrinkPotionEndsAt;
}
