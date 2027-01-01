using System;
using System.Collections.Generic;
using System.IO;
using Mirror;
using UnityEngine;

public static class UnitBornMessageSerialization
{
	[Flags]
	private enum Fields : ulong
	{
		NonInteractive = 1uL,
		NotFromPool = 2uL,
		IgnoreSync = 4uL,
		ActOnUnit = 8uL,
		DifferentBornPosition = 0x10uL,
		DifferentDataUID = 0x20uL,
		MountingPointNet = 0x40uL,
		CreaterUID = 0x80uL,
		CreaterItemID = 0x100uL,
		ShootForward = 0x200uL,
		ShootSpeed = 0x400uL,
		EffectDuration = 0x800uL,
		UnitCurState = 0x1000uL,
		IsCrawling = 0x2000uL,
		SourceConveyorUID = 0x4000uL,
		BodyMeshIndex = 0x8000uL,
		UseToiletFoodLogic = 0x10000uL,
		FoodOpened = 0x20000uL,
		BookSubject = 0x40000uL,
		BookPage = 0x80000uL,
		BananaPeeled = 0x100000uL,
		BananaThrown = 0x200000uL,
		FlashlightOn = 0x400000uL,
		ProjectileUnitUID = 0x800000uL,
		BalloonRounds = 0x1000000uL,
		Name = 0x40000000uL,
		SteamID = 0x80000000uL,
		HasArrivedFloor = 0x100000000uL,
		LastArrivedFloor = 0x200000000uL,
		PliersCarrierUID = 0x400000000uL,
		PliersItemUID = 0x800000000uL,
		DrawerReturnMount = 0x1000000000uL,
		ExamItem = 0x2000000000uL,
		ExamPaperCompletedQuestions = 0x4000000000uL,
		ExamPaperStudentUID = 0x8000000000uL,
		ExamPaperRevision = 0x10000000000uL,
		HotPotPlate = 0x20000000000uL,
		HotPotIngredient = 0x40000000000uL,
		ToiletClogged = 0x80000000000uL,
		ToiletSitterUID = 0x100000000000uL,
		ToiletDoorOpen = 0x200000000000uL,
		ToiletDoorInitialized = 0x400000000000uL,
		ToiletFoodLeftovers = 0x800000000000uL,
		ToiletFlushItems = 0x1000000000000uL,
		ToiletFlushPauseTime = 0x2000000000000uL,
		IsInvisible = 0x4000000000000uL,
		InvisibilityPotionEndsAt = 0x8000000000000uL,
		SpeedPotion = 0x10000000000000uL,
		ShrinkPotionEndsAt = 0x20000000000000uL,
		FoodBitesTaken = 0x80000000000000uL,
		PliersUsesCompleted = 0x100000000000000uL,
		WaitingForTeacherPlacement = 0x200000000000000uL,
		TeachingPlanReading = 0x400000000000000uL,
		IsCloakRescuing = 0x800000000000000uL
	}

	private const ulong RetiredFields = 18014399549669376uL;

	[WeaverPriority]
	public static void WriteUnitBornRequest(this NetworkWriter writer, UnitBornMessageRequest_C2S message)
	{
		WriteBorn(writer, message.unitUID, message.netData);
	}

	[WeaverPriority]
	public static UnitBornMessageRequest_C2S ReadUnitBornRequest(this NetworkReader reader)
	{
		UnitDataNet netData = ReadBorn(reader, out var unitUID);
		return new UnitBornMessageRequest_C2S
		{
			unitUID = unitUID,
			netData = netData
		};
	}

	[WeaverPriority]
	public static void WriteUnitBornResponse(this NetworkWriter writer, UnitBornMessageResponse_S2C message)
	{
		WriteBorn(writer, message.unitUID, message.netData);
	}

	[WeaverPriority]
	public static UnitBornMessageResponse_S2C ReadUnitBornResponse(this NetworkReader reader)
	{
		UnitDataNet netData = ReadBorn(reader, out var unitUID);
		return new UnitBornMessageResponse_S2C
		{
			unitUID = unitUID,
			netData = netData
		};
	}

	private static void WriteBorn(NetworkWriter writer, ulong unitUID, UnitDataNet data)
	{
		Fields fields = (Fields)0uL;
		if (!data.IsInteraction)
		{
			fields |= Fields.NonInteractive;
		}
		if (!data.FromPool)
		{
			fields |= Fields.NotFromPool;
		}
		if (data.IgnoreSync)
		{
			fields |= Fields.IgnoreSync;
		}
		if (data.ActOnUnit)
		{
			fields |= Fields.ActOnUnit;
		}
		if (!data.BornPosition.Equals(data.Position))
		{
			fields |= Fields.DifferentBornPosition;
		}
		if (data.UID != unitUID)
		{
			fields |= Fields.DifferentDataUID;
		}
		if (!EqualityComparer<MountingPointDataNet>.Default.Equals(data.MountingPointNet, default))
		{
			fields |= Fields.MountingPointNet;
		}
		if (data.CreaterUID != 0L)
		{
			fields |= Fields.CreaterUID;
		}
		if (data.CreaterItemID != 0)
		{
			fields |= Fields.CreaterItemID;
		}
		if (!EqualityComparer<Vector3>.Default.Equals(data.ShootForward, default))
		{
			fields |= Fields.ShootForward;
		}
		if (data.ShootSpeed != 0f)
		{
			fields |= Fields.ShootSpeed;
		}
		if (data.EffectDuration != 0f)
		{
			fields |= Fields.EffectDuration;
		}
		if (data.UnitCurState != 0)
		{
			fields |= Fields.UnitCurState;
		}
		if (data.IsCrawling)
		{
			fields |= Fields.IsCrawling;
		}
		if (data.SourceConveyorUID != 0L)
		{
			fields |= Fields.SourceConveyorUID;
		}
		if (data.BodyMeshIndex != 0)
		{
			fields |= Fields.BodyMeshIndex;
		}
		if (data.UseToiletFoodLogic)
		{
			fields |= Fields.UseToiletFoodLogic;
		}
		if (data.FoodOpened)
		{
			fields |= Fields.FoodOpened;
		}
		if (data.BookSubject != EBookSubject.Chinese)
		{
			fields |= Fields.BookSubject;
		}
		if (data.BookPage != 0)
		{
			fields |= Fields.BookPage;
		}
		if (data.BananaPeeled)
		{
			fields |= Fields.BananaPeeled;
		}
		if (data.BananaThrown)
		{
			fields |= Fields.BananaThrown;
		}
		if (data.FlashlightOn)
		{
			fields |= Fields.FlashlightOn;
		}
		if (data.TeachingPlanReading)
		{
			fields |= Fields.TeachingPlanReading;
		}
		if (data.ProjectileUnitUID != 0L)
		{
			fields |= Fields.ProjectileUnitUID;
		}
		if (data.BalloonRounds != 0)
		{
			fields |= Fields.BalloonRounds;
		}
		if (data.Name != null)
		{
			fields |= Fields.Name;
		}
		if (data.SteamID != 0L)
		{
			fields |= Fields.SteamID;
		}
		if (data.HasArrivedFloor)
		{
			fields |= Fields.HasArrivedFloor;
		}
		if (data.LastArrivedFloor != 0)
		{
			fields |= Fields.LastArrivedFloor;
		}
		if (data.PliersCarrierUID != 0L)
		{
			fields |= Fields.PliersCarrierUID;
		}
		if (data.PliersItemUID != 0L)
		{
			fields |= Fields.PliersItemUID;
		}
		if (data.PliersUsesCompleted != 0)
		{
			fields |= Fields.PliersUsesCompleted;
		}
		if (!EqualityComparer<MountingPointDataNet>.Default.Equals(data.DrawerReturnMount, default))
		{
			fields |= Fields.DrawerReturnMount;
		}
		if (!EqualityComparer<ExamItemNet>.Default.Equals(data.ExamItem, default))
		{
			fields |= Fields.ExamItem;
		}
		if (data.ExamPaperCompletedQuestions != null)
		{
			fields |= Fields.ExamPaperCompletedQuestions;
		}
		if (data.ExamPaperStudentUID != 0L)
		{
			fields |= Fields.ExamPaperStudentUID;
		}
		if (data.ExamPaperRevision != 0)
		{
			fields |= Fields.ExamPaperRevision;
		}
		if (!EqualityComparer<HotPotPlateNet>.Default.Equals(data.HotPotPlate, default))
		{
			fields |= Fields.HotPotPlate;
		}
		if (!EqualityComparer<HotPotIngredientNet>.Default.Equals(data.HotPotIngredient, default))
		{
			fields |= Fields.HotPotIngredient;
		}
		if (data.ToiletClogged)
		{
			fields |= Fields.ToiletClogged;
		}
		if (data.ToiletSitterUID != 0L)
		{
			fields |= Fields.ToiletSitterUID;
		}
		if (data.ToiletDoorOpen)
		{
			fields |= Fields.ToiletDoorOpen;
		}
		if (data.ToiletDoorInitialized)
		{
			fields |= Fields.ToiletDoorInitialized;
		}
		if (data.ToiletFoodLeftovers)
		{
			fields |= Fields.ToiletFoodLeftovers;
		}
		if (data.ToiletFlushItems != null)
		{
			fields |= Fields.ToiletFlushItems;
		}
		if (data.ToiletFlushPauseTime != 0.0)
		{
			fields |= Fields.ToiletFlushPauseTime;
		}
		if (data.IsInvisible)
		{
			fields |= Fields.IsInvisible;
		}
		if (data.IsCloakRescuing)
		{
			fields |= Fields.IsCloakRescuing;
		}
		if (data.WaitingForTeacherPlacement)
		{
			fields |= Fields.WaitingForTeacherPlacement;
		}
		if (data.InvisibilityPotionEndsAt != 0.0)
		{
			fields |= Fields.InvisibilityPotionEndsAt;
		}
		if (!EqualityComparer<SpeedPotionState>.Default.Equals(data.SpeedPotion, default))
		{
			fields |= Fields.SpeedPotion;
		}
		if (data.ShrinkPotionEndsAt != 0.0)
		{
			fields |= Fields.ShrinkPotionEndsAt;
		}
		if (data.FoodBitesTaken != 0)
		{
			fields |= Fields.FoodBitesTaken;
		}
		writer.WriteVarULong(unitUID);
		writer.WriteVarInt(data.ID);
		writer.WriteVector3(data.Position);
		writer.WriteVector3(data.Rotation);
		writer.WriteVarULong((ulong)fields);
		if ((fields & Fields.DifferentBornPosition) != (Fields)0uL)
		{
			writer.WriteVector3(data.BornPosition);
		}
		if ((fields & Fields.DifferentDataUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.UID);
		}
		if ((fields & Fields.MountingPointNet) != (Fields)0uL)
		{
			writer.Write(data.MountingPointNet);
		}
		if ((fields & Fields.CreaterUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.CreaterUID);
		}
		if ((fields & Fields.CreaterItemID) != (Fields)0uL)
		{
			writer.WriteVarInt(data.CreaterItemID);
		}
		if ((fields & Fields.ShootForward) != (Fields)0uL)
		{
			writer.WriteVector3(data.ShootForward);
		}
		if ((fields & Fields.ShootSpeed) != (Fields)0uL)
		{
			writer.WriteFloat(data.ShootSpeed);
		}
		if ((fields & Fields.EffectDuration) != (Fields)0uL)
		{
			writer.WriteFloat(data.EffectDuration);
		}
		if ((fields & Fields.UnitCurState) != (Fields)0uL)
		{
			writer.WriteVarInt(data.UnitCurState);
		}
		if ((fields & Fields.SourceConveyorUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.SourceConveyorUID);
		}
		if ((fields & Fields.BodyMeshIndex) != (Fields)0uL)
		{
			writer.WriteVarInt(data.BodyMeshIndex);
		}
		if ((fields & Fields.BookSubject) != (Fields)0uL)
		{
			writer.WriteVarInt((int)data.BookSubject);
		}
		if ((fields & Fields.BookPage) != (Fields)0uL)
		{
			writer.WriteVarInt(data.BookPage);
		}
		if ((fields & Fields.ProjectileUnitUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.ProjectileUnitUID);
		}
		if ((fields & Fields.BalloonRounds) != (Fields)0uL)
		{
			writer.WriteVarInt(data.BalloonRounds);
		}
		if ((fields & Fields.Name) != (Fields)0uL)
		{
			writer.WriteString(data.Name);
		}
		if ((fields & Fields.SteamID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.SteamID);
		}
		if ((fields & Fields.LastArrivedFloor) != (Fields)0uL)
		{
			writer.WriteVarInt(data.LastArrivedFloor);
		}
		if ((fields & Fields.PliersCarrierUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.PliersCarrierUID);
		}
		if ((fields & Fields.PliersItemUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.PliersItemUID);
		}
		if ((fields & Fields.PliersUsesCompleted) != (Fields)0uL)
		{
			writer.WriteVarInt(data.PliersUsesCompleted);
		}
		if ((fields & Fields.DrawerReturnMount) != (Fields)0uL)
		{
			writer.Write(data.DrawerReturnMount);
		}
		if ((fields & Fields.ExamItem) != (Fields)0uL)
		{
			writer.Write(data.ExamItem);
		}
		if ((fields & Fields.ExamPaperCompletedQuestions) != (Fields)0uL)
		{
			writer.WriteList(data.ExamPaperCompletedQuestions);
		}
		if ((fields & Fields.ExamPaperStudentUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.ExamPaperStudentUID);
		}
		if ((fields & Fields.ExamPaperRevision) != (Fields)0uL)
		{
			writer.WriteVarUInt(data.ExamPaperRevision);
		}
		if ((fields & Fields.HotPotPlate) != (Fields)0uL)
		{
			writer.Write(data.HotPotPlate);
		}
		if ((fields & Fields.HotPotIngredient) != (Fields)0uL)
		{
			writer.Write(data.HotPotIngredient);
		}
		if ((fields & Fields.ToiletSitterUID) != (Fields)0uL)
		{
			writer.WriteVarULong(data.ToiletSitterUID);
		}
		if ((fields & Fields.ToiletFlushItems) != (Fields)0uL)
		{
			writer.Write(data.ToiletFlushItems);
		}
		if ((fields & Fields.ToiletFlushPauseTime) != (Fields)0uL)
		{
			writer.WriteDouble(data.ToiletFlushPauseTime);
		}
		if ((fields & Fields.InvisibilityPotionEndsAt) != (Fields)0uL)
		{
			writer.WriteDouble(data.InvisibilityPotionEndsAt);
		}
		if ((fields & Fields.SpeedPotion) != (Fields)0uL)
		{
			writer.Write(data.SpeedPotion);
		}
		if ((fields & Fields.ShrinkPotionEndsAt) != (Fields)0uL)
		{
			writer.WriteDouble(data.ShrinkPotionEndsAt);
		}
		if ((fields & Fields.FoodBitesTaken) != (Fields)0uL)
		{
			writer.WriteVarInt(data.FoodBitesTaken);
		}
	}

	private static UnitDataNet ReadBorn(NetworkReader reader, out ulong unitUID)
	{
		unitUID = reader.ReadVarULong();
		UnitDataNet result = new UnitDataNet
		{
			UID = unitUID,
			ID = reader.ReadVarInt(),
			Position = reader.ReadVector3(),
			Rotation = reader.ReadVector3(),
			IsInteraction = true,
			FromPool = true
		};
		result.BornPosition = result.Position;
		Fields fields = (Fields)reader.ReadVarULong();
		if ((ulong)fields >> 60 != 0L || (fields & (Fields)0x4000003E000000uL) != (Fields)0uL)
		{
			throw new InvalidDataException("Unsupported UnitBorn fields; client and host must use the same version.");
		}
		result.IsInteraction = (fields & Fields.NonInteractive) == 0;
		result.FromPool = (fields & Fields.NotFromPool) == 0;
		result.IgnoreSync = (fields & Fields.IgnoreSync) != 0;
		result.ActOnUnit = (fields & Fields.ActOnUnit) != 0;
		if ((fields & Fields.DifferentBornPosition) != (Fields)0uL)
		{
			result.BornPosition = reader.ReadVector3();
		}
		if ((fields & Fields.DifferentDataUID) != (Fields)0uL)
		{
			result.UID = reader.ReadVarULong();
		}
		if ((fields & Fields.MountingPointNet) != (Fields)0uL)
		{
			result.MountingPointNet = reader.Read<MountingPointDataNet>();
		}
		if ((fields & Fields.CreaterUID) != (Fields)0uL)
		{
			result.CreaterUID = reader.ReadVarULong();
		}
		if ((fields & Fields.CreaterItemID) != (Fields)0uL)
		{
			result.CreaterItemID = reader.ReadVarInt();
		}
		if ((fields & Fields.ShootForward) != (Fields)0uL)
		{
			result.ShootForward = reader.ReadVector3();
		}
		if ((fields & Fields.ShootSpeed) != (Fields)0uL)
		{
			result.ShootSpeed = reader.ReadFloat();
		}
		if ((fields & Fields.EffectDuration) != (Fields)0uL)
		{
			result.EffectDuration = reader.ReadFloat();
		}
		if ((fields & Fields.UnitCurState) != (Fields)0uL)
		{
			result.UnitCurState = reader.ReadVarInt();
		}
		result.IsCrawling = (fields & Fields.IsCrawling) != 0;
		if ((fields & Fields.SourceConveyorUID) != (Fields)0uL)
		{
			result.SourceConveyorUID = reader.ReadVarULong();
		}
		if ((fields & Fields.BodyMeshIndex) != (Fields)0uL)
		{
			result.BodyMeshIndex = reader.ReadVarInt();
		}
		result.UseToiletFoodLogic = (fields & Fields.UseToiletFoodLogic) != 0;
		result.FoodOpened = (fields & Fields.FoodOpened) != 0;
		if ((fields & Fields.BookSubject) != (Fields)0uL)
		{
			result.BookSubject = (EBookSubject)reader.ReadVarInt();
		}
		if ((fields & Fields.BookPage) != (Fields)0uL)
		{
			result.BookPage = reader.ReadVarInt();
		}
		result.BananaPeeled = (fields & Fields.BananaPeeled) != 0;
		result.BananaThrown = (fields & Fields.BananaThrown) != 0;
		result.FlashlightOn = (fields & Fields.FlashlightOn) != 0;
		result.TeachingPlanReading = (fields & Fields.TeachingPlanReading) != 0;
		if ((fields & Fields.ProjectileUnitUID) != (Fields)0uL)
		{
			result.ProjectileUnitUID = reader.ReadVarULong();
		}
		if ((fields & Fields.BalloonRounds) != (Fields)0uL)
		{
			result.BalloonRounds = reader.ReadVarInt();
		}
		if ((fields & Fields.Name) != (Fields)0uL)
		{
			result.Name = reader.ReadString();
		}
		if ((fields & Fields.SteamID) != (Fields)0uL)
		{
			result.SteamID = reader.ReadVarULong();
		}
		result.HasArrivedFloor = (fields & Fields.HasArrivedFloor) != 0;
		if ((fields & Fields.LastArrivedFloor) != (Fields)0uL)
		{
			result.LastArrivedFloor = reader.ReadVarInt();
		}
		if ((fields & Fields.PliersCarrierUID) != (Fields)0uL)
		{
			result.PliersCarrierUID = reader.ReadVarULong();
		}
		if ((fields & Fields.PliersItemUID) != (Fields)0uL)
		{
			result.PliersItemUID = reader.ReadVarULong();
		}
		if ((fields & Fields.PliersUsesCompleted) != (Fields)0uL)
		{
			result.PliersUsesCompleted = reader.ReadVarInt();
		}
		if ((fields & Fields.DrawerReturnMount) != (Fields)0uL)
		{
			result.DrawerReturnMount = reader.Read<MountingPointDataNet>();
		}
		if ((fields & Fields.ExamItem) != (Fields)0uL)
		{
			result.ExamItem = reader.Read<ExamItemNet>();
		}
		if ((fields & Fields.ExamPaperCompletedQuestions) != (Fields)0uL)
		{
			result.ExamPaperCompletedQuestions = reader.ReadList<int>();
		}
		if ((fields & Fields.ExamPaperStudentUID) != (Fields)0uL)
		{
			result.ExamPaperStudentUID = reader.ReadVarULong();
		}
		if ((fields & Fields.ExamPaperRevision) != (Fields)0uL)
		{
			result.ExamPaperRevision = reader.ReadVarUInt();
		}
		if ((fields & Fields.HotPotPlate) != (Fields)0uL)
		{
			result.HotPotPlate = reader.Read<HotPotPlateNet>();
		}
		if ((fields & Fields.HotPotIngredient) != (Fields)0uL)
		{
			result.HotPotIngredient = reader.Read<HotPotIngredientNet>();
		}
		result.ToiletClogged = (fields & Fields.ToiletClogged) != 0;
		if ((fields & Fields.ToiletSitterUID) != (Fields)0uL)
		{
			result.ToiletSitterUID = reader.ReadVarULong();
		}
		result.ToiletDoorOpen = (fields & Fields.ToiletDoorOpen) != 0;
		result.ToiletDoorInitialized = (fields & Fields.ToiletDoorInitialized) != 0;
		result.ToiletFoodLeftovers = (fields & Fields.ToiletFoodLeftovers) != 0;
		if ((fields & Fields.ToiletFlushItems) != (Fields)0uL)
		{
			result.ToiletFlushItems = reader.Read<ToiletFlushItemNet[]>();
		}
		if ((fields & Fields.ToiletFlushPauseTime) != (Fields)0uL)
		{
			result.ToiletFlushPauseTime = reader.ReadDouble();
		}
		result.IsInvisible = (fields & Fields.IsInvisible) != 0;
		result.IsCloakRescuing = (fields & Fields.IsCloakRescuing) != 0;
		result.WaitingForTeacherPlacement = (fields & Fields.WaitingForTeacherPlacement) != 0;
		if ((fields & Fields.InvisibilityPotionEndsAt) != (Fields)0uL)
		{
			result.InvisibilityPotionEndsAt = reader.ReadDouble();
		}
		if ((fields & Fields.SpeedPotion) != (Fields)0uL)
		{
			result.SpeedPotion = reader.Read<SpeedPotionState>();
		}
		if ((fields & Fields.ShrinkPotionEndsAt) != (Fields)0uL)
		{
			result.ShrinkPotionEndsAt = reader.ReadDouble();
		}
		if ((fields & Fields.FoodBitesTaken) != (Fields)0uL)
		{
			result.FoodBitesTaken = reader.ReadVarInt();
		}
		return result;
	}

	internal static int MeasureLegacyBytes(UnitDataNet data)
	{
		using NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
		networkWriterPooled.WriteULong(data.UID);
		networkWriterPooled.Write(data);
		return networkWriterPooled.Position + 2;
	}
}
