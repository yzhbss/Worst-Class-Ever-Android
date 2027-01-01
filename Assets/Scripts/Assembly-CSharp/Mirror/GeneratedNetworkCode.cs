using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Dissonance.Integrations.MirrorIgnorance;
using Mirror.Discovery;
using UnityEngine;

namespace Mirror
{
	[StructLayout(LayoutKind.Auto, CharSet = CharSet.Auto)]
	public static class GeneratedNetworkCode
	{
		public static TimeSnapshotMessage _Read_Mirror_002ETimeSnapshotMessage(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002ETimeSnapshotMessage(NetworkWriter writer, TimeSnapshotMessage value)
		{
		}

		public static ReadyMessage _Read_Mirror_002EReadyMessage(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002EReadyMessage(NetworkWriter writer, ReadyMessage value)
		{
		}

		public static NotReadyMessage _Read_Mirror_002ENotReadyMessage(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002ENotReadyMessage(NetworkWriter writer, NotReadyMessage value)
		{
		}

		public static AddPlayerMessage _Read_Mirror_002EAddPlayerMessage(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002EAddPlayerMessage(NetworkWriter writer, AddPlayerMessage value)
		{
		}

		public static SceneMessage _Read_Mirror_002ESceneMessage(NetworkReader reader)
		{
			return new SceneMessage
			{
				sceneName = reader.ReadString(),
				sceneOperation = _Read_Mirror_002ESceneOperation(reader),
				customHandling = reader.ReadBool()
			};
		}

		public static SceneOperation _Read_Mirror_002ESceneOperation(NetworkReader reader)
		{
			return (SceneOperation)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_Mirror_002ESceneMessage(NetworkWriter writer, SceneMessage value)
		{
			writer.WriteString(value.sceneName);
			_Write_Mirror_002ESceneOperation(writer, value.sceneOperation);
			writer.WriteBool(value.customHandling);
		}

		public static void _Write_Mirror_002ESceneOperation(NetworkWriter writer, SceneOperation value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static CommandMessage _Read_Mirror_002ECommandMessage(NetworkReader reader)
		{
			return new CommandMessage
			{
				netId = reader.ReadVarUInt(),
				componentIndex = NetworkReaderExtensions.ReadByte(reader),
				functionHash = reader.ReadUShort(),
				payload = reader.ReadArraySegmentAndSize()
			};
		}

		public static void _Write_Mirror_002ECommandMessage(NetworkWriter writer, CommandMessage value)
		{
			writer.WriteVarUInt(value.netId);
			NetworkWriterExtensions.WriteByte(writer, value.componentIndex);
			writer.WriteUShort(value.functionHash);
			writer.WriteArraySegmentAndSize(value.payload);
		}

		public static RpcMessage _Read_Mirror_002ERpcMessage(NetworkReader reader)
		{
			return new RpcMessage
			{
				netId = reader.ReadVarUInt(),
				componentIndex = NetworkReaderExtensions.ReadByte(reader),
				functionHash = reader.ReadUShort(),
				payload = reader.ReadArraySegmentAndSize()
			};
		}

		public static void _Write_Mirror_002ERpcMessage(NetworkWriter writer, RpcMessage value)
		{
			writer.WriteVarUInt(value.netId);
			NetworkWriterExtensions.WriteByte(writer, value.componentIndex);
			writer.WriteUShort(value.functionHash);
			writer.WriteArraySegmentAndSize(value.payload);
		}

		public static SpawnMessage _Read_Mirror_002ESpawnMessage(NetworkReader reader)
		{
			return new SpawnMessage
			{
				netId = reader.ReadVarUInt(),
				spawnFlags = _Read_Mirror_002ESpawnFlags(reader),
				sceneId = reader.ReadVarULong(),
				assetId = reader.ReadVarUInt(),
				position = reader.ReadVector3(),
				rotation = reader.ReadQuaternion(),
				scale = reader.ReadVector3(),
				payload = reader.ReadArraySegmentAndSize()
			};
		}

		public static SpawnFlags _Read_Mirror_002ESpawnFlags(NetworkReader reader)
		{
			return (SpawnFlags)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_Mirror_002ESpawnMessage(NetworkWriter writer, SpawnMessage value)
		{
			writer.WriteVarUInt(value.netId);
			_Write_Mirror_002ESpawnFlags(writer, value.spawnFlags);
			writer.WriteVarULong(value.sceneId);
			writer.WriteVarUInt(value.assetId);
			writer.WriteVector3(value.position);
			writer.WriteQuaternion(value.rotation);
			writer.WriteVector3(value.scale);
			writer.WriteArraySegmentAndSize(value.payload);
		}

		public static void _Write_Mirror_002ESpawnFlags(NetworkWriter writer, SpawnFlags value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static ChangeOwnerMessage _Read_Mirror_002EChangeOwnerMessage(NetworkReader reader)
		{
			return new ChangeOwnerMessage
			{
				netId = reader.ReadVarUInt(),
				spawnFlags = _Read_Mirror_002ESpawnFlags(reader)
			};
		}

		public static void _Write_Mirror_002EChangeOwnerMessage(NetworkWriter writer, ChangeOwnerMessage value)
		{
			writer.WriteVarUInt(value.netId);
			_Write_Mirror_002ESpawnFlags(writer, value.spawnFlags);
		}

		public static ObjectSpawnStartedMessage _Read_Mirror_002EObjectSpawnStartedMessage(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002EObjectSpawnStartedMessage(NetworkWriter writer, ObjectSpawnStartedMessage value)
		{
		}

		public static ObjectSpawnFinishedMessage _Read_Mirror_002EObjectSpawnFinishedMessage(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002EObjectSpawnFinishedMessage(NetworkWriter writer, ObjectSpawnFinishedMessage value)
		{
		}

		public static ObjectDestroyMessage _Read_Mirror_002EObjectDestroyMessage(NetworkReader reader)
		{
			return new ObjectDestroyMessage
			{
				netId = reader.ReadVarUInt()
			};
		}

		public static void _Write_Mirror_002EObjectDestroyMessage(NetworkWriter writer, ObjectDestroyMessage value)
		{
			writer.WriteVarUInt(value.netId);
		}

		public static ObjectHideMessage _Read_Mirror_002EObjectHideMessage(NetworkReader reader)
		{
			return new ObjectHideMessage
			{
				netId = reader.ReadVarUInt()
			};
		}

		public static void _Write_Mirror_002EObjectHideMessage(NetworkWriter writer, ObjectHideMessage value)
		{
			writer.WriteVarUInt(value.netId);
		}

		public static EntityStateMessage _Read_Mirror_002EEntityStateMessage(NetworkReader reader)
		{
			return new EntityStateMessage
			{
				netId = reader.ReadVarUInt(),
				payload = reader.ReadArraySegmentAndSize()
			};
		}

		public static void _Write_Mirror_002EEntityStateMessage(NetworkWriter writer, EntityStateMessage value)
		{
			writer.WriteVarUInt(value.netId);
			writer.WriteArraySegmentAndSize(value.payload);
		}

		public static NetworkPingMessage _Read_Mirror_002ENetworkPingMessage(NetworkReader reader)
		{
			return new NetworkPingMessage
			{
				localTime = reader.ReadDouble(),
				predictedTimeAdjusted = reader.ReadDouble()
			};
		}

		public static void _Write_Mirror_002ENetworkPingMessage(NetworkWriter writer, NetworkPingMessage value)
		{
			writer.WriteDouble(value.localTime);
			writer.WriteDouble(value.predictedTimeAdjusted);
		}

		public static NetworkPongMessage _Read_Mirror_002ENetworkPongMessage(NetworkReader reader)
		{
			return new NetworkPongMessage
			{
				localTime = reader.ReadDouble(),
				predictionErrorUnadjusted = reader.ReadDouble(),
				predictionErrorAdjusted = reader.ReadDouble()
			};
		}

		public static void _Write_Mirror_002ENetworkPongMessage(NetworkWriter writer, NetworkPongMessage value)
		{
			writer.WriteDouble(value.localTime);
			writer.WriteDouble(value.predictionErrorUnadjusted);
			writer.WriteDouble(value.predictionErrorAdjusted);
		}

		public static ServerRequest _Read_Mirror_002EDiscovery_002EServerRequest(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_Mirror_002EDiscovery_002EServerRequest(NetworkWriter writer, ServerRequest value)
		{
		}

		public static ServerResponse _Read_Mirror_002EDiscovery_002EServerResponse(NetworkReader reader)
		{
			return new ServerResponse
			{
				uri = reader.ReadUri(),
				serverId = reader.ReadVarLong()
			};
		}

		public static void _Write_Mirror_002EDiscovery_002EServerResponse(NetworkWriter writer, ServerResponse value)
		{
			writer.WriteUri(value.uri);
			writer.WriteVarLong(value.serverId);
		}

		public static NpcShieldRequest_C2S _Read_NpcShieldRequest_C2S(NetworkReader reader)
		{
			return new NpcShieldRequest_C2S
			{
				carrierUID = reader.ReadVarULong(),
				npcUID = reader.ReadVarULong(),
				release = reader.ReadBool(),
				takeByTeacher = reader.ReadBool()
			};
		}

		public static void _Write_NpcShieldRequest_C2S(NetworkWriter writer, NpcShieldRequest_C2S value)
		{
			writer.WriteVarULong(value.carrierUID);
			writer.WriteVarULong(value.npcUID);
			writer.WriteBool(value.release);
			writer.WriteBool(value.takeByTeacher);
		}

		public static NpcShieldResponse_S2C _Read_NpcShieldResponse_S2C(NetworkReader reader)
		{
			return new NpcShieldResponse_S2C
			{
				pliersUID = reader.ReadVarULong(),
				carrierUID = reader.ReadVarULong(),
				npcUID = reader.ReadVarULong(),
				release = reader.ReadBool(),
				position = reader.ReadVector3(),
				yaw = reader.ReadFloat()
			};
		}

		public static void _Write_NpcShieldResponse_S2C(NetworkWriter writer, NpcShieldResponse_S2C value)
		{
			writer.WriteVarULong(value.pliersUID);
			writer.WriteVarULong(value.carrierUID);
			writer.WriteVarULong(value.npcUID);
			writer.WriteBool(value.release);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.yaw);
		}

		public static ConveyorItemBorn_S2C _Read_ConveyorItemBorn_S2C(NetworkReader reader)
		{
			return new ConveyorItemBorn_S2C
			{
				beltUID = reader.ReadVarULong(),
				unitUID = reader.ReadVarULong(),
				itemID = reader.ReadVarInt(),
				pathDistance = reader.ReadFloat(),
				useToiletFoodLogic = reader.ReadBool()
			};
		}

		public static void _Write_ConveyorItemBorn_S2C(NetworkWriter writer, ConveyorItemBorn_S2C value)
		{
			writer.WriteVarULong(value.beltUID);
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarInt(value.itemID);
			writer.WriteFloat(value.pathDistance);
			writer.WriteBool(value.useToiletFoodLogic);
		}

		public static ConveyorBeltPhase_S2C _Read_ConveyorBeltPhase_S2C(NetworkReader reader)
		{
			return new ConveyorBeltPhase_S2C
			{
				beltUID = reader.ReadVarULong(),
				sequence = reader.ReadVarUInt(),
				serverTime = reader.ReadDouble(),
				distance = reader.ReadFloat(),
				speed = reader.ReadFloat()
			};
		}

		public static void _Write_ConveyorBeltPhase_S2C(NetworkWriter writer, ConveyorBeltPhase_S2C value)
		{
			writer.WriteVarULong(value.beltUID);
			writer.WriteVarUInt(value.sequence);
			writer.WriteDouble(value.serverTime);
			writer.WriteFloat(value.distance);
			writer.WriteFloat(value.speed);
		}

		public static ConveyorBeltState_S2C _Read_ConveyorBeltState_S2C(NetworkReader reader)
		{
			return new ConveyorBeltState_S2C
			{
				phase = _Read_ConveyorBeltPhase_S2C(reader),
				slotSpacing = reader.ReadFloat(),
				slots = _Read_System_002EUInt64_005B_005D(reader)
			};
		}

		public static ulong[] _Read_System_002EUInt64_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<ulong>();
		}

		public static void _Write_ConveyorBeltState_S2C(NetworkWriter writer, ConveyorBeltState_S2C value)
		{
			_Write_ConveyorBeltPhase_S2C(writer, value.phase);
			writer.WriteFloat(value.slotSpacing);
			_Write_System_002EUInt64_005B_005D(writer, value.slots);
		}

		public static void _Write_System_002EUInt64_005B_005D(NetworkWriter writer, ulong[] value)
		{
			writer.WriteArray(value);
		}

		public static ConveyorReturn_C2S _Read_ConveyorReturn_C2S(NetworkReader reader)
		{
			return new ConveyorReturn_C2S
			{
				requestID = reader.ReadVarULong(),
				queryOnly = reader.ReadBool(),
				takeOutUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				itemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_ConveyorReturn_C2S(NetworkWriter writer, ConveyorReturn_C2S value)
		{
			writer.WriteVarULong(value.requestID);
			writer.WriteBool(value.queryOnly);
			writer.WriteVarULong(value.takeOutUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarULong(value.itemUID);
		}

		public static ConveyorReturn_S2C _Read_ConveyorReturn_S2C(NetworkReader reader)
		{
			return new ConveyorReturn_S2C
			{
				requestID = reader.ReadVarULong(),
				isSnapshot = reader.ReadBool(),
				itemExists = reader.ReadBool(),
				heldMount = _Read_MountingPointDataNet(reader),
				takeOutUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				itemUID = reader.ReadVarULong(),
				success = reader.ReadBool(),
				mount = _Read_MountingPointDataNet(reader)
			};
		}

		public static MountingPointDataNet _Read_MountingPointDataNet(NetworkReader reader)
		{
			return new MountingPointDataNet
			{
				HaveValue = reader.ReadBool(),
				IsKinematic = reader.ReadBool(),
				IsTrigger = reader.ReadBool(),
				MountingUID = reader.ReadVarULong(),
				IsInteraction = reader.ReadBool(),
				MountingPoint = _Read_EUnitPartType(reader),
				OtherPlayerMountingPoint = _Read_EUnitPartType(reader),
				LayerName = reader.ReadString(),
				resetLocalScale = reader.ReadBool(),
				isSync = reader.ReadBool(),
				UseLocalPose = reader.ReadBool(),
				UseDrawerGrid = reader.ReadBool(),
				DrawerGridID = reader.ReadVarInt(),
				LocalPosition = reader.ReadVector3(),
				LocalRotation = reader.ReadVector3(),
				LocalScale = reader.ReadVector3(),
				SourceDrawerUID = reader.ReadVarULong(),
				BackpackOrder = reader.ReadVarUInt(),
				ServerSimulatedDrop = reader.ReadBool(),
				IgnoreCampusTraffic = reader.ReadBool()
			};
		}

		public static EUnitPartType _Read_EUnitPartType(NetworkReader reader)
		{
			return (EUnitPartType)reader.ReadVarInt();
		}

		public static void _Write_ConveyorReturn_S2C(NetworkWriter writer, ConveyorReturn_S2C value)
		{
			writer.WriteVarULong(value.requestID);
			writer.WriteBool(value.isSnapshot);
			writer.WriteBool(value.itemExists);
			_Write_MountingPointDataNet(writer, value.heldMount);
			writer.WriteVarULong(value.takeOutUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarULong(value.itemUID);
			writer.WriteBool(value.success);
			_Write_MountingPointDataNet(writer, value.mount);
		}

		public static void _Write_MountingPointDataNet(NetworkWriter writer, MountingPointDataNet value)
		{
			writer.WriteBool(value.HaveValue);
			writer.WriteBool(value.IsKinematic);
			writer.WriteBool(value.IsTrigger);
			writer.WriteVarULong(value.MountingUID);
			writer.WriteBool(value.IsInteraction);
			_Write_EUnitPartType(writer, value.MountingPoint);
			_Write_EUnitPartType(writer, value.OtherPlayerMountingPoint);
			writer.WriteString(value.LayerName);
			writer.WriteBool(value.resetLocalScale);
			writer.WriteBool(value.isSync);
			writer.WriteBool(value.UseLocalPose);
			writer.WriteBool(value.UseDrawerGrid);
			writer.WriteVarInt(value.DrawerGridID);
			writer.WriteVector3(value.LocalPosition);
			writer.WriteVector3(value.LocalRotation);
			writer.WriteVector3(value.LocalScale);
			writer.WriteVarULong(value.SourceDrawerUID);
			writer.WriteVarUInt(value.BackpackOrder);
			writer.WriteBool(value.ServerSimulatedDrop);
			writer.WriteBool(value.IgnoreCampusTraffic);
		}

		public static void _Write_EUnitPartType(NetworkWriter writer, EUnitPartType value)
		{
			writer.WriteVarInt((int)value);
		}

		public static ChangeAnimCrossFadeMessageRequest_C2S _Read_ChangeAnimCrossFadeMessageRequest_C2S(NetworkReader reader)
		{
			return new ChangeAnimCrossFadeMessageRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				stateID = reader.ReadString(),
				duration = reader.ReadFloat()
			};
		}

		public static void _Write_ChangeAnimCrossFadeMessageRequest_C2S(NetworkWriter writer, ChangeAnimCrossFadeMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteString(value.stateID);
			writer.WriteFloat(value.duration);
		}

		public static ChangeAnimCrossFadeMessageResponse_S2C _Read_ChangeAnimCrossFadeMessageResponse_S2C(NetworkReader reader)
		{
			return new ChangeAnimCrossFadeMessageResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				stateID = reader.ReadString(),
				duration = reader.ReadFloat()
			};
		}

		public static void _Write_ChangeAnimCrossFadeMessageResponse_S2C(NetworkWriter writer, ChangeAnimCrossFadeMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteString(value.stateID);
			writer.WriteFloat(value.duration);
		}

		public static ChangeAnimSpeedMessageRequest_C2S _Read_ChangeAnimSpeedMessageRequest_C2S(NetworkReader reader)
		{
			return new ChangeAnimSpeedMessageRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				animSpeed = reader.ReadFloat()
			};
		}

		public static void _Write_ChangeAnimSpeedMessageRequest_C2S(NetworkWriter writer, ChangeAnimSpeedMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteFloat(value.animSpeed);
		}

		public static ChangeAnimSpeedMessageResponse_S2C _Read_ChangeAnimSpeedMessageResponse_S2C(NetworkReader reader)
		{
			return new ChangeAnimSpeedMessageResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				animSpeed = reader.ReadFloat()
			};
		}

		public static void _Write_ChangeAnimSpeedMessageResponse_S2C(NetworkWriter writer, ChangeAnimSpeedMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteFloat(value.animSpeed);
		}

		public static BalloonPrepare_C2S _Read_BalloonPrepare_C2S(NetworkReader reader)
		{
			return new BalloonPrepare_C2S
			{
				press = reader.ReadVarUInt()
			};
		}

		public static void _Write_BalloonPrepare_C2S(NetworkWriter writer, BalloonPrepare_C2S value)
		{
			writer.WriteVarUInt(value.press);
		}

		public static BalloonBlowResult_C2S _Read_BalloonBlowResult_C2S(NetworkReader reader)
		{
			return new BalloonBlowResult_C2S
			{
				state = reader.ReadBalloonBlowState()
			};
		}

		public static void _Write_BalloonBlowResult_C2S(NetworkWriter writer, BalloonBlowResult_C2S value)
		{
			writer.WriteBalloonBlowState(value.state);
		}

		public static BalloonLaunch_C2S _Read_BalloonLaunch_C2S(NetworkReader reader)
		{
			return new BalloonLaunch_C2S
			{
				launch = _Read_BalloonLaunch_S2C(reader),
				chargeStage = reader.ReadVarInt()
			};
		}

		public static BalloonLaunch_S2C _Read_BalloonLaunch_S2C(NetworkReader reader)
		{
			return new BalloonLaunch_S2C
			{
				balloonUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				direction = reader.ReadVector3(),
				rootScale = reader.ReadVector3(),
				speed = reader.ReadFloat(),
				duration = reader.ReadFloat(),
				releaseScale = reader.ReadFloat(),
				animationState = reader.ReadVarInt(),
				animationTime = reader.ReadFloat(),
				sentAt = reader.ReadDouble(),
				turnDirections = _Read_UnityEngine_002EVector3_005B_005D(reader),
				turnIntervals = _Read_System_002ESingle_005B_005D(reader),
				turnSpeed = reader.ReadFloat(),
				deflateSpeed = reader.ReadFloat()
			};
		}

		public static Vector3[] _Read_UnityEngine_002EVector3_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<Vector3>();
		}

		public static float[] _Read_System_002ESingle_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<float>();
		}

		public static void _Write_BalloonLaunch_C2S(NetworkWriter writer, BalloonLaunch_C2S value)
		{
			_Write_BalloonLaunch_S2C(writer, value.launch);
			writer.WriteVarInt(value.chargeStage);
		}

		public static void _Write_BalloonLaunch_S2C(NetworkWriter writer, BalloonLaunch_S2C value)
		{
			writer.WriteVarULong(value.balloonUID);
			writer.WriteVector3(value.position);
			writer.WriteVector3(value.direction);
			writer.WriteVector3(value.rootScale);
			writer.WriteFloat(value.speed);
			writer.WriteFloat(value.duration);
			writer.WriteFloat(value.releaseScale);
			writer.WriteVarInt(value.animationState);
			writer.WriteFloat(value.animationTime);
			writer.WriteDouble(value.sentAt);
			_Write_UnityEngine_002EVector3_005B_005D(writer, value.turnDirections);
			_Write_System_002ESingle_005B_005D(writer, value.turnIntervals);
			writer.WriteFloat(value.turnSpeed);
			writer.WriteFloat(value.deflateSpeed);
		}

		public static void _Write_UnityEngine_002EVector3_005B_005D(NetworkWriter writer, Vector3[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_System_002ESingle_005B_005D(NetworkWriter writer, float[] value)
		{
			writer.WriteArray(value);
		}

		public static BalloonFlight_C2S _Read_BalloonFlight_C2S(NetworkReader reader)
		{
			return new BalloonFlight_C2S
			{
				state = reader.ReadBalloonFlightState()
			};
		}

		public static void _Write_BalloonFlight_C2S(NetworkWriter writer, BalloonFlight_C2S value)
		{
			writer.WriteBalloonFlightState(value.state);
		}

		public static BalloonBurst_C2S _Read_BalloonBurst_C2S(NetworkReader reader)
		{
			return new BalloonBurst_C2S
			{
				burst = _Read_BalloonBurst_S2C(reader)
			};
		}

		public static BalloonBurst_S2C _Read_BalloonBurst_S2C(NetworkReader reader)
		{
			return new BalloonBurst_S2C
			{
				balloonUID = reader.ReadVarULong(),
				hitUnitUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				chargeStage = reader.ReadVarInt()
			};
		}

		public static void _Write_BalloonBurst_C2S(NetworkWriter writer, BalloonBurst_C2S value)
		{
			_Write_BalloonBurst_S2C(writer, value.burst);
		}

		public static void _Write_BalloonBurst_S2C(NetworkWriter writer, BalloonBurst_S2C value)
		{
			writer.WriteVarULong(value.balloonUID);
			writer.WriteVarULong(value.hitUnitUID);
			writer.WriteVector3(value.position);
			writer.WriteVarInt(value.chargeStage);
		}

		public static BananaPeel_C2S _Read_BananaPeel_C2S(NetworkReader reader)
		{
			return new BananaPeel_C2S
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BananaPeel_C2S(NetworkWriter writer, BananaPeel_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
		}

		public static BananaPeeled_S2C _Read_BananaPeeled_S2C(NetworkReader reader)
		{
			return new BananaPeeled_S2C
			{
				itemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BananaPeeled_S2C(NetworkWriter writer, BananaPeeled_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
		}

		public static BananaSlip_S2C _Read_BananaSlip_S2C(NetworkReader reader)
		{
			return new BananaSlip_S2C
			{
				playerUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BananaSlip_S2C(NetworkWriter writer, BananaSlip_S2C value)
		{
			writer.WriteVarULong(value.playerUID);
		}

		public static BananaHazard_S2C _Read_BananaHazard_S2C(NetworkReader reader)
		{
			return new BananaHazard_S2C
			{
				itemUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt(),
				position = reader.ReadVector3()
			};
		}

		public static void _Write_BananaHazard_S2C(NetworkWriter writer, BananaHazard_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarUInt(value.version);
			writer.WriteVector3(value.position);
		}

		public static BananaStep_C2S _Read_BananaStep_C2S(NetworkReader reader)
		{
			return new BananaStep_C2S
			{
				itemUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt()
			};
		}

		public static void _Write_BananaStep_C2S(NetworkWriter writer, BananaStep_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarUInt(value.version);
		}

		public static BlackboardWritingRequest_C2S _Read_BlackboardWritingRequest_C2S(NetworkReader reader)
		{
			return new BlackboardWritingRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				session = reader.ReadVarUInt(),
				sequence = reader.ReadVarUInt(),
				progress = reader.ReadFloat(),
				writing = reader.ReadBool(),
				progressOnly = reader.ReadBool()
			};
		}

		public static void _Write_BlackboardWritingRequest_C2S(NetworkWriter writer, BlackboardWritingRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarUInt(value.session);
			writer.WriteVarUInt(value.sequence);
			writer.WriteFloat(value.progress);
			writer.WriteBool(value.writing);
			writer.WriteBool(value.progressOnly);
		}

		public static BlackboardWritingQuery_C2S _Read_BlackboardWritingQuery_C2S(NetworkReader reader)
		{
			return new BlackboardWritingQuery_C2S
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BlackboardWritingQuery_C2S(NetworkWriter writer, BlackboardWritingQuery_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static BlackboardWritingState_S2C _Read_BlackboardWritingState_S2C(NetworkReader reader)
		{
			return new BlackboardWritingState_S2C
			{
				unitUID = reader.ReadVarULong(),
				writerUID = reader.ReadVarULong(),
				revision = reader.ReadVarUInt(),
				sequence = reader.ReadVarUInt(),
				progress = reader.ReadFloat(),
				fadeStartedAt = reader.ReadDouble(),
				progressOnly = reader.ReadBool()
			};
		}

		public static void _Write_BlackboardWritingState_S2C(NetworkWriter writer, BlackboardWritingState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarULong(value.writerUID);
			writer.WriteVarUInt(value.revision);
			writer.WriteVarUInt(value.sequence);
			writer.WriteFloat(value.progress);
			writer.WriteDouble(value.fadeStartedAt);
			writer.WriteBool(value.progressOnly);
		}

		public static CampusDelivery_S2C _Read_CampusDelivery_S2C(NetworkReader reader)
		{
			return new CampusDelivery_S2C
			{
				teleport = _Read_UnitTeleportPositionMessageResponse_S2C(reader),
				items = _Read_CampusDeliveryItem_005B_005D(reader),
				score = reader.ReadFloat(),
				studentVictory = reader.ReadBool()
			};
		}

		public static UnitTeleportPositionMessageResponse_S2C _Read_UnitTeleportPositionMessageResponse_S2C(NetworkReader reader)
		{
			return new UnitTeleportPositionMessageResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				rotation = reader.ReadVector3(),
				floor = reader.ReadVarInt()
			};
		}

		public static CampusDeliveryItem[] _Read_CampusDeliveryItem_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<CampusDeliveryItem>();
		}

		public static CampusDeliveryItem _Read_CampusDeliveryItem(NetworkReader reader)
		{
			return new CampusDeliveryItem
			{
				id = reader.ReadVarInt(),
				points = reader.ReadVarInt()
			};
		}

		public static void _Write_CampusDelivery_S2C(NetworkWriter writer, CampusDelivery_S2C value)
		{
			_Write_UnitTeleportPositionMessageResponse_S2C(writer, value.teleport);
			_Write_CampusDeliveryItem_005B_005D(writer, value.items);
			writer.WriteFloat(value.score);
			writer.WriteBool(value.studentVictory);
		}

		public static void _Write_UnitTeleportPositionMessageResponse_S2C(NetworkWriter writer, UnitTeleportPositionMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVector3(value.position);
			writer.WriteVector3(value.rotation);
			writer.WriteVarInt(value.floor);
		}

		public static void _Write_CampusDeliveryItem_005B_005D(NetworkWriter writer, CampusDeliveryItem[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_CampusDeliveryItem(NetworkWriter writer, CampusDeliveryItem value)
		{
			writer.WriteVarInt(value.id);
			writer.WriteVarInt(value.points);
		}

		public static CampusSpeakerQuery_C2S _Read_CampusSpeakerQuery_C2S(NetworkReader reader)
		{
			return new CampusSpeakerQuery_C2S
			{
				itemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_CampusSpeakerQuery_C2S(NetworkWriter writer, CampusSpeakerQuery_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
		}

		public static CampusSpeakerState_S2C _Read_CampusSpeakerState_S2C(NetworkReader reader)
		{
			return new CampusSpeakerState_S2C
			{
				itemUID = reader.ReadVarULong(),
				secondTrack = reader.ReadBool(),
				playing = reader.ReadBool(),
				startedAt = reader.ReadDouble()
			};
		}

		public static void _Write_CampusSpeakerState_S2C(NetworkWriter writer, CampusSpeakerState_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteBool(value.secondTrack);
			writer.WriteBool(value.playing);
			writer.WriteDouble(value.startedAt);
		}

		public static CampusGateSet_C2S _Read_CampusGateSet_C2S(NetworkReader reader)
		{
			return new CampusGateSet_C2S
			{
				layoutUID = reader.ReadVarULong(),
				revision = reader.ReadVarUInt(),
				open = reader.ReadBool(),
				hitPoint = reader.ReadVector3()
			};
		}

		public static void _Write_CampusGateSet_C2S(NetworkWriter writer, CampusGateSet_C2S value)
		{
			writer.WriteVarULong(value.layoutUID);
			writer.WriteVarUInt(value.revision);
			writer.WriteBool(value.open);
			writer.WriteVector3(value.hitPoint);
		}

		public static CampusGateQuery_C2S _Read_CampusGateQuery_C2S(NetworkReader reader)
		{
			return new CampusGateQuery_C2S
			{
				layoutUID = reader.ReadVarULong()
			};
		}

		public static void _Write_CampusGateQuery_C2S(NetworkWriter writer, CampusGateQuery_C2S value)
		{
			writer.WriteVarULong(value.layoutUID);
		}

		public static CampusGateState_S2C _Read_CampusGateState_S2C(NetworkReader reader)
		{
			return new CampusGateState_S2C
			{
				layoutUID = reader.ReadVarULong(),
				revision = reader.ReadVarUInt(),
				open = reader.ReadBool(),
				paused = reader.ReadBool(),
				startedAt = reader.ReadDouble(),
				startProgress = reader.ReadFloat()
			};
		}

		public static void _Write_CampusGateState_S2C(NetworkWriter writer, CampusGateState_S2C value)
		{
			writer.WriteVarULong(value.layoutUID);
			writer.WriteVarUInt(value.revision);
			writer.WriteBool(value.open);
			writer.WriteBool(value.paused);
			writer.WriteDouble(value.startedAt);
			writer.WriteFloat(value.startProgress);
		}

		public static ClassroomBackDoorToggle_C2S _Read_ClassroomBackDoorToggle_C2S(NetworkReader reader)
		{
			return new ClassroomBackDoorToggle_C2S
			{
				unitUID = reader.ReadVarULong(),
				open = reader.ReadBool(),
				hitPoint = reader.ReadVector3()
			};
		}

		public static void _Write_ClassroomBackDoorToggle_C2S(NetworkWriter writer, ClassroomBackDoorToggle_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.open);
			writer.WriteVector3(value.hitPoint);
		}

		public static ClassroomBackDoorQuery_C2S _Read_ClassroomBackDoorQuery_C2S(NetworkReader reader)
		{
			return new ClassroomBackDoorQuery_C2S
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_ClassroomBackDoorQuery_C2S(NetworkWriter writer, ClassroomBackDoorQuery_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static ClassroomBackDoorState_S2C _Read_ClassroomBackDoorState_S2C(NetworkReader reader)
		{
			return new ClassroomBackDoorState_S2C
			{
				unitUID = reader.ReadVarULong(),
				open = reader.ReadBool(),
				instant = reader.ReadBool()
			};
		}

		public static void _Write_ClassroomBackDoorState_S2C(NetworkWriter writer, ClassroomBackDoorState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.open);
			writer.WriteBool(value.instant);
		}

		public static TrickCountChangeMessageRequest_C2S _Read_TrickCountChangeMessageRequest_C2S(NetworkReader reader)
		{
			return new TrickCountChangeMessageRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				changedCount = reader.ReadFloat(),
				sourceLayoutUID = reader.ReadVarULong(),
				radioExerciseQuestion = reader.ReadVarInt()
			};
		}

		public static void _Write_TrickCountChangeMessageRequest_C2S(NetworkWriter writer, TrickCountChangeMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteFloat(value.changedCount);
			writer.WriteVarULong(value.sourceLayoutUID);
			writer.WriteVarInt(value.radioExerciseQuestion);
		}

		public static TrickCountChangeMessageResponse_S2C _Read_TrickCountChangeMessageResponse_S2C(NetworkReader reader)
		{
			return new TrickCountChangeMessageResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				changedCount = reader.ReadFloat(),
				phaseSequence = reader.ReadVarUInt(),
				playgroundMusic = reader.ReadBool(),
				radioExerciseShowtimeTick = reader.ReadBool(),
				radioExerciseQuestion = reader.ReadVarInt(),
				sourceLayoutUID = reader.ReadVarULong()
			};
		}

		public static void _Write_TrickCountChangeMessageResponse_S2C(NetworkWriter writer, TrickCountChangeMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteFloat(value.changedCount);
			writer.WriteVarUInt(value.phaseSequence);
			writer.WriteBool(value.playgroundMusic);
			writer.WriteBool(value.radioExerciseShowtimeTick);
			writer.WriteVarInt(value.radioExerciseQuestion);
			writer.WriteVarULong(value.sourceLayoutUID);
		}

		public static RadioExerciseItemDropped_S2C _Read_RadioExerciseItemDropped_S2C(NetworkReader reader)
		{
			return new RadioExerciseItemDropped_S2C
			{
				itemUID = reader.ReadVarULong(),
				phaseSequence = reader.ReadVarUInt()
			};
		}

		public static void _Write_RadioExerciseItemDropped_S2C(NetworkWriter writer, RadioExerciseItemDropped_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarUInt(value.phaseSequence);
		}

		public static RadioExerciseRewardQuery_C2S _Read_RadioExerciseRewardQuery_C2S(NetworkReader reader)
		{
			return new RadioExerciseRewardQuery_C2S
			{
				layoutUID = reader.ReadVarULong(),
				phaseSequence = reader.ReadVarUInt(),
				question = reader.ReadVarInt()
			};
		}

		public static void _Write_RadioExerciseRewardQuery_C2S(NetworkWriter writer, RadioExerciseRewardQuery_C2S value)
		{
			writer.WriteVarULong(value.layoutUID);
			writer.WriteVarUInt(value.phaseSequence);
			writer.WriteVarInt(value.question);
		}

		public static RadioExerciseRewardOffer_S2C _Read_RadioExerciseRewardOffer_S2C(NetworkReader reader)
		{
			return new RadioExerciseRewardOffer_S2C
			{
				layoutUID = reader.ReadVarULong(),
				phaseSequence = reader.ReadVarUInt(),
				requestedQuestion = reader.ReadVarInt(),
				question = reader.ReadVarInt(),
				itemID = reader.ReadVarInt()
			};
		}

		public static void _Write_RadioExerciseRewardOffer_S2C(NetworkWriter writer, RadioExerciseRewardOffer_S2C value)
		{
			writer.WriteVarULong(value.layoutUID);
			writer.WriteVarUInt(value.phaseSequence);
			writer.WriteVarInt(value.requestedQuestion);
			writer.WriteVarInt(value.question);
			writer.WriteVarInt(value.itemID);
		}

		public static ForceChangeIndentifyMessageRequest_C2S _Read_ForceChangeIndentifyMessageRequest_C2S(NetworkReader reader)
		{
			return new ForceChangeIndentifyMessageRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				isTeacher = reader.ReadBool(),
				position = reader.ReadVector3()
			};
		}

		public static void _Write_ForceChangeIndentifyMessageRequest_C2S(NetworkWriter writer, ForceChangeIndentifyMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.isTeacher);
			writer.WriteVector3(value.position);
		}

		public static ForceChangeIndentifyMessageResponse_S2C _Read_ForceChangeIndentifyMessageResponse_S2C(NetworkReader reader)
		{
			return new ForceChangeIndentifyMessageResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				isTeacher = reader.ReadBool(),
				position = reader.ReadVector3()
			};
		}

		public static void _Write_ForceChangeIndentifyMessageResponse_S2C(NetworkWriter writer, ForceChangeIndentifyMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.isTeacher);
			writer.WriteVector3(value.position);
		}

		public static StartClassMessageRequest_C2S _Read_StartClassMessageRequest_C2S(NetworkReader reader)
		{
			return new StartClassMessageRequest_C2S
			{
				ringUID = reader.ReadVarULong()
			};
		}

		public static void _Write_StartClassMessageRequest_C2S(NetworkWriter writer, StartClassMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.ringUID);
		}

		public static ClassroomStateChangeMessageRequest_C2S _Read_ClassroomStateChangeMessageRequest_C2S(NetworkReader reader)
		{
			return new ClassroomStateChangeMessageRequest_C2S
			{
				state = _Read_EClassroomState(reader)
			};
		}

		public static EClassroomState _Read_EClassroomState(NetworkReader reader)
		{
			return (EClassroomState)reader.ReadVarInt();
		}

		public static void _Write_ClassroomStateChangeMessageRequest_C2S(NetworkWriter writer, ClassroomStateChangeMessageRequest_C2S value)
		{
			_Write_EClassroomState(writer, value.state);
		}

		public static void _Write_EClassroomState(NetworkWriter writer, EClassroomState value)
		{
			writer.WriteVarInt((int)value);
		}

		public static ClassroomStateChangeMessageResponse_S2C _Read_ClassroomStateChangeMessageResponse_S2C(NetworkReader reader)
		{
			return new ClassroomStateChangeMessageResponse_S2C
			{
				state = _Read_EClassroomState(reader),
				clock = _Read_ClassroomPhaseClock(reader),
				debugUseTargetScore1000 = reader.ReadBool(),
				currentFloor = reader.ReadVarInt(),
				ringUID = reader.ReadVarULong(),
				studentBodyMeshes = _Read_System_002ECollections_002EGeneric_002EList_00601_003CStudentBodyMeshData_003E(reader)
			};
		}

		public static ClassroomPhaseClock _Read_ClassroomPhaseClock(NetworkReader reader)
		{
			return new ClassroomPhaseClock
			{
				sequence = reader.ReadVarUInt(),
				revision = reader.ReadVarUInt(),
				seekSequence = reader.ReadVarUInt(),
				anchorTime = reader.ReadDouble(),
				elapsedAtAnchor = reader.ReadDouble(),
				duration = reader.ReadFloat(),
				paused = reader.ReadBool()
			};
		}

		public static List<StudentBodyMeshData> _Read_System_002ECollections_002EGeneric_002EList_00601_003CStudentBodyMeshData_003E(NetworkReader reader)
		{
			return reader.ReadList<StudentBodyMeshData>();
		}

		public static StudentBodyMeshData _Read_StudentBodyMeshData(NetworkReader reader)
		{
			return new StudentBodyMeshData
			{
				unitUID = reader.ReadVarULong(),
				bodyMeshIndex = reader.ReadVarInt()
			};
		}

		public static void _Write_ClassroomStateChangeMessageResponse_S2C(NetworkWriter writer, ClassroomStateChangeMessageResponse_S2C value)
		{
			_Write_EClassroomState(writer, value.state);
			_Write_ClassroomPhaseClock(writer, value.clock);
			writer.WriteBool(value.debugUseTargetScore1000);
			writer.WriteVarInt(value.currentFloor);
			writer.WriteVarULong(value.ringUID);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CStudentBodyMeshData_003E(writer, value.studentBodyMeshes);
		}

		public static void _Write_ClassroomPhaseClock(NetworkWriter writer, ClassroomPhaseClock value)
		{
			writer.WriteVarUInt(value.sequence);
			writer.WriteVarUInt(value.revision);
			writer.WriteVarUInt(value.seekSequence);
			writer.WriteDouble(value.anchorTime);
			writer.WriteDouble(value.elapsedAtAnchor);
			writer.WriteFloat(value.duration);
			writer.WriteBool(value.paused);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CStudentBodyMeshData_003E(NetworkWriter writer, List<StudentBodyMeshData> value)
		{
			writer.WriteList(value);
		}

		public static void _Write_StudentBodyMeshData(NetworkWriter writer, StudentBodyMeshData value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarInt(value.bodyMeshIndex);
		}

		public static CaughtStudents_S2C _Read_CaughtStudents_S2C(NetworkReader reader)
		{
			return new CaughtStudents_S2C
			{
				studentUIDs = _Read_System_002EUInt64_005B_005D(reader)
			};
		}

		public static void _Write_CaughtStudents_S2C(NetworkWriter writer, CaughtStudents_S2C value)
		{
			_Write_System_002EUInt64_005B_005D(writer, value.studentUIDs);
		}

		public static ClassSettingCreatedMessageResponse_S2C _Read_ClassSettingCreatedMessageResponse_S2C(NetworkReader reader)
		{
			return new ClassSettingCreatedMessageResponse_S2C
			{
				settingUID = reader.ReadVarULong(),
				offset = reader.ReadVarInt(),
				total = reader.ReadVarInt(),
				entries = _Read_System_002ECollections_002EGeneric_002EList_00601_003CClassroomUnitSpawn_003E(reader)
			};
		}

		public static List<ClassroomUnitSpawn> _Read_System_002ECollections_002EGeneric_002EList_00601_003CClassroomUnitSpawn_003E(NetworkReader reader)
		{
			return reader.ReadList<ClassroomUnitSpawn>();
		}

		public static void _Write_ClassSettingCreatedMessageResponse_S2C(NetworkWriter writer, ClassSettingCreatedMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.settingUID);
			writer.WriteVarInt(value.offset);
			writer.WriteVarInt(value.total);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CClassroomUnitSpawn_003E(writer, value.entries);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CClassroomUnitSpawn_003E(NetworkWriter writer, List<ClassroomUnitSpawn> value)
		{
			writer.WriteList(value);
		}

		public static ClassEndMessageResponse_S2C _Read_ClassEndMessageResponse_S2C(NetworkReader reader)
		{
			return new ClassEndMessageResponse_S2C
			{
				isTeacherWin = reader.ReadBool(),
				isRadioExercise = reader.ReadBool(),
				studentScore = reader.ReadFloat(),
				studentTargetScore = reader.ReadFloat(),
				teacherScore = reader.ReadVarInt(),
				studentCount = reader.ReadVarInt(),
				playerScores = _Read_ClassFinishPlayerScore_005B_005D(reader)
			};
		}

		public static ClassFinishPlayerScore[] _Read_ClassFinishPlayerScore_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<ClassFinishPlayerScore>();
		}

		public static ClassFinishPlayerScore _Read_ClassFinishPlayerScore(NetworkReader reader)
		{
			return new ClassFinishPlayerScore
			{
				uid = reader.ReadVarULong(),
				steamID = reader.ReadVarULong(),
				playerName = reader.ReadString(),
				isTeacher = reader.ReadBool(),
				score = reader.ReadFloat()
			};
		}

		public static void _Write_ClassEndMessageResponse_S2C(NetworkWriter writer, ClassEndMessageResponse_S2C value)
		{
			writer.WriteBool(value.isTeacherWin);
			writer.WriteBool(value.isRadioExercise);
			writer.WriteFloat(value.studentScore);
			writer.WriteFloat(value.studentTargetScore);
			writer.WriteVarInt(value.teacherScore);
			writer.WriteVarInt(value.studentCount);
			_Write_ClassFinishPlayerScore_005B_005D(writer, value.playerScores);
		}

		public static void _Write_ClassFinishPlayerScore_005B_005D(NetworkWriter writer, ClassFinishPlayerScore[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_ClassFinishPlayerScore(NetworkWriter writer, ClassFinishPlayerScore value)
		{
			writer.WriteVarULong(value.uid);
			writer.WriteVarULong(value.steamID);
			writer.WriteString(value.playerName);
			writer.WriteBool(value.isTeacher);
			writer.WriteFloat(value.score);
		}

		public static MechanismUses_S2C _Read_MechanismUses_S2C(NetworkReader reader)
		{
			return new MechanismUses_S2C
			{
				uses = reader.ReadVarInt(),
				grants = reader.ReadVarInt()
			};
		}

		public static void _Write_MechanismUses_S2C(NetworkWriter writer, MechanismUses_S2C value)
		{
			writer.WriteVarInt(value.uses);
			writer.WriteVarInt(value.grants);
		}

		public static MechanismActivatedTips_S2C _Read_MechanismActivatedTips_S2C(NetworkReader reader)
		{
			return new MechanismActivatedTips_S2C
			{
				remainingUses = reader.ReadVarInt(),
				nextGrantTrickPercent = reader.ReadFloat()
			};
		}

		public static void _Write_MechanismActivatedTips_S2C(NetworkWriter writer, MechanismActivatedTips_S2C value)
		{
			writer.WriteVarInt(value.remainingUses);
			writer.WriteFloat(value.nextGrantTrickPercent);
		}

		public static MechanismActivatedTipsToStudent_S2C _Read_MechanismActivatedTipsToStudent_S2C(NetworkReader reader)
		{
			return new MechanismActivatedTipsToStudent_S2C
			{
				activedMechanism = reader.ReadVarInt()
			};
		}

		public static void _Write_MechanismActivatedTipsToStudent_S2C(NetworkWriter writer, MechanismActivatedTipsToStudent_S2C value)
		{
			writer.WriteVarInt(value.activedMechanism);
		}

		public static ActivateSurveillanceCamera_C2S _Read_ActivateSurveillanceCamera_C2S(NetworkReader reader)
		{
			return new ActivateSurveillanceCamera_C2S
			{
				cameraUID = reader.ReadVarULong(),
				hitPoint = reader.ReadVector3()
			};
		}

		public static void _Write_ActivateSurveillanceCamera_C2S(NetworkWriter writer, ActivateSurveillanceCamera_C2S value)
		{
			writer.WriteVarULong(value.cameraUID);
			writer.WriteVector3(value.hitPoint);
		}

		public static LoadTableSettingSceneResponse_S2C _Read_LoadTableSettingSceneResponse_S2C(NetworkReader reader)
		{
			return new LoadTableSettingSceneResponse_S2C
			{
				bookSubject = _Read_EBookSubject(reader),
				scenePath = reader.ReadString(),
				dataNet = _Read_UnitDataNet(reader),
				radioExerciseChartId = reader.ReadVarInt()
			};
		}

		public static EBookSubject _Read_EBookSubject(NetworkReader reader)
		{
			return (EBookSubject)NetworkReaderExtensions.ReadByte(reader);
		}

		public static UnitDataNet _Read_UnitDataNet(NetworkReader reader)
		{
			return new UnitDataNet
			{
				PliersCarrierUID = reader.ReadVarULong(),
				PliersItemUID = reader.ReadVarULong(),
				PliersUsesCompleted = reader.ReadVarInt(),
				DrawerReturnMount = _Read_MountingPointDataNet(reader),
				ExamItem = _Read_ExamItemNet(reader),
				ExamPaperCompletedQuestions = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(reader),
				ExamPaperStudentUID = reader.ReadVarULong(),
				ExamPaperRevision = reader.ReadVarUInt(),
				HotPotPlate = _Read_HotPotPlateNet(reader),
				ToiletClogged = reader.ReadBool(),
				ToiletSitterUID = reader.ReadVarULong(),
				ToiletDoorOpen = reader.ReadBool(),
				ToiletDoorInitialized = reader.ReadBool(),
				UseToiletFoodLogic = reader.ReadBool(),
				ToiletFoodLeftovers = reader.ReadBool(),
				ToiletFlushItems = _Read_ToiletFlushItemNet_005B_005D(reader),
				ToiletFlushPauseTime = reader.ReadDouble(),
				HotPotIngredient = _Read_HotPotIngredientNet(reader),
				ID = reader.ReadVarInt(),
				UID = reader.ReadVarULong(),
				Position = reader.ReadVector3(),
				Rotation = reader.ReadVector3(),
				BornPosition = reader.ReadVector3(),
				UnitCurState = reader.ReadVarInt(),
				IsCrawling = reader.ReadBool(),
				IsInteraction = reader.ReadBool(),
				MountingPointNet = _Read_MountingPointDataNet(reader),
				SourceConveyorUID = reader.ReadVarULong(),
				Name = reader.ReadString(),
				SteamID = reader.ReadVarULong(),
				FromPool = reader.ReadBool(),
				HasArrivedFloor = reader.ReadBool(),
				LastArrivedFloor = reader.ReadVarInt(),
				BodyMeshIndex = reader.ReadVarInt(),
				CreaterItemID = reader.ReadVarInt(),
				CreaterUID = reader.ReadVarULong(),
				ProjectileUnitUID = reader.ReadVarULong(),
				ShootForward = reader.ReadVector3(),
				ShootSpeed = reader.ReadFloat(),
				EffectDuration = reader.ReadFloat(),
				IgnoreSync = reader.ReadBool(),
				ActOnUnit = reader.ReadBool(),
				BalloonRounds = reader.ReadVarInt(),
				FoodOpened = reader.ReadBool(),
				FoodBitesTaken = reader.ReadVarInt(),
				BookSubject = _Read_EBookSubject(reader),
				BookPage = reader.ReadVarInt(),
				BananaPeeled = reader.ReadBool(),
				BananaThrown = reader.ReadBool(),
				TeachingPlanReading = reader.ReadBool(),
				FlashlightOn = reader.ReadBool(),
				IsInvisible = reader.ReadBool(),
				IsCloakRescuing = reader.ReadBool(),
				WaitingForTeacherPlacement = reader.ReadBool(),
				InvisibilityPotionEndsAt = reader.ReadDouble(),
				SpeedPotion = _Read_SpeedPotionState(reader),
				ShrinkPotionEndsAt = reader.ReadDouble()
			};
		}

		public static ExamItemNet _Read_ExamItemNet(NetworkReader reader)
		{
			return new ExamItemNet
			{
				Initialized = reader.ReadBool(),
				Folded = reader.ReadBool(),
				RemainingUses = reader.ReadVarInt(),
				Revision = reader.ReadVarUInt()
			};
		}

		public static List<int> _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(NetworkReader reader)
		{
			return reader.ReadList<int>();
		}

		public static HotPotPlateNet _Read_HotPotPlateNet(NetworkReader reader)
		{
			return new HotPotPlateNet
			{
				Initialized = reader.ReadBool(),
				Consumed = reader.ReadBool(),
				HolderUID = reader.ReadVarULong(),
				Version = reader.ReadVarUInt(),
				SourceMount = _Read_MountingPointDataNet(reader),
				Mount = _Read_MountingPointDataNet(reader),
				Flight = _Read_HotPotThrowNet(reader)
			};
		}

		public static HotPotThrowNet _Read_HotPotThrowNet(NetworkReader reader)
		{
			return new HotPotThrowNet
			{
				ThrowerUID = reader.ReadVarULong(),
				TargetUID = reader.ReadVarULong(),
				Destination = reader.ReadVector3(),
				StartRotation = reader.ReadVector3(),
				Duration = reader.ReadFloat(),
				StartedAt = reader.ReadDouble()
			};
		}

		public static ToiletFlushItemNet[] _Read_ToiletFlushItemNet_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<ToiletFlushItemNet>();
		}

		public static ToiletFlushItemNet _Read_ToiletFlushItemNet(NetworkReader reader)
		{
			return new ToiletFlushItemNet
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				mountingPoint = _Read_MountingPointDataNet(reader),
				flushEndTime = reader.ReadDouble()
			};
		}

		public static HotPotIngredientNet _Read_HotPotIngredientNet(NetworkReader reader)
		{
			return new HotPotIngredientNet
			{
				Initialized = reader.ReadBool(),
				Cooked = reader.ReadBool(),
				InPot = reader.ReadBool(),
				Consumed = reader.ReadBool(),
				PotUID = reader.ReadVarULong(),
				HolderUID = reader.ReadVarULong(),
				SourceDrawerUID = reader.ReadVarULong(),
				SourceMount = _Read_MountingPointDataNet(reader),
				Mount = _Read_MountingPointDataNet(reader),
				CookedSeconds = reader.ReadFloat(),
				CookingStartedAt = reader.ReadDouble(),
				PotPosition = reader.ReadVector3(),
				MotionTimeOffset = reader.ReadFloat(),
				PotYaw = reader.ReadFloat(),
				RemainingDurability = reader.ReadFloat(),
				Version = reader.ReadVarUInt(),
				WorldScale = reader.ReadVector3()
			};
		}

		public static SpeedPotionState _Read_SpeedPotionState(NetworkReader reader)
		{
			return new SpeedPotionState
			{
				SpeedIncrease = reader.ReadFloat(),
				EndsAt = reader.ReadDouble()
			};
		}

		public static void _Write_LoadTableSettingSceneResponse_S2C(NetworkWriter writer, LoadTableSettingSceneResponse_S2C value)
		{
			_Write_EBookSubject(writer, value.bookSubject);
			writer.WriteString(value.scenePath);
			_Write_UnitDataNet(writer, value.dataNet);
			writer.WriteVarInt(value.radioExerciseChartId);
		}

		public static void _Write_EBookSubject(NetworkWriter writer, EBookSubject value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static void _Write_UnitDataNet(NetworkWriter writer, UnitDataNet value)
		{
			writer.WriteVarULong(value.PliersCarrierUID);
			writer.WriteVarULong(value.PliersItemUID);
			writer.WriteVarInt(value.PliersUsesCompleted);
			_Write_MountingPointDataNet(writer, value.DrawerReturnMount);
			_Write_ExamItemNet(writer, value.ExamItem);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(writer, value.ExamPaperCompletedQuestions);
			writer.WriteVarULong(value.ExamPaperStudentUID);
			writer.WriteVarUInt(value.ExamPaperRevision);
			_Write_HotPotPlateNet(writer, value.HotPotPlate);
			writer.WriteBool(value.ToiletClogged);
			writer.WriteVarULong(value.ToiletSitterUID);
			writer.WriteBool(value.ToiletDoorOpen);
			writer.WriteBool(value.ToiletDoorInitialized);
			writer.WriteBool(value.UseToiletFoodLogic);
			writer.WriteBool(value.ToiletFoodLeftovers);
			_Write_ToiletFlushItemNet_005B_005D(writer, value.ToiletFlushItems);
			writer.WriteDouble(value.ToiletFlushPauseTime);
			_Write_HotPotIngredientNet(writer, value.HotPotIngredient);
			writer.WriteVarInt(value.ID);
			writer.WriteVarULong(value.UID);
			writer.WriteVector3(value.Position);
			writer.WriteVector3(value.Rotation);
			writer.WriteVector3(value.BornPosition);
			writer.WriteVarInt(value.UnitCurState);
			writer.WriteBool(value.IsCrawling);
			writer.WriteBool(value.IsInteraction);
			_Write_MountingPointDataNet(writer, value.MountingPointNet);
			writer.WriteVarULong(value.SourceConveyorUID);
			writer.WriteString(value.Name);
			writer.WriteVarULong(value.SteamID);
			writer.WriteBool(value.FromPool);
			writer.WriteBool(value.HasArrivedFloor);
			writer.WriteVarInt(value.LastArrivedFloor);
			writer.WriteVarInt(value.BodyMeshIndex);
			writer.WriteVarInt(value.CreaterItemID);
			writer.WriteVarULong(value.CreaterUID);
			writer.WriteVarULong(value.ProjectileUnitUID);
			writer.WriteVector3(value.ShootForward);
			writer.WriteFloat(value.ShootSpeed);
			writer.WriteFloat(value.EffectDuration);
			writer.WriteBool(value.IgnoreSync);
			writer.WriteBool(value.ActOnUnit);
			writer.WriteVarInt(value.BalloonRounds);
			writer.WriteBool(value.FoodOpened);
			writer.WriteVarInt(value.FoodBitesTaken);
			_Write_EBookSubject(writer, value.BookSubject);
			writer.WriteVarInt(value.BookPage);
			writer.WriteBool(value.BananaPeeled);
			writer.WriteBool(value.BananaThrown);
			writer.WriteBool(value.TeachingPlanReading);
			writer.WriteBool(value.FlashlightOn);
			writer.WriteBool(value.IsInvisible);
			writer.WriteBool(value.IsCloakRescuing);
			writer.WriteBool(value.WaitingForTeacherPlacement);
			writer.WriteDouble(value.InvisibilityPotionEndsAt);
			_Write_SpeedPotionState(writer, value.SpeedPotion);
			writer.WriteDouble(value.ShrinkPotionEndsAt);
		}

		public static void _Write_ExamItemNet(NetworkWriter writer, ExamItemNet value)
		{
			writer.WriteBool(value.Initialized);
			writer.WriteBool(value.Folded);
			writer.WriteVarInt(value.RemainingUses);
			writer.WriteVarUInt(value.Revision);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(NetworkWriter writer, List<int> value)
		{
			writer.WriteList(value);
		}

		public static void _Write_HotPotPlateNet(NetworkWriter writer, HotPotPlateNet value)
		{
			writer.WriteBool(value.Initialized);
			writer.WriteBool(value.Consumed);
			writer.WriteVarULong(value.HolderUID);
			writer.WriteVarUInt(value.Version);
			_Write_MountingPointDataNet(writer, value.SourceMount);
			_Write_MountingPointDataNet(writer, value.Mount);
			_Write_HotPotThrowNet(writer, value.Flight);
		}

		public static void _Write_HotPotThrowNet(NetworkWriter writer, HotPotThrowNet value)
		{
			writer.WriteVarULong(value.ThrowerUID);
			writer.WriteVarULong(value.TargetUID);
			writer.WriteVector3(value.Destination);
			writer.WriteVector3(value.StartRotation);
			writer.WriteFloat(value.Duration);
			writer.WriteDouble(value.StartedAt);
		}

		public static void _Write_ToiletFlushItemNet_005B_005D(NetworkWriter writer, ToiletFlushItemNet[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_ToiletFlushItemNet(NetworkWriter writer, ToiletFlushItemNet value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
			_Write_MountingPointDataNet(writer, value.mountingPoint);
			writer.WriteDouble(value.flushEndTime);
		}

		public static void _Write_HotPotIngredientNet(NetworkWriter writer, HotPotIngredientNet value)
		{
			writer.WriteBool(value.Initialized);
			writer.WriteBool(value.Cooked);
			writer.WriteBool(value.InPot);
			writer.WriteBool(value.Consumed);
			writer.WriteVarULong(value.PotUID);
			writer.WriteVarULong(value.HolderUID);
			writer.WriteVarULong(value.SourceDrawerUID);
			_Write_MountingPointDataNet(writer, value.SourceMount);
			_Write_MountingPointDataNet(writer, value.Mount);
			writer.WriteFloat(value.CookedSeconds);
			writer.WriteDouble(value.CookingStartedAt);
			writer.WriteVector3(value.PotPosition);
			writer.WriteFloat(value.MotionTimeOffset);
			writer.WriteFloat(value.PotYaw);
			writer.WriteFloat(value.RemainingDurability);
			writer.WriteVarUInt(value.Version);
			writer.WriteVector3(value.WorldScale);
		}

		public static void _Write_SpeedPotionState(NetworkWriter writer, SpeedPotionState value)
		{
			writer.WriteFloat(value.SpeedIncrease);
			writer.WriteDouble(value.EndsAt);
		}

		public static BusBoarding_S2C _Read_BusBoarding_S2C(NetworkReader reader)
		{
			return new BusBoarding_S2C
			{
				settingUID = reader.ReadVarULong(),
				passengers = _Read_System_002ECollections_002EGeneric_002EList_00601_003CUnitTeleportPositionMessageResponse_S2C_003E(reader)
			};
		}

		public static List<UnitTeleportPositionMessageResponse_S2C> _Read_System_002ECollections_002EGeneric_002EList_00601_003CUnitTeleportPositionMessageResponse_S2C_003E(NetworkReader reader)
		{
			return reader.ReadList<UnitTeleportPositionMessageResponse_S2C>();
		}

		public static void _Write_BusBoarding_S2C(NetworkWriter writer, BusBoarding_S2C value)
		{
			writer.WriteVarULong(value.settingUID);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CUnitTeleportPositionMessageResponse_S2C_003E(writer, value.passengers);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CUnitTeleportPositionMessageResponse_S2C_003E(NetworkWriter writer, List<UnitTeleportPositionMessageResponse_S2C> value)
		{
			writer.WriteList(value);
		}

		public static ClassroomTeacherSpawnPlan_S2C _Read_ClassroomTeacherSpawnPlan_S2C(NetworkReader reader)
		{
			return new ClassroomTeacherSpawnPlan_S2C
			{
				round = reader.ReadVarUInt(),
				floor = reader.ReadVarInt(),
				layoutUID = reader.ReadVarULong()
			};
		}

		public static void _Write_ClassroomTeacherSpawnPlan_S2C(NetworkWriter writer, ClassroomTeacherSpawnPlan_S2C value)
		{
			writer.WriteVarUInt(value.round);
			writer.WriteVarInt(value.floor);
			writer.WriteVarULong(value.layoutUID);
		}

		public static ClassroomTeacherReady_C2S _Read_ClassroomTeacherReady_C2S(NetworkReader reader)
		{
			return new ClassroomTeacherReady_C2S
			{
				round = reader.ReadVarUInt(),
				loadFailed = reader.ReadBool()
			};
		}

		public static void _Write_ClassroomTeacherReady_C2S(NetworkWriter writer, ClassroomTeacherReady_C2S value)
		{
			writer.WriteVarUInt(value.round);
			writer.WriteBool(value.loadFailed);
		}

		public static ClassroomTeacherPlacement_S2C _Read_ClassroomTeacherPlacement_S2C(NetworkReader reader)
		{
			return new ClassroomTeacherPlacement_S2C
			{
				round = reader.ReadVarUInt(),
				cancelled = reader.ReadBool(),
				teleport = _Read_UnitTeleportPositionMessageResponse_S2C(reader)
			};
		}

		public static void _Write_ClassroomTeacherPlacement_S2C(NetworkWriter writer, ClassroomTeacherPlacement_S2C value)
		{
			writer.WriteVarUInt(value.round);
			writer.WriteBool(value.cancelled);
			_Write_UnitTeleportPositionMessageResponse_S2C(writer, value.teleport);
		}

		public static ClassroomTeacherPlaced_C2S _Read_ClassroomTeacherPlaced_C2S(NetworkReader reader)
		{
			return new ClassroomTeacherPlaced_C2S
			{
				round = reader.ReadVarUInt(),
				placedUID = reader.ReadVarULong()
			};
		}

		public static void _Write_ClassroomTeacherPlaced_C2S(NetworkWriter writer, ClassroomTeacherPlaced_C2S value)
		{
			writer.WriteVarUInt(value.round);
			writer.WriteVarULong(value.placedUID);
		}

		public static StudentGameStateRequest_C2S _Read_StudentGameStateRequest_C2S(NetworkReader reader)
		{
			return new StudentGameStateRequest_C2S
			{
				playerUID = reader.ReadVarULong(),
				isPlayingGame = reader.ReadBool()
			};
		}

		public static void _Write_StudentGameStateRequest_C2S(NetworkWriter writer, StudentGameStateRequest_C2S value)
		{
			writer.WriteVarULong(value.playerUID);
			writer.WriteBool(value.isPlayingGame);
		}

		public static StudentGameStateResponse_S2C _Read_StudentGameStateResponse_S2C(NetworkReader reader)
		{
			return new StudentGameStateResponse_S2C
			{
				playerUID = reader.ReadVarULong(),
				isPlayingGame = reader.ReadBool()
			};
		}

		public static void _Write_StudentGameStateResponse_S2C(NetworkWriter writer, StudentGameStateResponse_S2C value)
		{
			writer.WriteVarULong(value.playerUID);
			writer.WriteBool(value.isPlayingGame);
		}

		public static ComputerScreenStateRequest_C2S _Read_ComputerScreenStateRequest_C2S(NetworkReader reader)
		{
			return new ComputerScreenStateRequest_C2S
			{
				computerUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				foregroundAppID = reader.ReadVarInt(),
				pageID = reader.ReadVarInt()
			};
		}

		public static void _Write_ComputerScreenStateRequest_C2S(NetworkWriter writer, ComputerScreenStateRequest_C2S value)
		{
			writer.WriteVarULong(value.computerUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarInt(value.foregroundAppID);
			writer.WriteVarInt(value.pageID);
		}

		public static ComputerScreenStateResponse_S2C _Read_ComputerScreenStateResponse_S2C(NetworkReader reader)
		{
			return new ComputerScreenStateResponse_S2C
			{
				computerUID = reader.ReadVarULong(),
				foregroundAppID = reader.ReadVarInt(),
				pageID = reader.ReadVarInt()
			};
		}

		public static void _Write_ComputerScreenStateResponse_S2C(NetworkWriter writer, ComputerScreenStateResponse_S2C value)
		{
			writer.WriteVarULong(value.computerUID);
			writer.WriteVarInt(value.foregroundAppID);
			writer.WriteVarInt(value.pageID);
		}

		public static CorridorReturn_C2S _Read_CorridorReturn_C2S(NetworkReader reader)
		{
			return new CorridorReturn_C2S
			{
				playerUID = reader.ReadVarULong()
			};
		}

		public static void _Write_CorridorReturn_C2S(NetworkWriter writer, CorridorReturn_C2S value)
		{
			writer.WriteVarULong(value.playerUID);
		}

		public static CorridorReturn_S2C _Read_CorridorReturn_S2C(NetworkReader reader)
		{
			return new CorridorReturn_S2C
			{
				playerUID = reader.ReadVarULong(),
				success = reader.ReadBool(),
				tip = reader.ReadString(),
				position = reader.ReadVector3(),
				rotation = reader.ReadVector3()
			};
		}

		public static void _Write_CorridorReturn_S2C(NetworkWriter writer, CorridorReturn_S2C value)
		{
			writer.WriteVarULong(value.playerUID);
			writer.WriteBool(value.success);
			writer.WriteString(value.tip);
			writer.WriteVector3(value.position);
			writer.WriteVector3(value.rotation);
		}

		public static DoodleItemGranted_S2C _Read_DoodleItemGranted_S2C(NetworkReader reader)
		{
			return new DoodleItemGranted_S2C
			{
				studentUID = reader.ReadVarULong()
			};
		}

		public static void _Write_DoodleItemGranted_S2C(NetworkWriter writer, DoodleItemGranted_S2C value)
		{
			writer.WriteVarULong(value.studentUID);
		}

		public static DoodleCloseSeat _Read_DoodleCloseSeat(NetworkReader reader)
		{
			return new DoodleCloseSeat
			{
				boardUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong(),
				revision = reader.ReadVarUInt()
			};
		}

		public static void _Write_DoodleCloseSeat(NetworkWriter writer, DoodleCloseSeat value)
		{
			writer.WriteVarULong(value.boardUID);
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarUInt(value.revision);
		}

		public static DoodleState _Read_DoodleState(NetworkReader reader)
		{
			return new DoodleState
			{
				boardUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong(),
				revision = reader.ReadVarUInt(),
				edit = reader.ReadVarUInt(),
				prankRound = reader.ReadVarUInt(),
				homeRound = reader.ReadVarUInt(),
				homePicture = reader.ReadVarInt(),
				completionPercent = NetworkReaderExtensions.ReadByte(reader),
				prankPage = reader.ReadBool(),
				homeFill = reader.ReadFloat(),
				prankFill = reader.ReadFloat(),
				npcFillPerSecond = reader.ReadFloat(),
				subject = reader.ReadVarInt()
			};
		}

		public static void _Write_DoodleState(NetworkWriter writer, DoodleState value)
		{
			writer.WriteVarULong(value.boardUID);
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarUInt(value.revision);
			writer.WriteVarUInt(value.edit);
			writer.WriteVarUInt(value.prankRound);
			writer.WriteVarUInt(value.homeRound);
			writer.WriteVarInt(value.homePicture);
			NetworkWriterExtensions.WriteByte(writer, value.completionPercent);
			writer.WriteBool(value.prankPage);
			writer.WriteFloat(value.homeFill);
			writer.WriteFloat(value.prankFill);
			writer.WriteFloat(value.npcFillPerSecond);
			writer.WriteVarInt(value.subject);
		}

		public static BedRequest_C2S _Read_BedRequest_C2S(NetworkReader reader)
		{
			return new BedRequest_C2S
			{
				bedUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				expectedVersion = reader.ReadVarUInt(),
				action = _Read_BedAction(reader)
			};
		}

		public static BedAction _Read_BedAction(NetworkReader reader)
		{
			return (BedAction)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_BedRequest_C2S(NetworkWriter writer, BedRequest_C2S value)
		{
			writer.WriteVarULong(value.bedUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarUInt(value.expectedVersion);
			_Write_BedAction(writer, value.action);
		}

		public static void _Write_BedAction(NetworkWriter writer, BedAction value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static BedQuery_C2S _Read_BedQuery_C2S(NetworkReader reader)
		{
			return new BedQuery_C2S
			{
				bedUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BedQuery_C2S(NetworkWriter writer, BedQuery_C2S value)
		{
			writer.WriteVarULong(value.bedUID);
		}

		public static BedState_S2C _Read_BedState_S2C(NetworkReader reader)
		{
			return new BedState_S2C
			{
				bedUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt(),
				occupantUID = reader.ReadVarULong(),
				releasedUID = reader.ReadVarULong(),
				phase = _Read_BedPhase(reader),
				normalExit = reader.ReadBool(),
				exitPosition = reader.ReadVector3()
			};
		}

		public static BedPhase _Read_BedPhase(NetworkReader reader)
		{
			return (BedPhase)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_BedState_S2C(NetworkWriter writer, BedState_S2C value)
		{
			writer.WriteVarULong(value.bedUID);
			writer.WriteVarUInt(value.version);
			writer.WriteVarULong(value.occupantUID);
			writer.WriteVarULong(value.releasedUID);
			_Write_BedPhase(writer, value.phase);
			writer.WriteBool(value.normalExit);
			writer.WriteVector3(value.exitPosition);
		}

		public static void _Write_BedPhase(NetworkWriter writer, BedPhase value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static DroneDeployRequest_C2S _Read_DroneDeployRequest_C2S(NetworkReader reader)
		{
			return new DroneDeployRequest_C2S
			{
				itemUID = reader.ReadVarULong(),
				airframeUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				yaw = reader.ReadFloat()
			};
		}

		public static void _Write_DroneDeployRequest_C2S(NetworkWriter writer, DroneDeployRequest_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.airframeUID);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.yaw);
		}

		public static DronePose_C2S _Read_DronePose_C2S(NetworkReader reader)
		{
			return new DronePose_C2S
			{
				airframeUID = reader.ReadVarULong(),
				sequence = reader.ReadVarUInt(),
				position = reader.ReadVector3(),
				yaw = reader.ReadFloat()
			};
		}

		public static void _Write_DronePose_C2S(NetworkWriter writer, DronePose_C2S value)
		{
			writer.WriteVarULong(value.airframeUID);
			writer.WriteVarUInt(value.sequence);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.yaw);
		}

		public static ExitDrone_C2S _Read_ExitDrone_C2S(NetworkReader reader)
		{
			return new ExitDrone_C2S
			{
				token = reader.ReadVarULong()
			};
		}

		public static void _Write_ExitDrone_C2S(NetworkWriter writer, ExitDrone_C2S value)
		{
			writer.WriteVarULong(value.token);
		}

		public static DroneInteract_C2S _Read_DroneInteract_C2S(NetworkReader reader)
		{
			return new DroneInteract_C2S
			{
				token = reader.ReadVarULong(),
				target = reader.ReadVarULong(),
				related = reader.ReadVarULong(),
				press = reader.ReadVarUInt(),
				revision = reader.ReadVarUInt(),
				kind = _Read_DroneInteractionKind(reader),
				value = reader.ReadBool(),
				releasePosition = reader.ReadVector3()
			};
		}

		public static DroneInteractionKind _Read_DroneInteractionKind(NetworkReader reader)
		{
			return (DroneInteractionKind)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_DroneInteract_C2S(NetworkWriter writer, DroneInteract_C2S value)
		{
			writer.WriteVarULong(value.token);
			writer.WriteVarULong(value.target);
			writer.WriteVarULong(value.related);
			writer.WriteVarUInt(value.press);
			writer.WriteVarUInt(value.revision);
			_Write_DroneInteractionKind(writer, value.kind);
			writer.WriteBool(value.value);
			writer.WriteVector3(value.releasePosition);
		}

		public static void _Write_DroneInteractionKind(NetworkWriter writer, DroneInteractionKind value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static DroneLaunched_S2C _Read_DroneLaunched_S2C(NetworkReader reader)
		{
			return new DroneLaunched_S2C
			{
				pilot = reader.ReadVarULong(),
				flight = reader.ReadDroneFlight()
			};
		}

		public static void _Write_DroneLaunched_S2C(NetworkWriter writer, DroneLaunched_S2C value)
		{
			writer.WriteVarULong(value.pilot);
			writer.WriteDroneFlight(value.flight);
		}

		public static DronePose_S2C _Read_DronePose_S2C(NetworkReader reader)
		{
			return new DronePose_S2C
			{
				pilot = reader.ReadVarULong(),
				airframeUID = reader.ReadVarULong(),
				sequence = reader.ReadVarUInt(),
				serverTime = reader.ReadDouble(),
				position = reader.ReadVector3(),
				yaw = reader.ReadFloat()
			};
		}

		public static void _Write_DronePose_S2C(NetworkWriter writer, DronePose_S2C value)
		{
			writer.WriteVarULong(value.pilot);
			writer.WriteVarULong(value.airframeUID);
			writer.WriteVarUInt(value.sequence);
			writer.WriteDouble(value.serverTime);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.yaw);
		}

		public static DroneEnded_S2C _Read_DroneEnded_S2C(NetworkReader reader)
		{
			return new DroneEnded_S2C
			{
				pilot = reader.ReadVarULong(),
				token = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				yaw = reader.ReadFloat(),
				destroyed = reader.ReadBool(),
				expired = reader.ReadBool()
			};
		}

		public static void _Write_DroneEnded_S2C(NetworkWriter writer, DroneEnded_S2C value)
		{
			writer.WriteVarULong(value.pilot);
			writer.WriteVarULong(value.token);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.yaw);
			writer.WriteBool(value.destroyed);
			writer.WriteBool(value.expired);
		}

		public static ElevatorTip_S2C _Read_ElevatorTip_S2C(NetworkReader reader)
		{
			return new ElevatorTip_S2C
			{
				text = reader.ReadString()
			};
		}

		public static void _Write_ElevatorTip_S2C(NetworkWriter writer, ElevatorTip_S2C value)
		{
			writer.WriteString(value.text);
		}

		public static ElevatorButton_C2S _Read_ElevatorButton_C2S(NetworkReader reader)
		{
			return new ElevatorButton_C2S
			{
				unitUID = reader.ReadVarULong(),
				buttonType = _Read_ElevatorButtonType(reader)
			};
		}

		public static ElevatorButtonType _Read_ElevatorButtonType(NetworkReader reader)
		{
			return (ElevatorButtonType)reader.ReadVarInt();
		}

		public static void _Write_ElevatorButton_C2S(NetworkWriter writer, ElevatorButton_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			_Write_ElevatorButtonType(writer, value.buttonType);
		}

		public static void _Write_ElevatorButtonType(NetworkWriter writer, ElevatorButtonType value)
		{
			writer.WriteVarInt((int)value);
		}

		public static ElevatorButtonAnimation_S2C _Read_ElevatorButtonAnimation_S2C(NetworkReader reader)
		{
			return new ElevatorButtonAnimation_S2C
			{
				unitUID = reader.ReadVarULong(),
				buttonType = _Read_ElevatorButtonType(reader)
			};
		}

		public static void _Write_ElevatorButtonAnimation_S2C(NetworkWriter writer, ElevatorButtonAnimation_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			_Write_ElevatorButtonType(writer, value.buttonType);
		}

		public static ElevatorPreviewReady_C2S _Read_ElevatorPreviewReady_C2S(NetworkReader reader)
		{
			return new ElevatorPreviewReady_C2S
			{
				unitUID = reader.ReadVarULong(),
				trip = reader.ReadVarUInt(),
				failed = reader.ReadBool()
			};
		}

		public static void _Write_ElevatorPreviewReady_C2S(NetworkWriter writer, ElevatorPreviewReady_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarUInt(value.trip);
			writer.WriteBool(value.failed);
		}

		public static MechanismStateQuery_C2S _Read_MechanismStateQuery_C2S(NetworkReader reader)
		{
			return new MechanismStateQuery_C2S
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_MechanismStateQuery_C2S(NetworkWriter writer, MechanismStateQuery_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static ElevatorState_S2C _Read_ElevatorState_S2C(NetworkReader reader)
		{
			return new ElevatorState_S2C
			{
				unitUID = reader.ReadVarULong(),
				state = _Read_ElevatorState(reader),
				coverUnlocked = reader.ReadBool(),
				coverOpen = reader.ReadBool(),
				hasSelection = reader.ReadBool(),
				selectedButtonType = _Read_ElevatorButtonType(reader),
				trip = reader.ReadVarUInt(),
				rideRemaining = reader.ReadFloat(),
				rideStartDuration = reader.ReadFloat(),
				rideRunningDuration = reader.ReadFloat(),
				rideStopDuration = reader.ReadFloat(),
				rideDirection = reader.ReadVarInt()
			};
		}

		public static ElevatorState _Read_ElevatorState(NetworkReader reader)
		{
			return (ElevatorState)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_ElevatorState_S2C(NetworkWriter writer, ElevatorState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			_Write_ElevatorState(writer, value.state);
			writer.WriteBool(value.coverUnlocked);
			writer.WriteBool(value.coverOpen);
			writer.WriteBool(value.hasSelection);
			_Write_ElevatorButtonType(writer, value.selectedButtonType);
			writer.WriteVarUInt(value.trip);
			writer.WriteFloat(value.rideRemaining);
			writer.WriteFloat(value.rideStartDuration);
			writer.WriteFloat(value.rideRunningDuration);
			writer.WriteFloat(value.rideStopDuration);
			writer.WriteVarInt(value.rideDirection);
		}

		public static void _Write_ElevatorState(NetworkWriter writer, ElevatorState value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static ElevatorTransfer_S2C _Read_ElevatorTransfer_S2C(NetworkReader reader)
		{
			return new ElevatorTransfer_S2C
			{
				arrivedFloor = reader.ReadVarInt(),
				passengers = _Read_ElevatorPassengerPose_005B_005D(reader)
			};
		}

		public static ElevatorPassengerPose[] _Read_ElevatorPassengerPose_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<ElevatorPassengerPose>();
		}

		public static ElevatorPassengerPose _Read_ElevatorPassengerPose(NetworkReader reader)
		{
			return new ElevatorPassengerPose
			{
				unitUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				rotation = reader.ReadVector3()
			};
		}

		public static void _Write_ElevatorTransfer_S2C(NetworkWriter writer, ElevatorTransfer_S2C value)
		{
			writer.WriteVarInt(value.arrivedFloor);
			_Write_ElevatorPassengerPose_005B_005D(writer, value.passengers);
		}

		public static void _Write_ElevatorPassengerPose_005B_005D(NetworkWriter writer, ElevatorPassengerPose[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_ElevatorPassengerPose(NetworkWriter writer, ElevatorPassengerPose value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVector3(value.position);
			writer.WriteVector3(value.rotation);
		}

		public static FlashbangThrow_C2S _Read_FlashbangThrow_C2S(NetworkReader reader)
		{
			return new FlashbangThrow_C2S
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong()
			};
		}

		public static void _Write_FlashbangThrow_C2S(NetworkWriter writer, FlashbangThrow_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
		}

		public static FlashbangExploded_S2C _Read_FlashbangExploded_S2C(NetworkReader reader)
		{
			return new FlashbangExploded_S2C
			{
				achievementToken = reader.ReadVarULong(),
				itemUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				duration = reader.ReadFloat()
			};
		}

		public static void _Write_FlashbangExploded_S2C(NetworkWriter writer, FlashbangExploded_S2C value)
		{
			writer.WriteVarULong(value.achievementToken);
			writer.WriteVarULong(value.itemUID);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.duration);
		}

		public static FlashbangBlinded_C2S _Read_FlashbangBlinded_C2S(NetworkReader reader)
		{
			return new FlashbangBlinded_C2S
			{
				achievementToken = reader.ReadVarULong()
			};
		}

		public static void _Write_FlashbangBlinded_C2S(NetworkWriter writer, FlashbangBlinded_C2S value)
		{
			writer.WriteVarULong(value.achievementToken);
		}

		public static FlashlightStateRequest_C2S _Read_FlashlightStateRequest_C2S(NetworkReader reader)
		{
			return new FlashlightStateRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				teacherUID = reader.ReadVarULong(),
				active = reader.ReadBool()
			};
		}

		public static void _Write_FlashlightStateRequest_C2S(NetworkWriter writer, FlashlightStateRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarULong(value.teacherUID);
			writer.WriteBool(value.active);
		}

		public static FlashlightStateResponse_S2C _Read_FlashlightStateResponse_S2C(NetworkReader reader)
		{
			return new FlashlightStateResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				active = reader.ReadBool()
			};
		}

		public static void _Write_FlashlightStateResponse_S2C(NetworkWriter writer, FlashlightStateResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.active);
		}

		public static HotPotRequest_C2S _Read_HotPotRequest_C2S(NetworkReader reader)
		{
			return new HotPotRequest_C2S
			{
				ItemUID = reader.ReadVarULong(),
				UserUID = reader.ReadVarULong(),
				PotUID = reader.ReadVarULong(),
				Version = reader.ReadVarUInt(),
				Operation = _Read_HotPotOperation(reader),
				Position = reader.ReadVector3()
			};
		}

		public static HotPotOperation _Read_HotPotOperation(NetworkReader reader)
		{
			return (HotPotOperation)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_HotPotRequest_C2S(NetworkWriter writer, HotPotRequest_C2S value)
		{
			writer.WriteVarULong(value.ItemUID);
			writer.WriteVarULong(value.UserUID);
			writer.WriteVarULong(value.PotUID);
			writer.WriteVarUInt(value.Version);
			_Write_HotPotOperation(writer, value.Operation);
			writer.WriteVector3(value.Position);
		}

		public static void _Write_HotPotOperation(NetworkWriter writer, HotPotOperation value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static HotPotThrow_C2S _Read_HotPotThrow_C2S(NetworkReader reader)
		{
			return new HotPotThrow_C2S
			{
				Request = _Read_HotPotRequest_C2S(reader),
				Flight = _Read_HotPotThrowNet(reader)
			};
		}

		public static void _Write_HotPotThrow_C2S(NetworkWriter writer, HotPotThrow_C2S value)
		{
			_Write_HotPotRequest_C2S(writer, value.Request);
			_Write_HotPotThrowNet(writer, value.Flight);
		}

		public static HotPotState_S2C _Read_HotPotState_S2C(NetworkReader reader)
		{
			return new HotPotState_S2C
			{
				ItemUID = reader.ReadVarULong(),
				RequestUserUID = reader.ReadVarULong(),
				CookedEvent = reader.ReadBool(),
				Rejected = reader.ReadBool(),
				State = _Read_HotPotIngredientNet(reader)
			};
		}

		public static void _Write_HotPotState_S2C(NetworkWriter writer, HotPotState_S2C value)
		{
			writer.WriteVarULong(value.ItemUID);
			writer.WriteVarULong(value.RequestUserUID);
			writer.WriteBool(value.CookedEvent);
			writer.WriteBool(value.Rejected);
			_Write_HotPotIngredientNet(writer, value.State);
		}

		public static HotPotPlateState_S2C _Read_HotPotPlateState_S2C(NetworkReader reader)
		{
			return new HotPotPlateState_S2C
			{
				ItemUID = reader.ReadVarULong(),
				State = _Read_HotPotPlateNet(reader),
				RejectedThrow = reader.ReadBool()
			};
		}

		public static void _Write_HotPotPlateState_S2C(NetworkWriter writer, HotPotPlateState_S2C value)
		{
			writer.WriteVarULong(value.ItemUID);
			_Write_HotPotPlateNet(writer, value.State);
			writer.WriteBool(value.RejectedThrow);
		}

		public static IceBoxRequest_C2S _Read_IceBoxRequest_C2S(NetworkReader reader)
		{
			return new IceBoxRequest_C2S
			{
				boxUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt()
			};
		}

		public static void _Write_IceBoxRequest_C2S(NetworkWriter writer, IceBoxRequest_C2S value)
		{
			writer.WriteVarULong(value.boxUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarUInt(value.version);
		}

		public static IceBoxQuery_C2S _Read_IceBoxQuery_C2S(NetworkReader reader)
		{
			return new IceBoxQuery_C2S
			{
				boxUID = reader.ReadVarULong()
			};
		}

		public static void _Write_IceBoxQuery_C2S(NetworkWriter writer, IceBoxQuery_C2S value)
		{
			writer.WriteVarULong(value.boxUID);
		}

		public static IceBoxState_S2C _Read_IceBoxState_S2C(NetworkReader reader)
		{
			return new IceBoxState_S2C
			{
				boxUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt(),
				isOpen = reader.ReadBool()
			};
		}

		public static void _Write_IceBoxState_S2C(NetworkWriter writer, IceBoxState_S2C value)
		{
			writer.WriteVarULong(value.boxUID);
			writer.WriteVarUInt(value.version);
			writer.WriteBool(value.isOpen);
		}

		public static InkThrow_C2S _Read_InkThrow_C2S(NetworkReader reader)
		{
			return new InkThrow_C2S
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				targetUID = reader.ReadVarULong(),
				start = reader.ReadVector3()
			};
		}

		public static void _Write_InkThrow_C2S(NetworkWriter writer, InkThrow_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.targetUID);
			writer.WriteVector3(value.start);
		}

		public static InkFlight_S2C _Read_InkFlight_S2C(NetworkReader reader)
		{
			return new InkFlight_S2C
			{
				itemUID = reader.ReadVarULong(),
				throwerUID = reader.ReadVarULong(),
				start = reader.ReadVector3()
			};
		}

		public static void _Write_InkFlight_S2C(NetworkWriter writer, InkFlight_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.throwerUID);
			writer.WriteVector3(value.start);
		}

		public static InkPoseMessage _Read_InkPoseMessage(NetworkReader reader)
		{
			return new InkPoseMessage
			{
				itemUID = reader.ReadVarULong(),
				sequence = reader.ReadVarUInt(),
				position = reader.ReadVector3(),
				velocity = reader.ReadVector3()
			};
		}

		public static void _Write_InkPoseMessage(NetworkWriter writer, InkPoseMessage value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarUInt(value.sequence);
			writer.WriteVector3(value.position);
			writer.WriteVector3(value.velocity);
		}

		public static InkHitMessage _Read_InkHitMessage(NetworkReader reader)
		{
			return new InkHitMessage
			{
				itemUID = reader.ReadVarULong(),
				targetUID = reader.ReadVarULong(),
				duration = reader.ReadFloat(),
				point = reader.ReadVector3()
			};
		}

		public static void _Write_InkHitMessage(NetworkWriter writer, InkHitMessage value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.targetUID);
			writer.WriteFloat(value.duration);
			writer.WriteVector3(value.point);
		}

		public static ItemDispenserRequest_C2S _Read_ItemDispenserRequest_C2S(NetworkReader reader)
		{
			return new ItemDispenserRequest_C2S
			{
				dispenserUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				requestID = reader.ReadVarUInt()
			};
		}

		public static void _Write_ItemDispenserRequest_C2S(NetworkWriter writer, ItemDispenserRequest_C2S value)
		{
			writer.WriteVarULong(value.dispenserUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarUInt(value.requestID);
		}

		public static ItemDispenserResult_S2C _Read_ItemDispenserResult_S2C(NetworkReader reader)
		{
			return new ItemDispenserResult_S2C
			{
				dispenserUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				success = reader.ReadBool()
			};
		}

		public static void _Write_ItemDispenserResult_S2C(NetworkWriter writer, ItemDispenserResult_S2C value)
		{
			writer.WriteVarULong(value.dispenserUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteBool(value.success);
		}

		public static LightGroupRequest_C2S _Read_LightGroupRequest_C2S(NetworkReader reader)
		{
			return new LightGroupRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				expectedVersion = reader.ReadVarUInt(),
				isOn = reader.ReadBool(),
				hitPoint = reader.ReadVector3()
			};
		}

		public static void _Write_LightGroupRequest_C2S(NetworkWriter writer, LightGroupRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarUInt(value.expectedVersion);
			writer.WriteBool(value.isOn);
			writer.WriteVector3(value.hitPoint);
		}

		public static LightGroupQuery_C2S _Read_LightGroupQuery_C2S(NetworkReader reader)
		{
			return new LightGroupQuery_C2S
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_LightGroupQuery_C2S(NetworkWriter writer, LightGroupQuery_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static LightGroupState_S2C _Read_LightGroupState_S2C(NetworkReader reader)
		{
			return new LightGroupState_S2C
			{
				unitUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt(),
				isOn = reader.ReadBool()
			};
		}

		public static void _Write_LightGroupState_S2C(NetworkWriter writer, LightGroupState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarUInt(value.version);
			writer.WriteBool(value.isOn);
		}

		public static SyncSteamLobbyCode_S2C _Read_SyncSteamLobbyCode_S2C(NetworkReader reader)
		{
			return new SyncSteamLobbyCode_S2C
			{
				LobbyCode = reader.ReadVarULong()
			};
		}

		public static void _Write_SyncSteamLobbyCode_S2C(NetworkWriter writer, SyncSteamLobbyCode_S2C value)
		{
			writer.WriteVarULong(value.LobbyCode);
		}

		public static RoomJoinRejected_S2C _Read_RoomJoinRejected_S2C(NetworkReader reader)
		{
			return new RoomJoinRejected_S2C
			{
				ErrorCode = _Read_ELoginErrorCode(reader)
			};
		}

		public static ELoginErrorCode _Read_ELoginErrorCode(NetworkReader reader)
		{
			return (ELoginErrorCode)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_RoomJoinRejected_S2C(NetworkWriter writer, RoomJoinRejected_S2C value)
		{
			_Write_ELoginErrorCode(writer, value.ErrorCode);
		}

		public static void _Write_ELoginErrorCode(NetworkWriter writer, ELoginErrorCode value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static PlaygroundBroadcastRequest_C2S _Read_PlaygroundBroadcastRequest_C2S(NetworkReader reader)
		{
			return new PlaygroundBroadcastRequest_C2S
			{
				pillarUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				expectedVersion = reader.ReadVarUInt()
			};
		}

		public static void _Write_PlaygroundBroadcastRequest_C2S(NetworkWriter writer, PlaygroundBroadcastRequest_C2S value)
		{
			writer.WriteVarULong(value.pillarUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarUInt(value.expectedVersion);
		}

		public static PlaygroundBroadcastQuery_C2S _Read_PlaygroundBroadcastQuery_C2S(NetworkReader reader)
		{
			return new PlaygroundBroadcastQuery_C2S
			{
				pillarUID = reader.ReadVarULong()
			};
		}

		public static void _Write_PlaygroundBroadcastQuery_C2S(NetworkWriter writer, PlaygroundBroadcastQuery_C2S value)
		{
			writer.WriteVarULong(value.pillarUID);
		}

		public static PlaygroundBroadcastState_S2C _Read_PlaygroundBroadcastState_S2C(NetworkReader reader)
		{
			return new PlaygroundBroadcastState_S2C
			{
				pillarUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt(),
				musicIndex = NetworkReaderExtensions.ReadByte(reader),
				playButton = reader.ReadBool()
			};
		}

		public static void _Write_PlaygroundBroadcastState_S2C(NetworkWriter writer, PlaygroundBroadcastState_S2C value)
		{
			writer.WriteVarULong(value.pillarUID);
			writer.WriteVarUInt(value.version);
			NetworkWriterExtensions.WriteByte(writer, value.musicIndex);
			writer.WriteBool(value.playButton);
		}

		public static ReceiveQuestMessageRequest_C2S _Read_ReceiveQuestMessageRequest_C2S(NetworkReader reader)
		{
			return new ReceiveQuestMessageRequest_C2S
			{
				questID = reader.ReadVarInt(),
				targetScore = reader.ReadVarInt(),
				timeLimit = reader.ReadVarInt()
			};
		}

		public static void _Write_ReceiveQuestMessageRequest_C2S(NetworkWriter writer, ReceiveQuestMessageRequest_C2S value)
		{
			writer.WriteVarInt(value.questID);
			writer.WriteVarInt(value.targetScore);
			writer.WriteVarInt(value.timeLimit);
		}

		public static ReceiveQuestMessageResponse_S2C _Read_ReceiveQuestMessageResponse_S2C(NetworkReader reader)
		{
			return new ReceiveQuestMessageResponse_S2C
			{
				questID = reader.ReadVarInt(),
				targetScore = reader.ReadVarInt(),
				timeLimit = reader.ReadVarInt()
			};
		}

		public static void _Write_ReceiveQuestMessageResponse_S2C(NetworkWriter writer, ReceiveQuestMessageResponse_S2C value)
		{
			writer.WriteVarInt(value.questID);
			writer.WriteVarInt(value.targetScore);
			writer.WriteVarInt(value.timeLimit);
		}

		public static QuestStateChangeMessageRequest_C2S _Read_QuestStateChangeMessageRequest_C2S(NetworkReader reader)
		{
			return new QuestStateChangeMessageRequest_C2S
			{
				currentScore = reader.ReadVarInt()
			};
		}

		public static void _Write_QuestStateChangeMessageRequest_C2S(NetworkWriter writer, QuestStateChangeMessageRequest_C2S value)
		{
			writer.WriteVarInt(value.currentScore);
		}

		public static QuestStateChangeMessageResponse_S2C _Read_QuestStateChangeMessageResponse_S2C(NetworkReader reader)
		{
			return new QuestStateChangeMessageResponse_S2C
			{
				currentScore = reader.ReadVarInt()
			};
		}

		public static void _Write_QuestStateChangeMessageResponse_S2C(NetworkWriter writer, QuestStateChangeMessageResponse_S2C value)
		{
			writer.WriteVarInt(value.currentScore);
		}

		public static QuestStartEscapeRequest_C2S _Read_QuestStartEscapeRequest_C2S(NetworkReader reader)
		{
			return new QuestStartEscapeRequest_C2S
			{
				teleportID = reader.ReadVarInt(),
				bellUID = reader.ReadVarULong()
			};
		}

		public static void _Write_QuestStartEscapeRequest_C2S(NetworkWriter writer, QuestStartEscapeRequest_C2S value)
		{
			writer.WriteVarInt(value.teleportID);
			writer.WriteVarULong(value.bellUID);
		}

		public static QuestStartEscapeResponse_S2C _Read_QuestStartEscapeResponse_S2C(NetworkReader reader)
		{
			return new QuestStartEscapeResponse_S2C
			{
				teleportID = reader.ReadVarInt(),
				bellUID = reader.ReadVarULong()
			};
		}

		public static void _Write_QuestStartEscapeResponse_S2C(NetworkWriter writer, QuestStartEscapeResponse_S2C value)
		{
			writer.WriteVarInt(value.teleportID);
			writer.WriteVarULong(value.bellUID);
		}

		public static QuestFinishRequest_C2S _Read_QuestFinishRequest_C2S(NetworkReader reader)
		{
			return new QuestFinishRequest_C2S
			{
				escapedPlayerUIDs = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E(reader),
				currentScore = reader.ReadVarInt()
			};
		}

		public static List<ulong> _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E(NetworkReader reader)
		{
			return reader.ReadList<ulong>();
		}

		public static void _Write_QuestFinishRequest_C2S(NetworkWriter writer, QuestFinishRequest_C2S value)
		{
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E(writer, value.escapedPlayerUIDs);
			writer.WriteVarInt(value.currentScore);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E(NetworkWriter writer, List<ulong> value)
		{
			writer.WriteList(value);
		}

		public static QuestFinishResponse_S2C _Read_QuestFinishResponse_S2C(NetworkReader reader)
		{
			return new QuestFinishResponse_S2C
			{
				escapedPlayerUIDs = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E(reader),
				currentScore = reader.ReadVarInt()
			};
		}

		public static void _Write_QuestFinishResponse_S2C(NetworkWriter writer, QuestFinishResponse_S2C value)
		{
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E(writer, value.escapedPlayerUIDs);
			writer.WriteVarInt(value.currentScore);
		}

		public static ReceiveTaskRequest_C2S _Read_ReceiveTaskRequest_C2S(NetworkReader reader)
		{
			return new ReceiveTaskRequest_C2S
			{
				taskID = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(reader)
			};
		}

		public static void _Write_ReceiveTaskRequest_C2S(NetworkWriter writer, ReceiveTaskRequest_C2S value)
		{
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(writer, value.taskID);
		}

		public static ReceiveTaskResponse_S2C _Read_ReceiveTaskResponse_S2C(NetworkReader reader)
		{
			return new ReceiveTaskResponse_S2C
			{
				taskID = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(reader)
			};
		}

		public static void _Write_ReceiveTaskResponse_S2C(NetworkWriter writer, ReceiveTaskResponse_S2C value)
		{
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E(writer, value.taskID);
		}

		public static TaskInfoChangeRequest_C2S _Read_TaskInfoChangeRequest_C2S(NetworkReader reader)
		{
			return new TaskInfoChangeRequest_C2S
			{
				taskID = reader.ReadVarInt(),
				currentProgress = reader.ReadVarInt()
			};
		}

		public static void _Write_TaskInfoChangeRequest_C2S(NetworkWriter writer, TaskInfoChangeRequest_C2S value)
		{
			writer.WriteVarInt(value.taskID);
			writer.WriteVarInt(value.currentProgress);
		}

		public static TaskInfoChangeResponse_S2C _Read_TaskInfoChangeResponse_S2C(NetworkReader reader)
		{
			return new TaskInfoChangeResponse_S2C
			{
				taskID = reader.ReadVarInt(),
				currentProgress = reader.ReadVarInt()
			};
		}

		public static void _Write_TaskInfoChangeResponse_S2C(NetworkWriter writer, TaskInfoChangeResponse_S2C value)
		{
			writer.WriteVarInt(value.taskID);
			writer.WriteVarInt(value.currentProgress);
		}

		public static StartQuestRequest_C2S _Read_StartQuestRequest_C2S(NetworkReader reader)
		{
			return new StartQuestRequest_C2S
			{
				levelEnterUID = reader.ReadVarULong(),
				questID = reader.ReadVarInt()
			};
		}

		public static void _Write_StartQuestRequest_C2S(NetworkWriter writer, StartQuestRequest_C2S value)
		{
			writer.WriteVarULong(value.levelEnterUID);
			writer.WriteVarInt(value.questID);
		}

		public static StartQuestResponse_S2C _Read_StartQuestResponse_S2C(NetworkReader reader)
		{
			return new StartQuestResponse_S2C
			{
				levelEnterUID = reader.ReadVarULong(),
				questID = reader.ReadVarInt()
			};
		}

		public static void _Write_StartQuestResponse_S2C(NetworkWriter writer, StartQuestResponse_S2C value)
		{
			writer.WriteVarULong(value.levelEnterUID);
			writer.WriteVarInt(value.questID);
		}

		public static ActivateRadioBroadcast_C2S _Read_ActivateRadioBroadcast_C2S(NetworkReader reader)
		{
			return new ActivateRadioBroadcast_C2S
			{
				unitUID = reader.ReadVarULong(),
				hitPoint = reader.ReadVector3()
			};
		}

		public static void _Write_ActivateRadioBroadcast_C2S(NetworkWriter writer, ActivateRadioBroadcast_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVector3(value.hitPoint);
		}

		public static RadioBroadcastState_S2C _Read_RadioBroadcastState_S2C(NetworkReader reader)
		{
			return new RadioBroadcastState_S2C
			{
				unitUID = reader.ReadVarULong(),
				state = _Read_RadioBroadcastState(reader)
			};
		}

		public static RadioBroadcastState _Read_RadioBroadcastState(NetworkReader reader)
		{
			return (RadioBroadcastState)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_RadioBroadcastState_S2C(NetworkWriter writer, RadioBroadcastState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			_Write_RadioBroadcastState(writer, value.state);
		}

		public static void _Write_RadioBroadcastState(NetworkWriter writer, RadioBroadcastState value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static TrickVoiceSense_S2C _Read_TrickVoiceSense_S2C(NetworkReader reader)
		{
			return new TrickVoiceSense_S2C
			{
				teacherUID = reader.ReadVarULong(),
				enabled = reader.ReadBool()
			};
		}

		public static void _Write_TrickVoiceSense_S2C(NetworkWriter writer, TrickVoiceSense_S2C value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteBool(value.enabled);
		}

		public static RadioExercisePoseState _Read_RadioExercisePoseState(NetworkReader reader)
		{
			return new RadioExercisePoseState
			{
				studentUID = reader.ReadVarULong(),
				layoutUID = reader.ReadVarULong(),
				round = reader.ReadVarInt(),
				generation = reader.ReadVarInt(),
				revision = reader.ReadVarInt(),
				participating = reader.ReadBool(),
				trickPose = reader.ReadVarInt(),
				trickStart = reader.ReadDouble(),
				trickEnd = reader.ReadDouble(),
				showtimeMusicStart = reader.ReadDouble(),
				showtimeEnd = reader.ReadDouble(),
				poseOffsetSeconds = reader.ReadFloat(),
				npcLeaderUID = reader.ReadVarULong()
			};
		}

		public static void _Write_RadioExercisePoseState(NetworkWriter writer, RadioExercisePoseState value)
		{
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarULong(value.layoutUID);
			writer.WriteVarInt(value.round);
			writer.WriteVarInt(value.generation);
			writer.WriteVarInt(value.revision);
			writer.WriteBool(value.participating);
			writer.WriteVarInt(value.trickPose);
			writer.WriteDouble(value.trickStart);
			writer.WriteDouble(value.trickEnd);
			writer.WriteDouble(value.showtimeMusicStart);
			writer.WriteDouble(value.showtimeEnd);
			writer.WriteFloat(value.poseOffsetSeconds);
			writer.WriteVarULong(value.npcLeaderUID);
		}

		public static RadioExercisePoseQuery_C2S _Read_RadioExercisePoseQuery_C2S(NetworkReader reader)
		{
			return new RadioExercisePoseQuery_C2S
			{
				studentUID = reader.ReadVarULong(),
				layoutUID = reader.ReadVarULong(),
				round = reader.ReadVarInt()
			};
		}

		public static void _Write_RadioExercisePoseQuery_C2S(NetworkWriter writer, RadioExercisePoseQuery_C2S value)
		{
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarULong(value.layoutUID);
			writer.WriteVarInt(value.round);
		}

		public static JoinRoom_C2S _Read_JoinRoom_C2S(NetworkReader reader)
		{
			return new JoinRoom_C2S
			{
				RoomPlayerInfo = _Read_RoomPlayerInfo(reader),
				PlayerID = reader.ReadString()
			};
		}

		public static RoomPlayerInfo _Read_RoomPlayerInfo(NetworkReader reader)
		{
			return new RoomPlayerInfo
			{
				NetData = _Read_UnitDataNet(reader),
				SeatIndex = reader.ReadVarInt(),
				JoinId = reader.ReadVarUInt(),
				AutoSyncUIDOffset = reader.ReadVarUInt(),
				dissonanceUUID = reader.ReadString(),
				currentFloor = reader.ReadVarInt()
			};
		}

		public static void _Write_JoinRoom_C2S(NetworkWriter writer, JoinRoom_C2S value)
		{
			_Write_RoomPlayerInfo(writer, value.RoomPlayerInfo);
			writer.WriteString(value.PlayerID);
		}

		public static void _Write_RoomPlayerInfo(NetworkWriter writer, RoomPlayerInfo value)
		{
			_Write_UnitDataNet(writer, value.NetData);
			writer.WriteVarInt(value.SeatIndex);
			writer.WriteVarUInt(value.JoinId);
			writer.WriteVarUInt(value.AutoSyncUIDOffset);
			writer.WriteString(value.dissonanceUUID);
			writer.WriteVarInt(value.currentFloor);
		}

		public static RoomSteamIdQuery_C2S _Read_RoomSteamIdQuery_C2S(NetworkReader reader)
		{
			return new RoomSteamIdQuery_C2S
			{
				PlayerUID = reader.ReadVarULong(),
				LocalSteamID = reader.ReadVarULong()
			};
		}

		public static void _Write_RoomSteamIdQuery_C2S(NetworkWriter writer, RoomSteamIdQuery_C2S value)
		{
			writer.WriteVarULong(value.PlayerUID);
			writer.WriteVarULong(value.LocalSteamID);
		}

		public static RoomSteamId_S2C _Read_RoomSteamId_S2C(NetworkReader reader)
		{
			return new RoomSteamId_S2C
			{
				PlayerUID = reader.ReadVarULong(),
				SteamID = reader.ReadVarULong()
			};
		}

		public static void _Write_RoomSteamId_S2C(NetworkWriter writer, RoomSteamId_S2C value)
		{
			writer.WriteVarULong(value.PlayerUID);
			writer.WriteVarULong(value.SteamID);
		}

		public static OtherPlayerComing_S2C _Read_OtherPlayerComing_S2C(NetworkReader reader)
		{
			return new OtherPlayerComing_S2C
			{
				RoomPlayerInfo = _Read_RoomPlayerInfo(reader)
			};
		}

		public static void _Write_OtherPlayerComing_S2C(NetworkWriter writer, OtherPlayerComing_S2C value)
		{
			_Write_RoomPlayerInfo(writer, value.RoomPlayerInfo);
		}

		public static SyncRoomExitsUnits_S2C _Read_SyncRoomExitsUnits_S2C(NetworkReader reader)
		{
			return new SyncRoomExitsUnits_S2C
			{
				AllPlayerInfos = _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerInfo_003E(reader),
				OtherUnits = _Read_System_002ECollections_002EGeneric_002EList_00601_003CUnitDataNet_003E(reader)
			};
		}

		public static List<RoomPlayerInfo> _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerInfo_003E(NetworkReader reader)
		{
			return reader.ReadList<RoomPlayerInfo>();
		}

		public static List<UnitDataNet> _Read_System_002ECollections_002EGeneric_002EList_00601_003CUnitDataNet_003E(NetworkReader reader)
		{
			return reader.ReadList<UnitDataNet>();
		}

		public static void _Write_SyncRoomExitsUnits_S2C(NetworkWriter writer, SyncRoomExitsUnits_S2C value)
		{
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerInfo_003E(writer, value.AllPlayerInfos);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CUnitDataNet_003E(writer, value.OtherUnits);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerInfo_003E(NetworkWriter writer, List<RoomPlayerInfo> value)
		{
			writer.WriteList(value);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CUnitDataNet_003E(NetworkWriter writer, List<UnitDataNet> value)
		{
			writer.WriteList(value);
		}

		public static LeaveRoom_C2S _Read_LeaveRoom_C2S(NetworkReader reader)
		{
			return new LeaveRoom_C2S
			{
				UID = reader.ReadVarULong()
			};
		}

		public static void _Write_LeaveRoom_C2S(NetworkWriter writer, LeaveRoom_C2S value)
		{
			writer.WriteVarULong(value.UID);
		}

		public static LeaveRoom_S2C _Read_LeaveRoom_S2C(NetworkReader reader)
		{
			return new LeaveRoom_S2C
			{
				UID = reader.ReadVarULong(),
				IsHost = reader.ReadBool()
			};
		}

		public static void _Write_LeaveRoom_S2C(NetworkWriter writer, LeaveRoom_S2C value)
		{
			writer.WriteVarULong(value.UID);
			writer.WriteBool(value.IsHost);
		}

		public static EnterLevelSceneResponse _Read_EnterLevelSceneResponse(NetworkReader reader)
		{
			return new EnterLevelSceneResponse
			{
				SceneID = reader.ReadVarInt(),
				PlayerInitData = _Read_System_002ECollections_002EGeneric_002EList_00601_003CLevelPlayerInitData_003E(reader)
			};
		}

		public static List<LevelPlayerInitData> _Read_System_002ECollections_002EGeneric_002EList_00601_003CLevelPlayerInitData_003E(NetworkReader reader)
		{
			return reader.ReadList<LevelPlayerInitData>();
		}

		public static LevelPlayerInitData _Read_LevelPlayerInitData(NetworkReader reader)
		{
			return new LevelPlayerInitData
			{
				UID = reader.ReadVarULong(),
				Position = reader.ReadVector3(),
				Rotation = reader.ReadVector3()
			};
		}

		public static void _Write_EnterLevelSceneResponse(NetworkWriter writer, EnterLevelSceneResponse value)
		{
			writer.WriteVarInt(value.SceneID);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CLevelPlayerInitData_003E(writer, value.PlayerInitData);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CLevelPlayerInitData_003E(NetworkWriter writer, List<LevelPlayerInitData> value)
		{
			writer.WriteList(value);
		}

		public static void _Write_LevelPlayerInitData(NetworkWriter writer, LevelPlayerInitData value)
		{
			writer.WriteVarULong(value.UID);
			writer.WriteVector3(value.Position);
			writer.WriteVector3(value.Rotation);
		}

		public static LeaveLevelSceneResponse _Read_LeaveLevelSceneResponse(NetworkReader reader)
		{
			return new LeaveLevelSceneResponse
			{
				RoomPlayerBackData = _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerBackData_003E(reader)
			};
		}

		public static List<RoomPlayerBackData> _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerBackData_003E(NetworkReader reader)
		{
			return reader.ReadList<RoomPlayerBackData>();
		}

		public static RoomPlayerBackData _Read_RoomPlayerBackData(NetworkReader reader)
		{
			return new RoomPlayerBackData
			{
				UID = reader.ReadVarULong(),
				Position = reader.ReadVector3()
			};
		}

		public static void _Write_LeaveLevelSceneResponse(NetworkWriter writer, LeaveLevelSceneResponse value)
		{
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerBackData_003E(writer, value.RoomPlayerBackData);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerBackData_003E(NetworkWriter writer, List<RoomPlayerBackData> value)
		{
			writer.WriteList(value);
		}

		public static void _Write_RoomPlayerBackData(NetworkWriter writer, RoomPlayerBackData value)
		{
			writer.WriteVarULong(value.UID);
			writer.WriteVector3(value.Position);
		}

		public static SetNameRequest_C2S _Read_SetNameRequest_C2S(NetworkReader reader)
		{
			return new SetNameRequest_C2S
			{
				UID = reader.ReadVarULong(),
				Name = reader.ReadString()
			};
		}

		public static void _Write_SetNameRequest_C2S(NetworkWriter writer, SetNameRequest_C2S value)
		{
			writer.WriteVarULong(value.UID);
			writer.WriteString(value.Name);
		}

		public static SetNameResponse_S2C _Read_SetNameResponse_S2C(NetworkReader reader)
		{
			return new SetNameResponse_S2C
			{
				UID = reader.ReadVarULong(),
				Name = reader.ReadString()
			};
		}

		public static void _Write_SetNameResponse_S2C(NetworkWriter writer, SetNameResponse_S2C value)
		{
			writer.WriteVarULong(value.UID);
			writer.WriteString(value.Name);
		}

		public static PlayerChangeIdentifyRequest_C2S _Read_PlayerChangeIdentifyRequest_C2S(NetworkReader reader)
		{
			return new PlayerChangeIdentifyRequest_C2S
			{
				UID = reader.ReadVarULong(),
				isTeacher = reader.ReadBool(),
				teacherID = reader.ReadVarInt(),
				overridePos = reader.ReadVector3()
			};
		}

		public static void _Write_PlayerChangeIdentifyRequest_C2S(NetworkWriter writer, PlayerChangeIdentifyRequest_C2S value)
		{
			writer.WriteVarULong(value.UID);
			writer.WriteBool(value.isTeacher);
			writer.WriteVarInt(value.teacherID);
			writer.WriteVector3(value.overridePos);
		}

		public static PlayerChangeIdentifyResponse_S2C _Read_PlayerChangeIdentifyResponse_S2C(NetworkReader reader)
		{
			return new PlayerChangeIdentifyResponse_S2C
			{
				netData = _Read_UnitDataNet(reader),
				isTeacher = reader.ReadBool()
			};
		}

		public static void _Write_PlayerChangeIdentifyResponse_S2C(NetworkWriter writer, PlayerChangeIdentifyResponse_S2C value)
		{
			_Write_UnitDataNet(writer, value.netData);
			writer.WriteBool(value.isTeacher);
		}

		public static OtherPlayerChangeIdentifyResponse_S2C _Read_OtherPlayerChangeIdentifyResponse_S2C(NetworkReader reader)
		{
			return new OtherPlayerChangeIdentifyResponse_S2C
			{
				netData = _Read_UnitDataNet(reader),
				isTeacher = reader.ReadBool()
			};
		}

		public static void _Write_OtherPlayerChangeIdentifyResponse_S2C(NetworkWriter writer, OtherPlayerChangeIdentifyResponse_S2C value)
		{
			_Write_UnitDataNet(writer, value.netData);
			writer.WriteBool(value.isTeacher);
		}

		public static RoomKicked_S2C _Read_RoomKicked_S2C(NetworkReader reader)
		{
			return new RoomKicked_S2C
			{
				IsRejoin = reader.ReadBool()
			};
		}

		public static void _Write_RoomKicked_S2C(NetworkWriter writer, RoomKicked_S2C value)
		{
			writer.WriteBool(value.IsRejoin);
		}

		public static RoomSettings_S2C _Read_RoomSettings_S2C(NetworkReader reader)
		{
			return new RoomSettings_S2C
			{
				RoomName = reader.ReadString(),
				IsPrivate = reader.ReadBool(),
				PlayerLimit = reader.ReadVarInt(),
				Players = _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomVoiceState_003E(reader),
				ClassBellHostOnly = reader.ReadBool()
			};
		}

		public static List<RoomVoiceState> _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomVoiceState_003E(NetworkReader reader)
		{
			return reader.ReadList<RoomVoiceState>();
		}

		public static RoomVoiceState _Read_RoomVoiceState(NetworkReader reader)
		{
			return new RoomVoiceState
			{
				PlayerUID = reader.ReadVarULong(),
				SeatIndex = reader.ReadVarInt(),
				VoiceID = reader.ReadString(),
				IsMuted = reader.ReadBool()
			};
		}

		public static void _Write_RoomSettings_S2C(NetworkWriter writer, RoomSettings_S2C value)
		{
			writer.WriteString(value.RoomName);
			writer.WriteBool(value.IsPrivate);
			writer.WriteVarInt(value.PlayerLimit);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomVoiceState_003E(writer, value.Players);
			writer.WriteBool(value.ClassBellHostOnly);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomVoiceState_003E(NetworkWriter writer, List<RoomVoiceState> value)
		{
			writer.WriteList(value);
		}

		public static void _Write_RoomVoiceState(NetworkWriter writer, RoomVoiceState value)
		{
			writer.WriteVarULong(value.PlayerUID);
			writer.WriteVarInt(value.SeatIndex);
			writer.WriteString(value.VoiceID);
			writer.WriteBool(value.IsMuted);
		}

		public static UseSkillMessageRequest_C2S _Read_UseSkillMessageRequest_C2S(NetworkReader reader)
		{
			return new UseSkillMessageRequest_C2S
			{
				userUID = reader.ReadVarULong(),
				targetUID = reader.ReadVarULong(),
				skillID = reader.ReadVarInt()
			};
		}

		public static void _Write_UseSkillMessageRequest_C2S(NetworkWriter writer, UseSkillMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.targetUID);
			writer.WriteVarInt(value.skillID);
		}

		public static UseSkillMessageResponse_S2C _Read_UseSkillMessageResponse_S2C(NetworkReader reader)
		{
			return new UseSkillMessageResponse_S2C
			{
				userUID = reader.ReadVarULong(),
				targetUID = reader.ReadVarULong(),
				skillID = reader.ReadVarInt(),
				intParam1 = reader.ReadVarInt()
			};
		}

		public static void _Write_UseSkillMessageResponse_S2C(NetworkWriter writer, UseSkillMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.targetUID);
			writer.WriteVarInt(value.skillID);
			writer.WriteVarInt(value.intParam1);
		}

		public static AnswerQuestionMessageRequest_C2S _Read_AnswerQuestionMessageRequest_C2S(NetworkReader reader)
		{
			return new AnswerQuestionMessageRequest_C2S
			{
				chooseAnswer = reader.ReadVarInt()
			};
		}

		public static void _Write_AnswerQuestionMessageRequest_C2S(NetworkWriter writer, AnswerQuestionMessageRequest_C2S value)
		{
			writer.WriteVarInt(value.chooseAnswer);
		}

		public static AnswerQuestionMessageResponse_S2C _Read_AnswerQuestionMessageResponse_S2C(NetworkReader reader)
		{
			return new AnswerQuestionMessageResponse_S2C
			{
				chooseAnswer = reader.ReadVarInt()
			};
		}

		public static void _Write_AnswerQuestionMessageResponse_S2C(NetworkWriter writer, AnswerQuestionMessageResponse_S2C value)
		{
			writer.WriteVarInt(value.chooseAnswer);
		}

		public static TeacherStopWatchMessageRequest_C2S _Read_TeacherStopWatchMessageRequest_C2S(NetworkReader reader)
		{
			return new TeacherStopWatchMessageRequest_C2S
			{
				teacherUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong()
			};
		}

		public static void _Write_TeacherStopWatchMessageRequest_C2S(NetworkWriter writer, TeacherStopWatchMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarULong(value.studentUID);
		}

		public static TeacherStopWatchMessageResponse_S2C _Read_TeacherStopWatchMessageResponse_S2C(NetworkReader reader)
		{
			return new TeacherStopWatchMessageResponse_S2C
			{
				teacherUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong()
			};
		}

		public static void _Write_TeacherStopWatchMessageResponse_S2C(NetworkWriter writer, TeacherStopWatchMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarULong(value.studentUID);
		}

		public static TeacherBindStudentMessageRequest_C2S _Read_TeacherBindStudentMessageRequest_C2S(NetworkReader reader)
		{
			return new TeacherBindStudentMessageRequest_C2S
			{
				teacherUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong(),
				pillarUID = reader.ReadVarULong()
			};
		}

		public static void _Write_TeacherBindStudentMessageRequest_C2S(NetworkWriter writer, TeacherBindStudentMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarULong(value.pillarUID);
		}

		public static TeacherBindStudentMessageResponse_S2C _Read_TeacherBindStudentMessageResponse_S2C(NetworkReader reader)
		{
			return new TeacherBindStudentMessageResponse_S2C
			{
				teacherUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong(),
				pillarUID = reader.ReadVarULong(),
				recoveredEnergy = reader.ReadVarInt(),
				pillarBindingVersion = reader.ReadVarUInt()
			};
		}

		public static void _Write_TeacherBindStudentMessageResponse_S2C(NetworkWriter writer, TeacherBindStudentMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarULong(value.pillarUID);
			writer.WriteVarInt(value.recoveredEnergy);
			writer.WriteVarUInt(value.pillarBindingVersion);
		}

		public static StudentReleaseMessageRequest_C2S _Read_StudentReleaseMessageRequest_C2S(NetworkReader reader)
		{
			return new StudentReleaseMessageRequest_C2S
			{
				teacherRequestedDrop = reader.ReadBool(),
				teacherUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong(),
				pillarUID = reader.ReadVarULong(),
				pliersUID = reader.ReadVarULong(),
				pillarBindingVersion = reader.ReadVarUInt()
			};
		}

		public static void _Write_StudentReleaseMessageRequest_C2S(NetworkWriter writer, StudentReleaseMessageRequest_C2S value)
		{
			writer.WriteBool(value.teacherRequestedDrop);
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarULong(value.pillarUID);
			writer.WriteVarULong(value.pliersUID);
			writer.WriteVarUInt(value.pillarBindingVersion);
		}

		public static StudentReleaseMessageResponse_S2C _Read_StudentReleaseMessageResponse_S2C(NetworkReader reader)
		{
			return new StudentReleaseMessageResponse_S2C
			{
				teacherRequestedDrop = reader.ReadBool(),
				rescuerUID = reader.ReadVarULong(),
				pliersUID = reader.ReadVarULong(),
				recentRescuePenaltyUntil = reader.ReadDouble(),
				teacherUID = reader.ReadVarULong(),
				studentUID = reader.ReadVarULong(),
				pillarUID = reader.ReadVarULong(),
				pillarBindingVersion = reader.ReadVarUInt(),
				hasReleasePosition = reader.ReadBool(),
				releasePosition = reader.ReadVector3(),
				releaseBlocked = reader.ReadBool(),
				hasReleaseYaw = reader.ReadBool(),
				releaseYaw = reader.ReadFloat()
			};
		}

		public static void _Write_StudentReleaseMessageResponse_S2C(NetworkWriter writer, StudentReleaseMessageResponse_S2C value)
		{
			writer.WriteBool(value.teacherRequestedDrop);
			writer.WriteVarULong(value.rescuerUID);
			writer.WriteVarULong(value.pliersUID);
			writer.WriteDouble(value.recentRescuePenaltyUntil);
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarULong(value.studentUID);
			writer.WriteVarULong(value.pillarUID);
			writer.WriteVarUInt(value.pillarBindingVersion);
			writer.WriteBool(value.hasReleasePosition);
			writer.WriteVector3(value.releasePosition);
			writer.WriteBool(value.releaseBlocked);
			writer.WriteBool(value.hasReleaseYaw);
			writer.WriteFloat(value.releaseYaw);
		}

		public static SportsEquipmentRequest_C2S _Read_SportsEquipmentRequest_C2S(NetworkReader reader)
		{
			return new SportsEquipmentRequest_C2S
			{
				equipmentUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				expectedVersion = reader.ReadVarUInt(),
				enter = reader.ReadBool()
			};
		}

		public static void _Write_SportsEquipmentRequest_C2S(NetworkWriter writer, SportsEquipmentRequest_C2S value)
		{
			writer.WriteVarULong(value.equipmentUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarUInt(value.expectedVersion);
			writer.WriteBool(value.enter);
		}

		public static SportsEquipmentQuery_C2S _Read_SportsEquipmentQuery_C2S(NetworkReader reader)
		{
			return new SportsEquipmentQuery_C2S
			{
				equipmentUID = reader.ReadVarULong()
			};
		}

		public static void _Write_SportsEquipmentQuery_C2S(NetworkWriter writer, SportsEquipmentQuery_C2S value)
		{
			writer.WriteVarULong(value.equipmentUID);
		}

		public static SportsEquipmentState_S2C _Read_SportsEquipmentState_S2C(NetworkReader reader)
		{
			return new SportsEquipmentState_S2C
			{
				equipmentUID = reader.ReadVarULong(),
				occupantUID = reader.ReadVarULong(),
				releasedUID = reader.ReadVarULong(),
				version = reader.ReadVarUInt(),
				normalExit = reader.ReadBool(),
				exitPosition = reader.ReadVector3()
			};
		}

		public static void _Write_SportsEquipmentState_S2C(NetworkWriter writer, SportsEquipmentState_S2C value)
		{
			writer.WriteVarULong(value.equipmentUID);
			writer.WriteVarULong(value.occupantUID);
			writer.WriteVarULong(value.releasedUID);
			writer.WriteVarUInt(value.version);
			writer.WriteBool(value.normalExit);
			writer.WriteVector3(value.exitPosition);
		}

		public static UnLockAchievement_S2C _Read_UnLockAchievement_S2C(NetworkReader reader)
		{
			return new UnLockAchievement_S2C
			{
				SteamID = reader.ReadVarULong(),
				Key = reader.ReadString(),
				PlayerUID = reader.ReadVarULong()
			};
		}

		public static void _Write_UnLockAchievement_S2C(NetworkWriter writer, UnLockAchievement_S2C value)
		{
			writer.WriteVarULong(value.SteamID);
			writer.WriteString(value.Key);
			writer.WriteVarULong(value.PlayerUID);
		}

		public static StudentCrawlRequest_C2S _Read_StudentCrawlRequest_C2S(NetworkReader reader)
		{
			return new StudentCrawlRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				crawling = reader.ReadBool(),
				hasStandUpPosition = reader.ReadBool(),
				standUpPosition = reader.ReadVector3()
			};
		}

		public static void _Write_StudentCrawlRequest_C2S(NetworkWriter writer, StudentCrawlRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.crawling);
			writer.WriteBool(value.hasStandUpPosition);
			writer.WriteVector3(value.standUpPosition);
		}

		public static StudentCrawlResponse_S2C _Read_StudentCrawlResponse_S2C(NetworkReader reader)
		{
			return new StudentCrawlResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				crawling = reader.ReadBool(),
				hasStandUpPosition = reader.ReadBool(),
				standUpPosition = reader.ReadVector3()
			};
		}

		public static void _Write_StudentCrawlResponse_S2C(NetworkWriter writer, StudentCrawlResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.crawling);
			writer.WriteBool(value.hasStandUpPosition);
			writer.WriteVector3(value.standUpPosition);
		}

		public static TaserFire_C2S _Read_TaserFire_C2S(NetworkReader reader)
		{
			return new TaserFire_C2S
			{
				shot = _Read_TaserFired_S2C(reader)
			};
		}

		public static TaserFired_S2C _Read_TaserFired_S2C(NetworkReader reader)
		{
			return new TaserFired_S2C
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				accepted = reader.ReadBool(),
				origin = reader.ReadVector3(),
				direction = reader.ReadVector3(),
				speed = reader.ReadFloat(),
				range = reader.ReadFloat(),
				radius = reader.ReadFloat(),
				stunDuration = reader.ReadFloat()
			};
		}

		public static void _Write_TaserFire_C2S(NetworkWriter writer, TaserFire_C2S value)
		{
			_Write_TaserFired_S2C(writer, value.shot);
		}

		public static void _Write_TaserFired_S2C(NetworkWriter writer, TaserFired_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteBool(value.accepted);
			writer.WriteVector3(value.origin);
			writer.WriteVector3(value.direction);
			writer.WriteFloat(value.speed);
			writer.WriteFloat(value.range);
			writer.WriteFloat(value.radius);
			writer.WriteFloat(value.stunDuration);
		}

		public static TaserHit_S2C _Read_TaserHit_S2C(NetworkReader reader)
		{
			return new TaserHit_S2C
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				targetUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				stunDuration = reader.ReadFloat(),
				collided = reader.ReadBool()
			};
		}

		public static void _Write_TaserHit_S2C(NetworkWriter writer, TaserHit_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.targetUID);
			writer.WriteVector3(value.position);
			writer.WriteFloat(value.stunDuration);
			writer.WriteBool(value.collided);
		}

		public static TaserImpact_C2S _Read_TaserImpact_C2S(NetworkReader reader)
		{
			return new TaserImpact_C2S
			{
				itemUID = reader.ReadVarULong(),
				targetUID = reader.ReadVarULong(),
				dronePilotUID = reader.ReadVarULong(),
				droneToken = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				collided = reader.ReadBool()
			};
		}

		public static void _Write_TaserImpact_C2S(NetworkWriter writer, TaserImpact_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.targetUID);
			writer.WriteVarULong(value.dronePilotUID);
			writer.WriteVarULong(value.droneToken);
			writer.WriteVector3(value.position);
			writer.WriteBool(value.collided);
		}

		public static TeacherSlashFire_C2S _Read_TeacherSlashFire_C2S(NetworkReader reader)
		{
			return new TeacherSlashFire_C2S
			{
				sequence = reader.ReadVarUInt(),
				vertical = reader.ReadBool(),
				eraser = reader.ReadBool(),
				origin = reader.ReadVector3(),
				direction = reader.ReadVector3()
			};
		}

		public static void _Write_TeacherSlashFire_C2S(NetworkWriter writer, TeacherSlashFire_C2S value)
		{
			writer.WriteVarUInt(value.sequence);
			writer.WriteBool(value.vertical);
			writer.WriteBool(value.eraser);
			writer.WriteVector3(value.origin);
			writer.WriteVector3(value.direction);
		}

		public static TeacherSlashFired_S2C _Read_TeacherSlashFired_S2C(NetworkReader reader)
		{
			return new TeacherSlashFired_S2C
			{
				teacherUID = reader.ReadVarULong(),
				sequence = reader.ReadVarUInt(),
				vertical = reader.ReadBool(),
				eraser = reader.ReadBool(),
				origin = reader.ReadVector3(),
				direction = reader.ReadVector3(),
				boxSize = reader.ReadVector3(),
				speed = reader.ReadFloat(),
				range = reader.ReadFloat()
			};
		}

		public static void _Write_TeacherSlashFired_S2C(NetworkWriter writer, TeacherSlashFired_S2C value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarUInt(value.sequence);
			writer.WriteBool(value.vertical);
			writer.WriteBool(value.eraser);
			writer.WriteVector3(value.origin);
			writer.WriteVector3(value.direction);
			writer.WriteVector3(value.boxSize);
			writer.WriteFloat(value.speed);
			writer.WriteFloat(value.range);
		}

		public static TeacherSlashEnd_C2S _Read_TeacherSlashEnd_C2S(NetworkReader reader)
		{
			return new TeacherSlashEnd_C2S
			{
				sequence = reader.ReadVarUInt(),
				position = reader.ReadVector3(),
				collided = reader.ReadBool(),
				hitCharacter = reader.ReadBool(),
				eraserTargetUIDs = _Read_System_002EUInt64_005B_005D(reader)
			};
		}

		public static void _Write_TeacherSlashEnd_C2S(NetworkWriter writer, TeacherSlashEnd_C2S value)
		{
			writer.WriteVarUInt(value.sequence);
			writer.WriteVector3(value.position);
			writer.WriteBool(value.collided);
			writer.WriteBool(value.hitCharacter);
			_Write_System_002EUInt64_005B_005D(writer, value.eraserTargetUIDs);
		}

		public static TeacherSlashDroneHit_C2S _Read_TeacherSlashDroneHit_C2S(NetworkReader reader)
		{
			return new TeacherSlashDroneHit_C2S
			{
				sequence = reader.ReadVarUInt(),
				pilotUID = reader.ReadVarULong(),
				token = reader.ReadVarULong()
			};
		}

		public static void _Write_TeacherSlashDroneHit_C2S(NetworkWriter writer, TeacherSlashDroneHit_C2S value)
		{
			writer.WriteVarUInt(value.sequence);
			writer.WriteVarULong(value.pilotUID);
			writer.WriteVarULong(value.token);
		}

		public static TeacherSlashEnded_S2C _Read_TeacherSlashEnded_S2C(NetworkReader reader)
		{
			return new TeacherSlashEnded_S2C
			{
				teacherUID = reader.ReadVarULong(),
				sequence = reader.ReadVarUInt(),
				position = reader.ReadVector3(),
				collided = reader.ReadBool(),
				hitCharacter = reader.ReadBool()
			};
		}

		public static void _Write_TeacherSlashEnded_S2C(NetworkWriter writer, TeacherSlashEnded_S2C value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteVarUInt(value.sequence);
			writer.WriteVector3(value.position);
			writer.WriteBool(value.collided);
			writer.WriteBool(value.hitCharacter);
		}

		public static ToiletRequest_C2S _Read_ToiletRequest_C2S(NetworkReader reader)
		{
			return new ToiletRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				itemUID = reader.ReadVarULong(),
				operation = _Read_ToiletOperation(reader)
			};
		}

		public static ToiletOperation _Read_ToiletOperation(NetworkReader reader)
		{
			return (ToiletOperation)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_ToiletRequest_C2S(NetworkWriter writer, ToiletRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.itemUID);
			_Write_ToiletOperation(writer, value.operation);
		}

		public static void _Write_ToiletOperation(NetworkWriter writer, ToiletOperation value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static ToiletState_S2C _Read_ToiletState_S2C(NetworkReader reader)
		{
			return new ToiletState_S2C
			{
				unitUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				itemUID = reader.ReadVarULong(),
				operation = _Read_ToiletOperation(reader),
				value = reader.ReadBool(),
				flush = reader.ReadBool(),
				mountingPoint = _Read_MountingPointDataNet(reader),
				flushEndTime = reader.ReadDouble(),
				flushPauseTime = reader.ReadDouble()
			};
		}

		public static void _Write_ToiletState_S2C(NetworkWriter writer, ToiletState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.itemUID);
			_Write_ToiletOperation(writer, value.operation);
			writer.WriteBool(value.value);
			writer.WriteBool(value.flush);
			_Write_MountingPointDataNet(writer, value.mountingPoint);
			writer.WriteDouble(value.flushEndTime);
			writer.WriteDouble(value.flushPauseTime);
		}

		public static ToiletLeftoversDrop_C2S _Read_ToiletLeftoversDrop_C2S(NetworkReader reader)
		{
			return new ToiletLeftoversDrop_C2S
			{
				ItemUID = reader.ReadVarULong(),
				SeatUID = reader.ReadVarULong(),
				RequestID = reader.ReadVarUInt(),
				Position = reader.ReadVector3(),
				Rotation = reader.ReadVector3(),
				Direction = reader.ReadVector3()
			};
		}

		public static void _Write_ToiletLeftoversDrop_C2S(NetworkWriter writer, ToiletLeftoversDrop_C2S value)
		{
			writer.WriteVarULong(value.ItemUID);
			writer.WriteVarULong(value.SeatUID);
			writer.WriteVarUInt(value.RequestID);
			writer.WriteVector3(value.Position);
			writer.WriteVector3(value.Rotation);
			writer.WriteVector3(value.Direction);
		}

		public static ToiletLeftoversDrop_S2C _Read_ToiletLeftoversDrop_S2C(NetworkReader reader)
		{
			return new ToiletLeftoversDrop_S2C
			{
				ItemUID = reader.ReadVarULong(),
				PlayerUID = reader.ReadVarULong(),
				RequestID = reader.ReadVarUInt(),
				DropID = reader.ReadVarUInt(),
				Position = reader.ReadVector3(),
				Rotation = reader.ReadVector3()
			};
		}

		public static void _Write_ToiletLeftoversDrop_S2C(NetworkWriter writer, ToiletLeftoversDrop_S2C value)
		{
			writer.WriteVarULong(value.ItemUID);
			writer.WriteVarULong(value.PlayerUID);
			writer.WriteVarUInt(value.RequestID);
			writer.WriteVarUInt(value.DropID);
			writer.WriteVector3(value.Position);
			writer.WriteVector3(value.Rotation);
		}

		public static InteractionRejected_S2C _Read_InteractionRejected_S2C(NetworkReader reader)
		{
			return new InteractionRejected_S2C
			{
				key = reader.ReadString()
			};
		}

		public static void _Write_InteractionRejected_S2C(NetworkWriter writer, InteractionRejected_S2C value)
		{
			writer.WriteString(value.key);
		}

		public static BroomSweep_C2S _Read_BroomSweep_C2S(NetworkReader reader)
		{
			return new BroomSweep_C2S
			{
				userUID = reader.ReadVarULong(),
				broomUID = reader.ReadVarULong(),
				leftoversUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BroomSweep_C2S(NetworkWriter writer, BroomSweep_C2S value)
		{
			writer.WriteVarULong(value.userUID);
			writer.WriteVarULong(value.broomUID);
			writer.WriteVarULong(value.leftoversUID);
		}

		public static BroomSweepItemFound_S2C _Read_BroomSweepItemFound_S2C(NetworkReader reader)
		{
			return new BroomSweepItemFound_S2C
			{
				playerUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BroomSweepItemFound_S2C(NetworkWriter writer, BroomSweepItemFound_S2C value)
		{
			writer.WriteVarULong(value.playerUID);
		}

		public static SyncPlayerPose_S2C _Read_SyncPlayerPose_S2C(NetworkReader reader)
		{
			return new SyncPlayerPose_S2C
			{
				Pose = reader.ReadSyncPlayerPoseRequest(),
				UnitID = reader.ReadVarUInt(),
				ServerTick = reader.ReadVarInt()
			};
		}

		public static void _Write_SyncPlayerPose_S2C(NetworkWriter writer, SyncPlayerPose_S2C value)
		{
			writer.WriteSyncPlayerPoseRequest(value.Pose);
			writer.WriteVarUInt(value.UnitID);
			writer.WriteVarInt(value.ServerTick);
		}

		public static UnitDestroyMessageRequest_C2S _Read_UnitDestroyMessageRequest_C2S(NetworkReader reader)
		{
			return new UnitDestroyMessageRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				nextFrameBack = reader.ReadBool()
			};
		}

		public static void _Write_UnitDestroyMessageRequest_C2S(NetworkWriter writer, UnitDestroyMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.nextFrameBack);
		}

		public static ItemUseCompleted_C2S _Read_ItemUseCompleted_C2S(NetworkReader reader)
		{
			return new ItemUseCompleted_C2S
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong()
			};
		}

		public static void _Write_ItemUseCompleted_C2S(NetworkWriter writer, ItemUseCompleted_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
		}

		public static FoodOpenRequest_C2S _Read_FoodOpenRequest_C2S(NetworkReader reader)
		{
			return new FoodOpenRequest_C2S
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong()
			};
		}

		public static void _Write_FoodOpenRequest_C2S(NetworkWriter writer, FoodOpenRequest_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
		}

		public static FoodOpened_S2C _Read_FoodOpened_S2C(NetworkReader reader)
		{
			return new FoodOpened_S2C
			{
				itemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_FoodOpened_S2C(NetworkWriter writer, FoodOpened_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
		}

		public static UnitDestroyMessageResponse_S2C _Read_UnitDestroyMessageResponse_S2C(NetworkReader reader)
		{
			return new UnitDestroyMessageResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				nextFrameBack = reader.ReadBool()
			};
		}

		public static void _Write_UnitDestroyMessageResponse_S2C(NetworkWriter writer, UnitDestroyMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.nextFrameBack);
		}

		public static BubbleGumScaleRequest_C2S _Read_BubbleGumScaleRequest_C2S(NetworkReader reader)
		{
			return new BubbleGumScaleRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				curScale = reader.ReadVarInt()
			};
		}

		public static void _Write_BubbleGumScaleRequest_C2S(NetworkWriter writer, BubbleGumScaleRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarInt(value.curScale);
		}

		public static BubbleGumScaleResponse_C2S _Read_BubbleGumScaleResponse_C2S(NetworkReader reader)
		{
			return new BubbleGumScaleResponse_C2S
			{
				unitUID = reader.ReadVarULong(),
				curScale = reader.ReadVarInt()
			};
		}

		public static void _Write_BubbleGumScaleResponse_C2S(NetworkWriter writer, BubbleGumScaleResponse_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVarInt(value.curScale);
		}

		public static UnitCreateByMarkSyncMessageRequest_C2S _Read_UnitCreateByMarkSyncMessageRequest_C2S(NetworkReader reader)
		{
			return new UnitCreateByMarkSyncMessageRequest_C2S
			{
				RequestId = reader.ReadVarUInt()
			};
		}

		public static void _Write_UnitCreateByMarkSyncMessageRequest_C2S(NetworkWriter writer, UnitCreateByMarkSyncMessageRequest_C2S value)
		{
			writer.WriteVarUInt(value.RequestId);
		}

		public static UnitPoseCatchup_C2S _Read_UnitPoseCatchup_C2S(NetworkReader reader)
		{
			return default;
		}

		public static void _Write_UnitPoseCatchup_C2S(NetworkWriter writer, UnitPoseCatchup_C2S value)
		{
		}

		public static UnitCreateByMarkSyncMessageResponse_S2C _Read_UnitCreateByMarkSyncMessageResponse_S2C(NetworkReader reader)
		{
			return new UnitCreateByMarkSyncMessageResponse_S2C
			{
				RequestId = reader.ReadVarUInt(),
				Offset = reader.ReadVarInt(),
				IsLast = reader.ReadBool(),
				Entries = _Read_System_002ECollections_002EGeneric_002EList_00601_003CMarkedUnitSpawn_003E(reader)
			};
		}

		public static List<MarkedUnitSpawn> _Read_System_002ECollections_002EGeneric_002EList_00601_003CMarkedUnitSpawn_003E(NetworkReader reader)
		{
			return reader.ReadList<MarkedUnitSpawn>();
		}

		public static void _Write_UnitCreateByMarkSyncMessageResponse_S2C(NetworkWriter writer, UnitCreateByMarkSyncMessageResponse_S2C value)
		{
			writer.WriteVarUInt(value.RequestId);
			writer.WriteVarInt(value.Offset);
			writer.WriteBool(value.IsLast);
			_Write_System_002ECollections_002EGeneric_002EList_00601_003CMarkedUnitSpawn_003E(writer, value.Entries);
		}

		public static void _Write_System_002ECollections_002EGeneric_002EList_00601_003CMarkedUnitSpawn_003E(NetworkWriter writer, List<MarkedUnitSpawn> value)
		{
			writer.WriteList(value);
		}

		public static DrawerStateMessageRequest_C2S _Read_DrawerStateMessageRequest_C2S(NetworkReader reader)
		{
			return new DrawerStateMessageRequest_C2S
			{
				requestID = reader.ReadVarULong(),
				unitUID = reader.ReadVarULong(),
				openState = reader.ReadBool()
			};
		}

		public static void _Write_DrawerStateMessageRequest_C2S(NetworkWriter writer, DrawerStateMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.requestID);
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.openState);
		}

		public static DrawerAddItemRequest_C2S _Read_DrawerAddItemRequest_C2S(NetworkReader reader)
		{
			return new DrawerAddItemRequest_C2S
			{
				drawerUID = reader.ReadVarULong(),
				requestID = reader.ReadVarUInt(),
				itemID = reader.ReadVarInt()
			};
		}

		public static void _Write_DrawerAddItemRequest_C2S(NetworkWriter writer, DrawerAddItemRequest_C2S value)
		{
			writer.WriteVarULong(value.drawerUID);
			writer.WriteVarUInt(value.requestID);
			writer.WriteVarInt(value.itemID);
		}

		public static DrawerAddItemResponse_S2C _Read_DrawerAddItemResponse_S2C(NetworkReader reader)
		{
			return new DrawerAddItemResponse_S2C
			{
				drawerUID = reader.ReadVarULong(),
				requestID = reader.ReadVarUInt(),
				itemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_DrawerAddItemResponse_S2C(NetworkWriter writer, DrawerAddItemResponse_S2C value)
		{
			writer.WriteVarULong(value.drawerUID);
			writer.WriteVarUInt(value.requestID);
			writer.WriteVarULong(value.itemUID);
		}

		public static ChairSittedMessageRequest_C2S _Read_ChairSittedMessageRequest_C2S(NetworkReader reader)
		{
			return new ChairSittedMessageRequest_C2S
			{
				playerUID = reader.ReadVarULong(),
				chairUID = reader.ReadVarULong(),
				isSit = reader.ReadBool()
			};
		}

		public static void _Write_ChairSittedMessageRequest_C2S(NetworkWriter writer, ChairSittedMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarULong(value.chairUID);
			writer.WriteBool(value.isSit);
		}

		public static ChairSittedMessageResponse_S2C _Read_ChairSittedMessageResponse_S2C(NetworkReader reader)
		{
			return new ChairSittedMessageResponse_S2C
			{
				playerUID = reader.ReadVarULong(),
				chairUID = reader.ReadVarULong(),
				isSit = reader.ReadBool()
			};
		}

		public static void _Write_ChairSittedMessageResponse_S2C(NetworkWriter writer, ChairSittedMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.playerUID);
			writer.WriteVarULong(value.chairUID);
			writer.WriteBool(value.isSit);
		}

		public static BookStateChangeMessageRequest_C2S _Read_BookStateChangeMessageRequest_C2S(NetworkReader reader)
		{
			return new BookStateChangeMessageRequest_C2S
			{
				requestID = reader.ReadVarUInt(),
				turnPage = reader.ReadBool(),
				expectedPage = reader.ReadVarInt(),
				bookUID = reader.ReadVarULong(),
				chairUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				isHeld = reader.ReadBool(),
				State = _Read_EBookState(reader)
			};
		}

		public static EBookState _Read_EBookState(NetworkReader reader)
		{
			return (EBookState)reader.ReadVarInt();
		}

		public static void _Write_BookStateChangeMessageRequest_C2S(NetworkWriter writer, BookStateChangeMessageRequest_C2S value)
		{
			writer.WriteVarUInt(value.requestID);
			writer.WriteBool(value.turnPage);
			writer.WriteVarInt(value.expectedPage);
			writer.WriteVarULong(value.bookUID);
			writer.WriteVarULong(value.chairUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteBool(value.isHeld);
			_Write_EBookState(writer, value.State);
		}

		public static void _Write_EBookState(NetworkWriter writer, EBookState value)
		{
			writer.WriteVarInt((int)value);
		}

		public static UseItemMessageRequest_C2S _Read_UseItemMessageRequest_C2S(NetworkReader reader)
		{
			return new UseItemMessageRequest_C2S
			{
				itemUID = reader.ReadVarULong(),
				foodBitesTaken = reader.ReadVarInt()
			};
		}

		public static void _Write_UseItemMessageRequest_C2S(NetworkWriter writer, UseItemMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarInt(value.foodBitesTaken);
		}

		public static UseItemMessageResponse_S2C _Read_UseItemMessageResponse_S2C(NetworkReader reader)
		{
			return new UseItemMessageResponse_S2C
			{
				itemUID = reader.ReadVarULong(),
				foodBitesTaken = reader.ReadVarInt()
			};
		}

		public static void _Write_UseItemMessageResponse_S2C(NetworkWriter writer, UseItemMessageResponse_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarInt(value.foodBitesTaken);
		}

		public static UnitTeleportPositionMessageRequest_C2S _Read_UnitTeleportPositionMessageRequest_C2S(NetworkReader reader)
		{
			return new UnitTeleportPositionMessageRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				position = reader.ReadVector3(),
				rotation = reader.ReadVector3(),
				floor = reader.ReadVarInt()
			};
		}

		public static void _Write_UnitTeleportPositionMessageRequest_C2S(NetworkWriter writer, UnitTeleportPositionMessageRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteVector3(value.position);
			writer.WriteVector3(value.rotation);
			writer.WriteVarInt(value.floor);
		}

		public static UnitAddForceMessageRequest_C2S _Read_UnitAddForceMessageRequest_C2S(NetworkReader reader)
		{
			return new UnitAddForceMessageRequest_C2S
			{
				isThrow = reader.ReadBool(),
				throwerUID = reader.ReadVarULong(),
				predictionId = reader.ReadVarUInt(),
				unitUID = reader.ReadVarULong(),
				force = reader.ReadVector3(),
				forceMode = _Read_UnityEngine_002EForceMode(reader),
				startPos = reader.ReadVector3()
			};
		}

		public static ForceMode _Read_UnityEngine_002EForceMode(NetworkReader reader)
		{
			return (ForceMode)reader.ReadVarInt();
		}

		public static void _Write_UnitAddForceMessageRequest_C2S(NetworkWriter writer, UnitAddForceMessageRequest_C2S value)
		{
			writer.WriteBool(value.isThrow);
			writer.WriteVarULong(value.throwerUID);
			writer.WriteVarUInt(value.predictionId);
			writer.WriteVarULong(value.unitUID);
			writer.WriteVector3(value.force);
			_Write_UnityEngine_002EForceMode(writer, value.forceMode);
			writer.WriteVector3(value.startPos);
		}

		public static void _Write_UnityEngine_002EForceMode(NetworkWriter writer, ForceMode value)
		{
			writer.WriteVarInt((int)value);
		}

		public static UnitAddForceMessageResponse_S2C _Read_UnitAddForceMessageResponse_S2C(NetworkReader reader)
		{
			return new UnitAddForceMessageResponse_S2C
			{
				isThrow = reader.ReadBool(),
				throwerUID = reader.ReadVarULong(),
				predictionId = reader.ReadVarUInt(),
				flightId = reader.ReadVarUInt(),
				serverTick = reader.ReadVarInt(),
				unitUID = reader.ReadVarULong(),
				force = reader.ReadVector3(),
				forceMode = _Read_UnityEngine_002EForceMode(reader),
				startPos = reader.ReadVector3()
			};
		}

		public static void _Write_UnitAddForceMessageResponse_S2C(NetworkWriter writer, UnitAddForceMessageResponse_S2C value)
		{
			writer.WriteBool(value.isThrow);
			writer.WriteVarULong(value.throwerUID);
			writer.WriteVarUInt(value.predictionId);
			writer.WriteVarUInt(value.flightId);
			writer.WriteVarInt(value.serverTick);
			writer.WriteVarULong(value.unitUID);
			writer.WriteVector3(value.force);
			_Write_UnityEngine_002EForceMode(writer, value.forceMode);
			writer.WriteVector3(value.startPos);
		}

		public static BubbleInMouseRequest_C2S _Read_BubbleInMouseRequest_C2S(NetworkReader reader)
		{
			return new BubbleInMouseRequest_C2S
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BubbleInMouseRequest_C2S(NetworkWriter writer, BubbleInMouseRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static BubbleInMouseResponse_S2C _Read_BubbleInMouseResponse_S2C(NetworkReader reader)
		{
			return new BubbleInMouseResponse_S2C
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_BubbleInMouseResponse_S2C(NetworkWriter writer, BubbleInMouseResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static SmokeActiveRequest_C2S _Read_SmokeActiveRequest_C2S(NetworkReader reader)
		{
			return new SmokeActiveRequest_C2S
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_SmokeActiveRequest_C2S(NetworkWriter writer, SmokeActiveRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static SmokeActiveResponse_S2C _Read_SmokeActiveResponse_S2C(NetworkReader reader)
		{
			return new SmokeActiveResponse_S2C
			{
				unitUID = reader.ReadVarULong()
			};
		}

		public static void _Write_SmokeActiveResponse_S2C(NetworkWriter writer, SmokeActiveResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
		}

		public static SpawnFxSyncRequest_C2S _Read_SpawnFxSyncRequest_C2S(NetworkReader reader)
		{
			return new SpawnFxSyncRequest_C2S
			{
				EffectId = reader.ReadVarInt(),
				CreaterUID = reader.ReadVarULong(),
				Power = reader.ReadFloat(),
				BornPosition = reader.ReadVector3(),
				BornRotation = reader.ReadVector3()
			};
		}

		public static void _Write_SpawnFxSyncRequest_C2S(NetworkWriter writer, SpawnFxSyncRequest_C2S value)
		{
			writer.WriteVarInt(value.EffectId);
			writer.WriteVarULong(value.CreaterUID);
			writer.WriteFloat(value.Power);
			writer.WriteVector3(value.BornPosition);
			writer.WriteVector3(value.BornRotation);
		}

		public static SpawnFxSyncResponse_S2C _Read_SpawnFxSyncResponse_S2C(NetworkReader reader)
		{
			return new SpawnFxSyncResponse_S2C
			{
				EffectId = reader.ReadVarInt(),
				CreaterUID = reader.ReadVarULong(),
				Power = reader.ReadFloat(),
				BornPosition = reader.ReadVector3(),
				BornRotation = reader.ReadVector3()
			};
		}

		public static void _Write_SpawnFxSyncResponse_S2C(NetworkWriter writer, SpawnFxSyncResponse_S2C value)
		{
			writer.WriteVarInt(value.EffectId);
			writer.WriteVarULong(value.CreaterUID);
			writer.WriteFloat(value.Power);
			writer.WriteVector3(value.BornPosition);
			writer.WriteVector3(value.BornRotation);
		}

		public static RecycleFxSyncRequest_C2S _Read_RecycleFxSyncRequest_C2S(NetworkReader reader)
		{
			return new RecycleFxSyncRequest_C2S
			{
				CfgID = reader.ReadVarInt(),
				OwerUID = reader.ReadVarULong()
			};
		}

		public static void _Write_RecycleFxSyncRequest_C2S(NetworkWriter writer, RecycleFxSyncRequest_C2S value)
		{
			writer.WriteVarInt(value.CfgID);
			writer.WriteVarULong(value.OwerUID);
		}

		public static RecycleFxSyncResponse_S2C _Read_RecycleFxSyncResponse_S2C(NetworkReader reader)
		{
			return new RecycleFxSyncResponse_S2C
			{
				CfgID = reader.ReadVarInt(),
				OwerUID = reader.ReadVarULong()
			};
		}

		public static void _Write_RecycleFxSyncResponse_S2C(NetworkWriter writer, RecycleFxSyncResponse_S2C value)
		{
			writer.WriteVarInt(value.CfgID);
			writer.WriteVarULong(value.OwerUID);
		}

		public static SpawnFxEffectRequest_C2S _Read_SpawnFxEffectRequest_C2S(NetworkReader reader)
		{
			return new SpawnFxEffectRequest_C2S
			{
				EffectId = reader.ReadVarInt(),
				FromUID = reader.ReadVarULong(),
				Power = reader.ReadFloat(),
				BornPosition = reader.ReadVector3(),
				Offset = reader.ReadVector3(),
				duration = reader.ReadFloat(),
				PartType = _Read_EUnitPartType(reader),
				flashTiming = _Read_FlashFaceTiming(reader)
			};
		}

		public static FlashFaceTiming _Read_FlashFaceTiming(NetworkReader reader)
		{
			return new FlashFaceTiming
			{
				startAt = reader.ReadDouble(),
				endAt = reader.ReadDouble(),
				recovery = reader.ReadFloat()
			};
		}

		public static void _Write_SpawnFxEffectRequest_C2S(NetworkWriter writer, SpawnFxEffectRequest_C2S value)
		{
			writer.WriteVarInt(value.EffectId);
			writer.WriteVarULong(value.FromUID);
			writer.WriteFloat(value.Power);
			writer.WriteVector3(value.BornPosition);
			writer.WriteVector3(value.Offset);
			writer.WriteFloat(value.duration);
			_Write_EUnitPartType(writer, value.PartType);
			_Write_FlashFaceTiming(writer, value.flashTiming);
		}

		public static void _Write_FlashFaceTiming(NetworkWriter writer, FlashFaceTiming value)
		{
			writer.WriteDouble(value.startAt);
			writer.WriteDouble(value.endAt);
			writer.WriteFloat(value.recovery);
		}

		public static SpawnFxEffectResponse_S2C _Read_SpawnFxEffectResponse_S2C(NetworkReader reader)
		{
			return new SpawnFxEffectResponse_S2C
			{
				EffectId = reader.ReadVarInt(),
				FromUID = reader.ReadVarULong(),
				Power = reader.ReadFloat(),
				BornPosition = reader.ReadVector3(),
				Offset = reader.ReadVector3(),
				duration = reader.ReadFloat(),
				PartType = _Read_EUnitPartType(reader),
				flashTiming = _Read_FlashFaceTiming(reader)
			};
		}

		public static void _Write_SpawnFxEffectResponse_S2C(NetworkWriter writer, SpawnFxEffectResponse_S2C value)
		{
			writer.WriteVarInt(value.EffectId);
			writer.WriteVarULong(value.FromUID);
			writer.WriteFloat(value.Power);
			writer.WriteVector3(value.BornPosition);
			writer.WriteVector3(value.Offset);
			writer.WriteFloat(value.duration);
			_Write_EUnitPartType(writer, value.PartType);
			_Write_FlashFaceTiming(writer, value.flashTiming);
		}

		public static RecycleFxEffectRequest_C2S _Read_RecycleFxEffectRequest_C2S(NetworkReader reader)
		{
			return new RecycleFxEffectRequest_C2S
			{
				EffectId = reader.ReadVarInt(),
				FromUID = reader.ReadVarULong()
			};
		}

		public static void _Write_RecycleFxEffectRequest_C2S(NetworkWriter writer, RecycleFxEffectRequest_C2S value)
		{
			writer.WriteVarInt(value.EffectId);
			writer.WriteVarULong(value.FromUID);
		}

		public static RecycleFxEffectResponse_S2C _Read_RecycleFxEffectResponse_S2C(NetworkReader reader)
		{
			return new RecycleFxEffectResponse_S2C
			{
				EffectId = reader.ReadVarInt(),
				FromUID = reader.ReadVarULong()
			};
		}

		public static void _Write_RecycleFxEffectResponse_S2C(NetworkWriter writer, RecycleFxEffectResponse_S2C value)
		{
			writer.WriteVarInt(value.EffectId);
			writer.WriteVarULong(value.FromUID);
		}

		public static TeacherBookReadingRequest_C2S _Read_TeacherBookReadingRequest_C2S(NetworkReader reader)
		{
			return new TeacherBookReadingRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				isReading = reader.ReadBool()
			};
		}

		public static void _Write_TeacherBookReadingRequest_C2S(NetworkWriter writer, TeacherBookReadingRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.isReading);
		}

		public static TeacherBookReadingResponse_S2C _Read_TeacherBookReadingResponse_S2C(NetworkReader reader)
		{
			return new TeacherBookReadingResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				isReading = reader.ReadBool()
			};
		}

		public static void _Write_TeacherBookReadingResponse_S2C(NetworkWriter writer, TeacherBookReadingResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.isReading);
		}

		public static ChalkHitRequest_C2S _Read_ChalkHitRequest_C2S(NetworkReader reader)
		{
			return new ChalkHitRequest_C2S
			{
				StunType = _Read_EStunType(reader),
				TeacherUID = reader.ReadVarULong(),
				UnitUID = reader.ReadVarULong(),
				Position = reader.ReadVector3(),
				ChalkUID = reader.ReadVarULong(),
				HorizontalSlashStunReduction = reader.ReadFloat()
			};
		}

		public static EStunType _Read_EStunType(NetworkReader reader)
		{
			return (EStunType)reader.ReadVarInt();
		}

		public static void _Write_ChalkHitRequest_C2S(NetworkWriter writer, ChalkHitRequest_C2S value)
		{
			_Write_EStunType(writer, value.StunType);
			writer.WriteVarULong(value.TeacherUID);
			writer.WriteVarULong(value.UnitUID);
			writer.WriteVector3(value.Position);
			writer.WriteVarULong(value.ChalkUID);
			writer.WriteFloat(value.HorizontalSlashStunReduction);
		}

		public static void _Write_EStunType(NetworkWriter writer, EStunType value)
		{
			writer.WriteVarInt((int)value);
		}

		public static ChalkHitConfirmed_S2C _Read_ChalkHitConfirmed_S2C(NetworkReader reader)
		{
			return new ChalkHitConfirmed_S2C
			{
				ChalkUID = reader.ReadVarULong(),
				UnitUID = reader.ReadVarULong(),
				Position = reader.ReadVector3(),
				PlayerUID = reader.ReadVarULong(),
				SteamID = reader.ReadVarULong()
			};
		}

		public static void _Write_ChalkHitConfirmed_S2C(NetworkWriter writer, ChalkHitConfirmed_S2C value)
		{
			writer.WriteVarULong(value.ChalkUID);
			writer.WriteVarULong(value.UnitUID);
			writer.WriteVector3(value.Position);
			writer.WriteVarULong(value.PlayerUID);
			writer.WriteVarULong(value.SteamID);
		}

		public static StudentGetStunRequest_C2S _Read_StudentGetStunRequest_C2S(NetworkReader reader)
		{
			return new StudentGetStunRequest_C2S
			{
				unitUID = reader.ReadVarULong(),
				isStun = reader.ReadBool(),
				stunType = _Read_EStunType(reader)
			};
		}

		public static void _Write_StudentGetStunRequest_C2S(NetworkWriter writer, StudentGetStunRequest_C2S value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.isStun);
			_Write_EStunType(writer, value.stunType);
		}

		public static StudentGetStunResponse_S2C _Read_StudentGetStunResponse_S2C(NetworkReader reader)
		{
			return new StudentGetStunResponse_S2C
			{
				unitUID = reader.ReadVarULong(),
				isStun = reader.ReadBool(),
				stunType = _Read_EStunType(reader),
				horizontalSlashStunReduction = reader.ReadFloat()
			};
		}

		public static void _Write_StudentGetStunResponse_S2C(NetworkWriter writer, StudentGetStunResponse_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			writer.WriteBool(value.isStun);
			_Write_EStunType(writer, value.stunType);
			writer.WriteFloat(value.horizontalSlashStunReduction);
		}

		public static PhoneLightStateRequest_C2S _Read_PhoneLightStateRequest_C2S(NetworkReader reader)
		{
			return new PhoneLightStateRequest_C2S
			{
				UnitUID = reader.ReadVarULong(),
				HolderUID = reader.ReadVarULong(),
				RequestID = reader.ReadVarUInt(),
				Active = reader.ReadBool()
			};
		}

		public static void _Write_PhoneLightStateRequest_C2S(NetworkWriter writer, PhoneLightStateRequest_C2S value)
		{
			writer.WriteVarULong(value.UnitUID);
			writer.WriteVarULong(value.HolderUID);
			writer.WriteVarUInt(value.RequestID);
			writer.WriteBool(value.Active);
		}

		public static PhoneLightStateResponse_S2C _Read_PhoneLightStateResponse_S2C(NetworkReader reader)
		{
			return new PhoneLightStateResponse_S2C
			{
				UnitUID = reader.ReadVarULong(),
				HolderUID = reader.ReadVarULong(),
				RequesterUID = reader.ReadVarULong(),
				RequestID = reader.ReadVarUInt(),
				Active = reader.ReadBool()
			};
		}

		public static void _Write_PhoneLightStateResponse_S2C(NetworkWriter writer, PhoneLightStateResponse_S2C value)
		{
			writer.WriteVarULong(value.UnitUID);
			writer.WriteVarULong(value.HolderUID);
			writer.WriteVarULong(value.RequesterUID);
			writer.WriteVarUInt(value.RequestID);
			writer.WriteBool(value.Active);
		}

		public static PlayerInvisibilityRequest_C2S _Read_PlayerInvisibilityRequest_C2S(NetworkReader reader)
		{
			return new PlayerInvisibilityRequest_C2S
			{
				Invisible = reader.ReadBool()
			};
		}

		public static void _Write_PlayerInvisibilityRequest_C2S(NetworkWriter writer, PlayerInvisibilityRequest_C2S value)
		{
			writer.WriteBool(value.Invisible);
		}

		public static PlayerInvisibilityState_S2C _Read_PlayerInvisibilityState_S2C(NetworkReader reader)
		{
			return new PlayerInvisibilityState_S2C
			{
				UnitUID = reader.ReadVarULong(),
				Invisible = reader.ReadBool(),
				PotionEndsAt = reader.ReadDouble()
			};
		}

		public static void _Write_PlayerInvisibilityState_S2C(NetworkWriter writer, PlayerInvisibilityState_S2C value)
		{
			writer.WriteVarULong(value.UnitUID);
			writer.WriteBool(value.Invisible);
			writer.WriteDouble(value.PotionEndsAt);
		}

		public static DrinkInvisibilityPotion_C2S _Read_DrinkInvisibilityPotion_C2S(NetworkReader reader)
		{
			return new DrinkInvisibilityPotion_C2S
			{
				ItemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_DrinkInvisibilityPotion_C2S(NetworkWriter writer, DrinkInvisibilityPotion_C2S value)
		{
			writer.WriteVarULong(value.ItemUID);
		}

		public static CloakRescueRequest_C2S _Read_CloakRescueRequest_C2S(NetworkReader reader)
		{
			return new CloakRescueRequest_C2S
			{
				Rescuing = reader.ReadBool()
			};
		}

		public static void _Write_CloakRescueRequest_C2S(NetworkWriter writer, CloakRescueRequest_C2S value)
		{
			writer.WriteBool(value.Rescuing);
		}

		public static CloakRescueState_S2C _Read_CloakRescueState_S2C(NetworkReader reader)
		{
			return new CloakRescueState_S2C
			{
				UnitUID = reader.ReadVarULong(),
				Rescuing = reader.ReadBool()
			};
		}

		public static void _Write_CloakRescueState_S2C(NetworkWriter writer, CloakRescueState_S2C value)
		{
			writer.WriteVarULong(value.UnitUID);
			writer.WriteBool(value.Rescuing);
		}

		public static DrinkSpeedPotion_C2S _Read_DrinkSpeedPotion_C2S(NetworkReader reader)
		{
			return new DrinkSpeedPotion_C2S
			{
				ItemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_DrinkSpeedPotion_C2S(NetworkWriter writer, DrinkSpeedPotion_C2S value)
		{
			writer.WriteVarULong(value.ItemUID);
		}

		public static SpeedPotionState_S2C _Read_SpeedPotionState_S2C(NetworkReader reader)
		{
			return new SpeedPotionState_S2C
			{
				UnitUID = reader.ReadVarULong(),
				State = _Read_SpeedPotionState(reader)
			};
		}

		public static void _Write_SpeedPotionState_S2C(NetworkWriter writer, SpeedPotionState_S2C value)
		{
			writer.WriteVarULong(value.UnitUID);
			_Write_SpeedPotionState(writer, value.State);
		}

		public static DrinkShrinkPotion_C2S _Read_DrinkShrinkPotion_C2S(NetworkReader reader)
		{
			return new DrinkShrinkPotion_C2S
			{
				ItemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_DrinkShrinkPotion_C2S(NetworkWriter writer, DrinkShrinkPotion_C2S value)
		{
			writer.WriteVarULong(value.ItemUID);
		}

		public static PlayerSizeRestored_C2S _Read_PlayerSizeRestored_C2S(NetworkReader reader)
		{
			return new PlayerSizeRestored_C2S
			{
				EndsAt = reader.ReadDouble(),
				Relocated = reader.ReadBool(),
				Position = reader.ReadVector3()
			};
		}

		public static void _Write_PlayerSizeRestored_C2S(NetworkWriter writer, PlayerSizeRestored_C2S value)
		{
			writer.WriteDouble(value.EndsAt);
			writer.WriteBool(value.Relocated);
			writer.WriteVector3(value.Position);
		}

		public static ShrinkPotionState_S2C _Read_ShrinkPotionState_S2C(NetworkReader reader)
		{
			return new ShrinkPotionState_S2C
			{
				UnitUID = reader.ReadVarULong(),
				EndsAt = reader.ReadDouble()
			};
		}

		public static void _Write_ShrinkPotionState_S2C(NetworkWriter writer, ShrinkPotionState_S2C value)
		{
			writer.WriteVarULong(value.UnitUID);
			writer.WriteDouble(value.EndsAt);
		}

		public static PlayerSizeRelocation_S2C _Read_PlayerSizeRelocation_S2C(NetworkReader reader)
		{
			return new PlayerSizeRelocation_S2C
			{
				UnitUID = reader.ReadVarULong(),
				EndsAt = reader.ReadDouble(),
				Position = reader.ReadVector3()
			};
		}

		public static void _Write_PlayerSizeRelocation_S2C(NetworkWriter writer, PlayerSizeRelocation_S2C value)
		{
			writer.WriteVarULong(value.UnitUID);
			writer.WriteDouble(value.EndsAt);
			writer.WriteVector3(value.Position);
		}

		public static EdgegapAdmissionMessage _Read_EdgegapAdmissionMessage(NetworkReader reader)
		{
			return new EdgegapAdmissionMessage
			{
				Proof = reader.ReadString(),
				Confirmation = reader.ReadString()
			};
		}

		public static void _Write_EdgegapAdmissionMessage(NetworkWriter writer, EdgegapAdmissionMessage value)
		{
			writer.WriteString(value.Proof);
			writer.WriteString(value.Confirmation);
		}

		public static EdgegapAdmissionAccepted _Read_EdgegapAdmissionAccepted(NetworkReader reader)
		{
			return new EdgegapAdmissionAccepted
			{
				RoomId = reader.ReadString(),
				Generation = reader.ReadString(),
				AdmissionId = reader.ReadString()
			};
		}

		public static void _Write_EdgegapAdmissionAccepted(NetworkWriter writer, EdgegapAdmissionAccepted value)
		{
			writer.WriteString(value.RoomId);
			writer.WriteString(value.Generation);
			writer.WriteString(value.AdmissionId);
		}

		public static ExamItemRequest _Read_ExamItemRequest(NetworkReader reader)
		{
			return new ExamItemRequest
			{
				RequestID = reader.ReadVarUInt(),
				Epoch = reader.ReadVarUInt(),
				ItemUID = reader.ReadVarULong(),
				UserUID = reader.ReadVarULong(),
				Operation = _Read_ExamItemOperation(reader),
				Revision = reader.ReadVarUInt()
			};
		}

		public static ExamItemOperation _Read_ExamItemOperation(NetworkReader reader)
		{
			return (ExamItemOperation)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_ExamItemRequest(NetworkWriter writer, ExamItemRequest value)
		{
			writer.WriteVarUInt(value.RequestID);
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.ItemUID);
			writer.WriteVarULong(value.UserUID);
			_Write_ExamItemOperation(writer, value.Operation);
			writer.WriteVarUInt(value.Revision);
		}

		public static void _Write_ExamItemOperation(NetworkWriter writer, ExamItemOperation value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static ExamItemResult _Read_ExamItemResult(NetworkReader reader)
		{
			return new ExamItemResult
			{
				RequestID = reader.ReadVarUInt(),
				Epoch = reader.ReadVarUInt(),
				Unavailable = reader.ReadBool(),
				ItemUID = reader.ReadVarULong(),
				UserUID = reader.ReadVarULong(),
				State = _Read_ExamItemNet(reader),
				Memorized = reader.ReadBool(),
				AlreadyAnswered = reader.ReadBool(),
				QuestionNumber = reader.ReadVarInt(),
				Duration = reader.ReadFloat()
			};
		}

		public static void _Write_ExamItemResult(NetworkWriter writer, ExamItemResult value)
		{
			writer.WriteVarUInt(value.RequestID);
			writer.WriteVarUInt(value.Epoch);
			writer.WriteBool(value.Unavailable);
			writer.WriteVarULong(value.ItemUID);
			writer.WriteVarULong(value.UserUID);
			_Write_ExamItemNet(writer, value.State);
			writer.WriteBool(value.Memorized);
			writer.WriteBool(value.AlreadyAnswered);
			writer.WriteVarInt(value.QuestionNumber);
			writer.WriteFloat(value.Duration);
		}

		public static ExamStudentSnapshot _Read_ExamStudentSnapshot(NetworkReader reader)
		{
			return new ExamStudentSnapshot
			{
				Epoch = reader.ReadVarUInt(),
				UserUID = reader.ReadVarULong(),
				Revision = reader.ReadVarUInt(),
				LastRequestID = reader.ReadVarUInt(),
				Completed = _Read_System_002EInt32_005B_005D(reader),
				Inspirations = _Read_ExamInspirationNet_005B_005D(reader)
			};
		}

		public static int[] _Read_System_002EInt32_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<int>();
		}

		public static ExamInspirationNet[] _Read_ExamInspirationNet_005B_005D(NetworkReader reader)
		{
			return reader.ReadArray<ExamInspirationNet>();
		}

		public static ExamInspirationNet _Read_ExamInspirationNet(NetworkReader reader)
		{
			return new ExamInspirationNet
			{
				Number = reader.ReadVarInt(),
				ExpiresAt = reader.ReadDouble(),
				Duration = reader.ReadDouble()
			};
		}

		public static void _Write_ExamStudentSnapshot(NetworkWriter writer, ExamStudentSnapshot value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.UserUID);
			writer.WriteVarUInt(value.Revision);
			writer.WriteVarUInt(value.LastRequestID);
			_Write_System_002EInt32_005B_005D(writer, value.Completed);
			_Write_ExamInspirationNet_005B_005D(writer, value.Inspirations);
		}

		public static void _Write_System_002EInt32_005B_005D(NetworkWriter writer, int[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_ExamInspirationNet_005B_005D(NetworkWriter writer, ExamInspirationNet[] value)
		{
			writer.WriteArray(value);
		}

		public static void _Write_ExamInspirationNet(NetworkWriter writer, ExamInspirationNet value)
		{
			writer.WriteVarInt(value.Number);
			writer.WriteDouble(value.ExpiresAt);
			writer.WriteDouble(value.Duration);
		}

		public static ExamPaperSnapshot _Read_ExamPaperSnapshot(NetworkReader reader)
		{
			return new ExamPaperSnapshot
			{
				Epoch = reader.ReadVarUInt(),
				PaperUID = reader.ReadVarULong(),
				StudentUID = reader.ReadVarULong(),
				Revision = reader.ReadVarUInt(),
				Completed = _Read_System_002EInt32_005B_005D(reader)
			};
		}

		public static void _Write_ExamPaperSnapshot(NetworkWriter writer, ExamPaperSnapshot value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.PaperUID);
			writer.WriteVarULong(value.StudentUID);
			writer.WriteVarUInt(value.Revision);
			_Write_System_002EInt32_005B_005D(writer, value.Completed);
		}

		public static ExamPaperAnswerDelta _Read_ExamPaperAnswerDelta(NetworkReader reader)
		{
			return new ExamPaperAnswerDelta
			{
				Epoch = reader.ReadVarUInt(),
				PaperUID = reader.ReadVarULong(),
				StudentUID = reader.ReadVarULong(),
				Revision = reader.ReadVarUInt(),
				InternalQuestion = reader.ReadVarInt()
			};
		}

		public static void _Write_ExamPaperAnswerDelta(NetworkWriter writer, ExamPaperAnswerDelta value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.PaperUID);
			writer.WriteVarULong(value.StudentUID);
			writer.WriteVarUInt(value.Revision);
			writer.WriteVarInt(value.InternalQuestion);
		}

		public static ExamInspirationDelta _Read_ExamInspirationDelta(NetworkReader reader)
		{
			return new ExamInspirationDelta
			{
				Epoch = reader.ReadVarUInt(),
				UserUID = reader.ReadVarULong(),
				Revision = reader.ReadVarUInt(),
				Inspiration = _Read_ExamInspirationNet(reader),
				Additional = _Read_ExamInspirationNet_005B_005D(reader)
			};
		}

		public static void _Write_ExamInspirationDelta(NetworkWriter writer, ExamInspirationDelta value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.UserUID);
			writer.WriteVarUInt(value.Revision);
			_Write_ExamInspirationNet(writer, value.Inspiration);
			_Write_ExamInspirationNet_005B_005D(writer, value.Additional);
		}

		public static ExamItemSnapshot _Read_ExamItemSnapshot(NetworkReader reader)
		{
			return new ExamItemSnapshot
			{
				Epoch = reader.ReadVarUInt(),
				ItemUID = reader.ReadVarULong(),
				State = _Read_ExamItemNet(reader)
			};
		}

		public static void _Write_ExamItemSnapshot(NetworkWriter writer, ExamItemSnapshot value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.ItemUID);
			_Write_ExamItemNet(writer, value.State);
		}

		public static ExamWriteRequest _Read_ExamWriteRequest(NetworkReader reader)
		{
			return new ExamWriteRequest
			{
				Epoch = reader.ReadVarUInt(),
				PaperUID = reader.ReadVarULong(),
				RequestID = reader.ReadVarUInt(),
				Operation = _Read_ExamWriteOperation(reader),
				Question = reader.ReadVarInt(),
				PeekStudentUID = reader.ReadVarULong()
			};
		}

		public static ExamWriteOperation _Read_ExamWriteOperation(NetworkReader reader)
		{
			return (ExamWriteOperation)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_ExamWriteRequest(NetworkWriter writer, ExamWriteRequest value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.PaperUID);
			writer.WriteVarUInt(value.RequestID);
			_Write_ExamWriteOperation(writer, value.Operation);
			writer.WriteVarInt(value.Question);
			writer.WriteVarULong(value.PeekStudentUID);
		}

		public static void _Write_ExamWriteOperation(NetworkWriter writer, ExamWriteOperation value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static ExamAnswerFinished_C2S _Read_ExamAnswerFinished_C2S(NetworkReader reader)
		{
			return new ExamAnswerFinished_C2S
			{
				Epoch = reader.ReadVarUInt(),
				StudentUID = reader.ReadVarULong(),
				PaperUID = reader.ReadVarULong(),
				Question = reader.ReadVarInt(),
				RequestID = reader.ReadVarUInt()
			};
		}

		public static void _Write_ExamAnswerFinished_C2S(NetworkWriter writer, ExamAnswerFinished_C2S value)
		{
			writer.WriteVarUInt(value.Epoch);
			writer.WriteVarULong(value.StudentUID);
			writer.WriteVarULong(value.PaperUID);
			writer.WriteVarInt(value.Question);
			writer.WriteVarUInt(value.RequestID);
		}

		public static CampusTrafficHit _Read_CampusTrafficHit(NetworkReader reader)
		{
			return new CampusTrafficHit
			{
				carUID = reader.ReadVarULong(),
				playerUID = reader.ReadVarULong(),
				firstContact = reader.ReadBool(),
				pushesAside = reader.ReadBool(),
				pushedPosition = reader.ReadVector3()
			};
		}

		public static void _Write_CampusTrafficHit(NetworkWriter writer, CampusTrafficHit value)
		{
			writer.WriteVarULong(value.carUID);
			writer.WriteVarULong(value.playerUID);
			writer.WriteBool(value.firstContact);
			writer.WriteBool(value.pushesAside);
			writer.WriteVector3(value.pushedPosition);
		}

		public static CampusTrafficQuery_C2S _Read_CampusTrafficQuery_C2S(NetworkReader reader)
		{
			return new CampusTrafficQuery_C2S
			{
				crosswalkUID = reader.ReadVarULong()
			};
		}

		public static void _Write_CampusTrafficQuery_C2S(NetworkWriter writer, CampusTrafficQuery_C2S value)
		{
			writer.WriteVarULong(value.crosswalkUID);
		}

		public static CampusTrafficState_S2C _Read_CampusTrafficState_S2C(NetworkReader reader)
		{
			return new CampusTrafficState_S2C
			{
				crosswalkUID = reader.ReadVarULong(),
				vehiclePhaseStart = reader.ReadDouble()
			};
		}

		public static void _Write_CampusTrafficState_S2C(NetworkWriter writer, CampusTrafficState_S2C value)
		{
			writer.WriteVarULong(value.crosswalkUID);
			writer.WriteDouble(value.vehiclePhaseStart);
		}

		public static CampusGateAlarm_S2C _Read_CampusGateAlarm_S2C(NetworkReader reader)
		{
			return new CampusGateAlarm_S2C
			{
				scannerUID = reader.ReadVarULong(),
				carrierUIDs = _Read_System_002EUInt64_005B_005D(reader)
			};
		}

		public static void _Write_CampusGateAlarm_S2C(NetworkWriter writer, CampusGateAlarm_S2C value)
		{
			writer.WriteVarULong(value.scannerUID);
			_Write_System_002EUInt64_005B_005D(writer, value.carrierUIDs);
		}

		public static RingFakeClassBell_C2S _Read_RingFakeClassBell_C2S(NetworkReader reader)
		{
			return new RingFakeClassBell_C2S
			{
				itemUID = reader.ReadVarULong()
			};
		}

		public static void _Write_RingFakeClassBell_C2S(NetworkWriter writer, RingFakeClassBell_C2S value)
		{
			writer.WriteVarULong(value.itemUID);
		}

		public static FakeClassBellRang_S2C _Read_FakeClassBellRang_S2C(NetworkReader reader)
		{
			return new FakeClassBellRang_S2C
			{
				itemUID = reader.ReadVarULong(),
				userUID = reader.ReadVarULong(),
				roomIndex = reader.ReadVarInt()
			};
		}

		public static void _Write_FakeClassBellRang_S2C(NetworkWriter writer, FakeClassBellRang_S2C value)
		{
			writer.WriteVarULong(value.itemUID);
			writer.WriteVarULong(value.userUID);
			writer.WriteVarInt(value.roomIndex);
		}

		public static CampusDetectorAlarm _Read_CampusDetectorAlarm(NetworkReader reader)
		{
			return new CampusDetectorAlarm
			{
				deviceUID = reader.ReadVarULong(),
				active = reader.ReadBool()
			};
		}

		public static void _Write_CampusDetectorAlarm(NetworkWriter writer, CampusDetectorAlarm value)
		{
			writer.WriteVarULong(value.deviceUID);
			writer.WriteBool(value.active);
		}

		public static SurveillanceCameraState_S2C _Read_SurveillanceCameraState_S2C(NetworkReader reader)
		{
			return new SurveillanceCameraState_S2C
			{
				unitUID = reader.ReadVarULong(),
				state = _Read_SurveillanceCameraState(reader),
				endTime = reader.ReadDouble(),
				targetUID = reader.ReadVarULong()
			};
		}

		public static SurveillanceCameraState _Read_SurveillanceCameraState(NetworkReader reader)
		{
			return (SurveillanceCameraState)NetworkReaderExtensions.ReadByte(reader);
		}

		public static void _Write_SurveillanceCameraState_S2C(NetworkWriter writer, SurveillanceCameraState_S2C value)
		{
			writer.WriteVarULong(value.unitUID);
			_Write_SurveillanceCameraState(writer, value.state);
			writer.WriteDouble(value.endTime);
			writer.WriteVarULong(value.targetUID);
		}

		public static void _Write_SurveillanceCameraState(NetworkWriter writer, SurveillanceCameraState value)
		{
			NetworkWriterExtensions.WriteByte(writer, (byte)value);
		}

		public static TeacherExhaustionRequest_C2S _Read_TeacherExhaustionRequest_C2S(NetworkReader reader)
		{
			return new TeacherExhaustionRequest_C2S
			{
				exhausted = reader.ReadBool()
			};
		}

		public static void _Write_TeacherExhaustionRequest_C2S(NetworkWriter writer, TeacherExhaustionRequest_C2S value)
		{
			writer.WriteBool(value.exhausted);
		}

		public static TeacherExhaustionState_S2C _Read_TeacherExhaustionState_S2C(NetworkReader reader)
		{
			return new TeacherExhaustionState_S2C
			{
				teacherUID = reader.ReadVarULong(),
				exhausted = reader.ReadBool()
			};
		}

		public static void _Write_TeacherExhaustionState_S2C(NetworkWriter writer, TeacherExhaustionState_S2C value)
		{
			writer.WriteVarULong(value.teacherUID);
			writer.WriteBool(value.exhausted);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		public static void InitReadWriters()
		{
			Writer<byte>.write = NetworkWriterExtensions.WriteByte;
			Writer<byte?>.write = NetworkWriterExtensions.WriteByteNullable;
			Writer<sbyte>.write = NetworkWriterExtensions.WriteSByte;
			Writer<sbyte?>.write = NetworkWriterExtensions.WriteSByteNullable;
			Writer<char>.write = NetworkWriterExtensions.WriteChar;
			Writer<char?>.write = NetworkWriterExtensions.WriteCharNullable;
			Writer<bool>.write = NetworkWriterExtensions.WriteBool;
			Writer<bool?>.write = NetworkWriterExtensions.WriteBoolNullable;
			Writer<short>.write = NetworkWriterExtensions.WriteShort;
			Writer<short?>.write = NetworkWriterExtensions.WriteShortNullable;
			Writer<ushort>.write = NetworkWriterExtensions.WriteUShort;
			Writer<ushort?>.write = NetworkWriterExtensions.WriteUShortNullable;
			Writer<int>.write = NetworkWriterExtensions.WriteVarInt;
			Writer<int?>.write = NetworkWriterExtensions.WriteIntNullable;
			Writer<uint>.write = NetworkWriterExtensions.WriteVarUInt;
			Writer<uint?>.write = NetworkWriterExtensions.WriteUIntNullable;
			Writer<long>.write = NetworkWriterExtensions.WriteVarLong;
			Writer<long?>.write = NetworkWriterExtensions.WriteLongNullable;
			Writer<ulong>.write = NetworkWriterExtensions.WriteVarULong;
			Writer<ulong?>.write = NetworkWriterExtensions.WriteULongNullable;
			Writer<float>.write = NetworkWriterExtensions.WriteFloat;
			Writer<float?>.write = NetworkWriterExtensions.WriteFloatNullable;
			Writer<double>.write = NetworkWriterExtensions.WriteDouble;
			Writer<double?>.write = NetworkWriterExtensions.WriteDoubleNullable;
			Writer<decimal>.write = NetworkWriterExtensions.WriteDecimal;
			Writer<decimal?>.write = NetworkWriterExtensions.WriteDecimalNullable;
			Writer<Half>.write = NetworkWriterExtensions.WriteHalf;
			Writer<string>.write = NetworkWriterExtensions.WriteString;
			Writer<byte[]>.write = NetworkWriterExtensions.WriteBytesAndSize;
			Writer<ArraySegment<byte>>.write = NetworkWriterExtensions.WriteArraySegmentAndSize;
			Writer<Vector2>.write = NetworkWriterExtensions.WriteVector2;
			Writer<Vector2?>.write = NetworkWriterExtensions.WriteVector2Nullable;
			Writer<Vector3>.write = NetworkWriterExtensions.WriteVector3;
			Writer<Vector3?>.write = NetworkWriterExtensions.WriteVector3Nullable;
			Writer<Vector4>.write = NetworkWriterExtensions.WriteVector4;
			Writer<Vector4?>.write = NetworkWriterExtensions.WriteVector4Nullable;
			Writer<Vector2Int>.write = NetworkWriterExtensions.WriteVector2Int;
			Writer<Vector2Int?>.write = NetworkWriterExtensions.WriteVector2IntNullable;
			Writer<Vector3Int>.write = NetworkWriterExtensions.WriteVector3Int;
			Writer<Vector3Int?>.write = NetworkWriterExtensions.WriteVector3IntNullable;
			Writer<Color>.write = NetworkWriterExtensions.WriteColor;
			Writer<Color?>.write = NetworkWriterExtensions.WriteColorNullable;
			Writer<Color32>.write = NetworkWriterExtensions.WriteColor32;
			Writer<Color32?>.write = NetworkWriterExtensions.WriteColor32Nullable;
			Writer<Quaternion>.write = NetworkWriterExtensions.WriteQuaternion;
			Writer<Quaternion?>.write = NetworkWriterExtensions.WriteQuaternionNullable;
			Writer<Rect>.write = NetworkWriterExtensions.WriteRect;
			Writer<Rect?>.write = NetworkWriterExtensions.WriteRectNullable;
			Writer<Plane>.write = NetworkWriterExtensions.WritePlane;
			Writer<Plane?>.write = NetworkWriterExtensions.WritePlaneNullable;
			Writer<Ray>.write = NetworkWriterExtensions.WriteRay;
			Writer<Ray?>.write = NetworkWriterExtensions.WriteRayNullable;
			Writer<LayerMask>.write = NetworkWriterExtensions.WriteLayerMask;
			Writer<LayerMask?>.write = NetworkWriterExtensions.WriteLayerMaskNullable;
			Writer<Matrix4x4>.write = NetworkWriterExtensions.WriteMatrix4x4;
			Writer<Matrix4x4?>.write = NetworkWriterExtensions.WriteMatrix4x4Nullable;
			Writer<Guid>.write = NetworkWriterExtensions.WriteGuid;
			Writer<Guid?>.write = NetworkWriterExtensions.WriteGuidNullable;
			Writer<NetworkIdentity>.write = NetworkWriterExtensions.WriteNetworkIdentity;
			Writer<NetworkBehaviour>.write = NetworkWriterExtensions.WriteNetworkBehaviour;
			Writer<Transform>.write = NetworkWriterExtensions.WriteTransform;
			Writer<GameObject>.write = NetworkWriterExtensions.WriteGameObject;
			Writer<Uri>.write = NetworkWriterExtensions.WriteUri;
			Writer<Texture2D>.write = NetworkWriterExtensions.WriteTexture2D;
			Writer<Sprite>.write = NetworkWriterExtensions.WriteSprite;
			Writer<DateTime>.write = NetworkWriterExtensions.WriteDateTime;
			Writer<DateTime?>.write = NetworkWriterExtensions.WriteDateTimeNullable;
			Writer<TimeSnapshotMessage>.write = _Write_Mirror_002ETimeSnapshotMessage;
			Writer<ReadyMessage>.write = _Write_Mirror_002EReadyMessage;
			Writer<NotReadyMessage>.write = _Write_Mirror_002ENotReadyMessage;
			Writer<AddPlayerMessage>.write = _Write_Mirror_002EAddPlayerMessage;
			Writer<SceneMessage>.write = _Write_Mirror_002ESceneMessage;
			Writer<SceneOperation>.write = _Write_Mirror_002ESceneOperation;
			Writer<CommandMessage>.write = _Write_Mirror_002ECommandMessage;
			Writer<RpcMessage>.write = _Write_Mirror_002ERpcMessage;
			Writer<SpawnMessage>.write = _Write_Mirror_002ESpawnMessage;
			Writer<SpawnFlags>.write = _Write_Mirror_002ESpawnFlags;
			Writer<ChangeOwnerMessage>.write = _Write_Mirror_002EChangeOwnerMessage;
			Writer<ObjectSpawnStartedMessage>.write = _Write_Mirror_002EObjectSpawnStartedMessage;
			Writer<ObjectSpawnFinishedMessage>.write = _Write_Mirror_002EObjectSpawnFinishedMessage;
			Writer<ObjectDestroyMessage>.write = _Write_Mirror_002EObjectDestroyMessage;
			Writer<ObjectHideMessage>.write = _Write_Mirror_002EObjectHideMessage;
			Writer<EntityStateMessage>.write = _Write_Mirror_002EEntityStateMessage;
			Writer<NetworkPingMessage>.write = _Write_Mirror_002ENetworkPingMessage;
			Writer<NetworkPongMessage>.write = _Write_Mirror_002ENetworkPongMessage;
			Writer<SyncData>.write = SyncDataReaderWriter.WriteSyncData;
			Writer<PredictedSyncData>.write = PredictedSyncDataReadWrite.WritePredictedSyncData;
			Writer<ServerRequest>.write = _Write_Mirror_002EDiscovery_002EServerRequest;
			Writer<ServerResponse>.write = _Write_Mirror_002EDiscovery_002EServerResponse;
			Writer<ChangeAnimationRequest_C2S>.write = AnimationMessageSerialization.WriteChangeAnimationRequest;
			Writer<ChangeAnimationResponse_S2C>.write = AnimationMessageSerialization.WriteChangeAnimationResponse;
			Writer<BalloonBlowState_S2C>.write = BalloonMessageSerialization.WriteBalloonBlowState;
			Writer<BalloonFlightState_S2C>.write = BalloonMessageSerialization.WriteBalloonFlightState;
			Writer<ClassroomUnitSpawn>.write = ClassroomUnitSpawnSerialization.WriteClassroomUnitSpawn;
			Writer<DoodleRequest>.write = DoodleBatchSerialization.WriteDoodleRequest;
			Writer<DoodleQuery>.write = DoodleBatchSerialization.WriteDoodleQuery;
			Writer<DoodleStateBatch>.write = DoodleBatchSerialization.WriteDoodleStateBatch;
			Writer<DroneFlightNet>.write = DroneFlightSerialization.WriteDroneFlight;
			Writer<ExpressionRequest_C2S>.write = ExpressionMessageSerialization.WriteExpressionRequest;
			Writer<ExpressionState_S2C>.write = ExpressionMessageSerialization.WriteExpressionState;
			Writer<SteamRoomInvite_S2C>.write = LoginMessageSerialization.WriteSteamRoomInvite;
			Writer<Login_C2S>.write = LoginMessageSerialization.WriteLoginRequest;
			Writer<Login_S2C>.write = LoginMessageSerialization.WriteLoginResponse;
			Writer<JoinRoom_S2C>.write = JoinRoomResponseSerialization.WriteJoinRoomResponse;
			Writer<RoomRuleSettings_S2C>.write = RoomRuleSettingsSerialization.WriteRoomRuleSettings;
			Writer<RoomRuleValue>.write = RoomRuleSettingsSerialization.WriteRoomRuleValue;
			Writer<UnitStateMessageRequest_C2S>.write = UnitStateMessageSerialization.WriteUnitStateRequest;
			Writer<UnitStateMessageResponse_S2C>.write = UnitStateMessageSerialization.WriteUnitStateResponse;
			Writer<StudentNpcBorn_S2C>.write = StudentNpcBornSerialization.WriteStudentNpcBorn;
			Writer<ClassroomDrawerItemBorn_S2C>.write = ClassroomDrawerItemBornSerialization.WriteClassroomDrawerItemBorn;
			Writer<UnitMountingPointChange_C2S>.write = UnitMountingPointChangeSerialization.WriteMountRequest;
			Writer<UnitMountingPointChange_S2C>.write = UnitMountingPointChangeSerialization.WriteUnitMountingPointChange;
			Writer<MarkedUnitSpawn>.write = MarkedUnitSpawnSerialization.WriteMarkedUnitSpawn;
			Writer<DrawerStateMessageResponse_S2C>.write = DrawerStateSerialization.WriteDrawerState;
			Writer<BookStateChangeMessageResponse_S2C>.write = BookStateChangeSerialization.WriteBookStateChange;
			Writer<UOSInviteCredentials_S2C>.write = UOSInviteCredentialsSerialization.WriteUOSInviteCredentials;
			Writer<PlaySoundRequest>.write = AudioMessageSerialization.WritePlaySoundRequest;
			Writer<PlaySoundResponse>.write = AudioMessageSerialization.WritePlaySoundResponse;
			Writer<SyncTransform_C2S>.write = SyncTransformMessageSerialization.WriteSyncTransformRequest;
			Writer<SyncTransform_S2C>.write = SyncTransformMessageSerialization.WriteSyncTransformResponse;
			Writer<SyncHeadTransform_C2S>.write = SyncTransformMessageSerialization.WriteSyncHeadTransformRequest;
			Writer<SyncHeadTransform_S2C>.write = SyncTransformMessageSerialization.WriteSyncHeadTransformResponse;
			Writer<SyncPlayerPose_C2S>.write = SyncTransformMessageSerialization.WriteSyncPlayerPoseRequest;
			Writer<UnitBornMessageRequest_C2S>.write = UnitBornMessageSerialization.WriteUnitBornRequest;
			Writer<UnitBornMessageResponse_S2C>.write = UnitBornMessageSerialization.WriteUnitBornResponse;
			Writer<ExamSyncRequest>.write = ExamSyncRequestSerialization.WriteExamSyncRequest;
			Writer<ExamWriteResult>.write = ExamWriteResultSerialization.WriteExamWriteResult;
			Writer<DissonanceNetworkMessage>.write = DissonanceNetworkMessageExtensions.Serialize;
			Writer<NpcShieldRequest_C2S>.write = _Write_NpcShieldRequest_C2S;
			Writer<NpcShieldResponse_S2C>.write = _Write_NpcShieldResponse_S2C;
			Writer<ConveyorItemBorn_S2C>.write = _Write_ConveyorItemBorn_S2C;
			Writer<ConveyorBeltPhase_S2C>.write = _Write_ConveyorBeltPhase_S2C;
			Writer<ConveyorBeltState_S2C>.write = _Write_ConveyorBeltState_S2C;
			Writer<ulong[]>.write = _Write_System_002EUInt64_005B_005D;
			Writer<ConveyorReturn_C2S>.write = _Write_ConveyorReturn_C2S;
			Writer<ConveyorReturn_S2C>.write = _Write_ConveyorReturn_S2C;
			Writer<MountingPointDataNet>.write = _Write_MountingPointDataNet;
			Writer<EUnitPartType>.write = _Write_EUnitPartType;
			Writer<ChangeAnimCrossFadeMessageRequest_C2S>.write = _Write_ChangeAnimCrossFadeMessageRequest_C2S;
			Writer<ChangeAnimCrossFadeMessageResponse_S2C>.write = _Write_ChangeAnimCrossFadeMessageResponse_S2C;
			Writer<ChangeAnimSpeedMessageRequest_C2S>.write = _Write_ChangeAnimSpeedMessageRequest_C2S;
			Writer<ChangeAnimSpeedMessageResponse_S2C>.write = _Write_ChangeAnimSpeedMessageResponse_S2C;
			Writer<BalloonPrepare_C2S>.write = _Write_BalloonPrepare_C2S;
			Writer<BalloonBlowResult_C2S>.write = _Write_BalloonBlowResult_C2S;
			Writer<BalloonLaunch_C2S>.write = _Write_BalloonLaunch_C2S;
			Writer<BalloonLaunch_S2C>.write = _Write_BalloonLaunch_S2C;
			Writer<Vector3[]>.write = _Write_UnityEngine_002EVector3_005B_005D;
			Writer<float[]>.write = _Write_System_002ESingle_005B_005D;
			Writer<BalloonFlight_C2S>.write = _Write_BalloonFlight_C2S;
			Writer<BalloonBurst_C2S>.write = _Write_BalloonBurst_C2S;
			Writer<BalloonBurst_S2C>.write = _Write_BalloonBurst_S2C;
			Writer<BananaPeel_C2S>.write = _Write_BananaPeel_C2S;
			Writer<BananaPeeled_S2C>.write = _Write_BananaPeeled_S2C;
			Writer<BananaSlip_S2C>.write = _Write_BananaSlip_S2C;
			Writer<BananaHazard_S2C>.write = _Write_BananaHazard_S2C;
			Writer<BananaStep_C2S>.write = _Write_BananaStep_C2S;
			Writer<BlackboardWritingRequest_C2S>.write = _Write_BlackboardWritingRequest_C2S;
			Writer<BlackboardWritingQuery_C2S>.write = _Write_BlackboardWritingQuery_C2S;
			Writer<BlackboardWritingState_S2C>.write = _Write_BlackboardWritingState_S2C;
			Writer<CampusDelivery_S2C>.write = _Write_CampusDelivery_S2C;
			Writer<UnitTeleportPositionMessageResponse_S2C>.write = _Write_UnitTeleportPositionMessageResponse_S2C;
			Writer<CampusDeliveryItem[]>.write = _Write_CampusDeliveryItem_005B_005D;
			Writer<CampusDeliveryItem>.write = _Write_CampusDeliveryItem;
			Writer<CampusSpeakerQuery_C2S>.write = _Write_CampusSpeakerQuery_C2S;
			Writer<CampusSpeakerState_S2C>.write = _Write_CampusSpeakerState_S2C;
			Writer<CampusGateSet_C2S>.write = _Write_CampusGateSet_C2S;
			Writer<CampusGateQuery_C2S>.write = _Write_CampusGateQuery_C2S;
			Writer<CampusGateState_S2C>.write = _Write_CampusGateState_S2C;
			Writer<ClassroomBackDoorToggle_C2S>.write = _Write_ClassroomBackDoorToggle_C2S;
			Writer<ClassroomBackDoorQuery_C2S>.write = _Write_ClassroomBackDoorQuery_C2S;
			Writer<ClassroomBackDoorState_S2C>.write = _Write_ClassroomBackDoorState_S2C;
			Writer<TrickCountChangeMessageRequest_C2S>.write = _Write_TrickCountChangeMessageRequest_C2S;
			Writer<TrickCountChangeMessageResponse_S2C>.write = _Write_TrickCountChangeMessageResponse_S2C;
			Writer<RadioExerciseItemDropped_S2C>.write = _Write_RadioExerciseItemDropped_S2C;
			Writer<RadioExerciseRewardQuery_C2S>.write = _Write_RadioExerciseRewardQuery_C2S;
			Writer<RadioExerciseRewardOffer_S2C>.write = _Write_RadioExerciseRewardOffer_S2C;
			Writer<ForceChangeIndentifyMessageRequest_C2S>.write = _Write_ForceChangeIndentifyMessageRequest_C2S;
			Writer<ForceChangeIndentifyMessageResponse_S2C>.write = _Write_ForceChangeIndentifyMessageResponse_S2C;
			Writer<StartClassMessageRequest_C2S>.write = _Write_StartClassMessageRequest_C2S;
			Writer<ClassroomStateChangeMessageRequest_C2S>.write = _Write_ClassroomStateChangeMessageRequest_C2S;
			Writer<EClassroomState>.write = _Write_EClassroomState;
			Writer<ClassroomStateChangeMessageResponse_S2C>.write = _Write_ClassroomStateChangeMessageResponse_S2C;
			Writer<ClassroomPhaseClock>.write = _Write_ClassroomPhaseClock;
			Writer<List<StudentBodyMeshData>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CStudentBodyMeshData_003E;
			Writer<StudentBodyMeshData>.write = _Write_StudentBodyMeshData;
			Writer<CaughtStudents_S2C>.write = _Write_CaughtStudents_S2C;
			Writer<ClassSettingCreatedMessageResponse_S2C>.write = _Write_ClassSettingCreatedMessageResponse_S2C;
			Writer<List<ClassroomUnitSpawn>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CClassroomUnitSpawn_003E;
			Writer<ClassEndMessageResponse_S2C>.write = _Write_ClassEndMessageResponse_S2C;
			Writer<ClassFinishPlayerScore[]>.write = _Write_ClassFinishPlayerScore_005B_005D;
			Writer<ClassFinishPlayerScore>.write = _Write_ClassFinishPlayerScore;
			Writer<MechanismUses_S2C>.write = _Write_MechanismUses_S2C;
			Writer<MechanismActivatedTips_S2C>.write = _Write_MechanismActivatedTips_S2C;
			Writer<MechanismActivatedTipsToStudent_S2C>.write = _Write_MechanismActivatedTipsToStudent_S2C;
			Writer<ActivateSurveillanceCamera_C2S>.write = _Write_ActivateSurveillanceCamera_C2S;
			Writer<LoadTableSettingSceneResponse_S2C>.write = _Write_LoadTableSettingSceneResponse_S2C;
			Writer<EBookSubject>.write = _Write_EBookSubject;
			Writer<UnitDataNet>.write = _Write_UnitDataNet;
			Writer<ExamItemNet>.write = _Write_ExamItemNet;
			Writer<List<int>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E;
			Writer<HotPotPlateNet>.write = _Write_HotPotPlateNet;
			Writer<HotPotThrowNet>.write = _Write_HotPotThrowNet;
			Writer<ToiletFlushItemNet[]>.write = _Write_ToiletFlushItemNet_005B_005D;
			Writer<ToiletFlushItemNet>.write = _Write_ToiletFlushItemNet;
			Writer<HotPotIngredientNet>.write = _Write_HotPotIngredientNet;
			Writer<SpeedPotionState>.write = _Write_SpeedPotionState;
			Writer<BusBoarding_S2C>.write = _Write_BusBoarding_S2C;
			Writer<List<UnitTeleportPositionMessageResponse_S2C>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CUnitTeleportPositionMessageResponse_S2C_003E;
			Writer<ClassroomTeacherSpawnPlan_S2C>.write = _Write_ClassroomTeacherSpawnPlan_S2C;
			Writer<ClassroomTeacherReady_C2S>.write = _Write_ClassroomTeacherReady_C2S;
			Writer<ClassroomTeacherPlacement_S2C>.write = _Write_ClassroomTeacherPlacement_S2C;
			Writer<ClassroomTeacherPlaced_C2S>.write = _Write_ClassroomTeacherPlaced_C2S;
			Writer<StudentGameStateRequest_C2S>.write = _Write_StudentGameStateRequest_C2S;
			Writer<StudentGameStateResponse_S2C>.write = _Write_StudentGameStateResponse_S2C;
			Writer<ComputerScreenStateRequest_C2S>.write = _Write_ComputerScreenStateRequest_C2S;
			Writer<ComputerScreenStateResponse_S2C>.write = _Write_ComputerScreenStateResponse_S2C;
			Writer<CorridorReturn_C2S>.write = _Write_CorridorReturn_C2S;
			Writer<CorridorReturn_S2C>.write = _Write_CorridorReturn_S2C;
			Writer<DoodleItemGranted_S2C>.write = _Write_DoodleItemGranted_S2C;
			Writer<DoodleCloseSeat>.write = _Write_DoodleCloseSeat;
			Writer<DoodleState>.write = _Write_DoodleState;
			Writer<BedRequest_C2S>.write = _Write_BedRequest_C2S;
			Writer<BedAction>.write = _Write_BedAction;
			Writer<BedQuery_C2S>.write = _Write_BedQuery_C2S;
			Writer<BedState_S2C>.write = _Write_BedState_S2C;
			Writer<BedPhase>.write = _Write_BedPhase;
			Writer<DroneDeployRequest_C2S>.write = _Write_DroneDeployRequest_C2S;
			Writer<DronePose_C2S>.write = _Write_DronePose_C2S;
			Writer<ExitDrone_C2S>.write = _Write_ExitDrone_C2S;
			Writer<DroneInteract_C2S>.write = _Write_DroneInteract_C2S;
			Writer<DroneInteractionKind>.write = _Write_DroneInteractionKind;
			Writer<DroneLaunched_S2C>.write = _Write_DroneLaunched_S2C;
			Writer<DronePose_S2C>.write = _Write_DronePose_S2C;
			Writer<DroneEnded_S2C>.write = _Write_DroneEnded_S2C;
			Writer<ElevatorTip_S2C>.write = _Write_ElevatorTip_S2C;
			Writer<ElevatorButton_C2S>.write = _Write_ElevatorButton_C2S;
			Writer<ElevatorButtonType>.write = _Write_ElevatorButtonType;
			Writer<ElevatorButtonAnimation_S2C>.write = _Write_ElevatorButtonAnimation_S2C;
			Writer<ElevatorPreviewReady_C2S>.write = _Write_ElevatorPreviewReady_C2S;
			Writer<MechanismStateQuery_C2S>.write = _Write_MechanismStateQuery_C2S;
			Writer<ElevatorState_S2C>.write = _Write_ElevatorState_S2C;
			Writer<ElevatorState>.write = _Write_ElevatorState;
			Writer<ElevatorTransfer_S2C>.write = _Write_ElevatorTransfer_S2C;
			Writer<ElevatorPassengerPose[]>.write = _Write_ElevatorPassengerPose_005B_005D;
			Writer<ElevatorPassengerPose>.write = _Write_ElevatorPassengerPose;
			Writer<FlashbangThrow_C2S>.write = _Write_FlashbangThrow_C2S;
			Writer<FlashbangExploded_S2C>.write = _Write_FlashbangExploded_S2C;
			Writer<FlashbangBlinded_C2S>.write = _Write_FlashbangBlinded_C2S;
			Writer<FlashlightStateRequest_C2S>.write = _Write_FlashlightStateRequest_C2S;
			Writer<FlashlightStateResponse_S2C>.write = _Write_FlashlightStateResponse_S2C;
			Writer<HotPotRequest_C2S>.write = _Write_HotPotRequest_C2S;
			Writer<HotPotOperation>.write = _Write_HotPotOperation;
			Writer<HotPotThrow_C2S>.write = _Write_HotPotThrow_C2S;
			Writer<HotPotState_S2C>.write = _Write_HotPotState_S2C;
			Writer<HotPotPlateState_S2C>.write = _Write_HotPotPlateState_S2C;
			Writer<IceBoxRequest_C2S>.write = _Write_IceBoxRequest_C2S;
			Writer<IceBoxQuery_C2S>.write = _Write_IceBoxQuery_C2S;
			Writer<IceBoxState_S2C>.write = _Write_IceBoxState_S2C;
			Writer<InkThrow_C2S>.write = _Write_InkThrow_C2S;
			Writer<InkFlight_S2C>.write = _Write_InkFlight_S2C;
			Writer<InkPoseMessage>.write = _Write_InkPoseMessage;
			Writer<InkHitMessage>.write = _Write_InkHitMessage;
			Writer<ItemDispenserRequest_C2S>.write = _Write_ItemDispenserRequest_C2S;
			Writer<ItemDispenserResult_S2C>.write = _Write_ItemDispenserResult_S2C;
			Writer<LightGroupRequest_C2S>.write = _Write_LightGroupRequest_C2S;
			Writer<LightGroupQuery_C2S>.write = _Write_LightGroupQuery_C2S;
			Writer<LightGroupState_S2C>.write = _Write_LightGroupState_S2C;
			Writer<SyncSteamLobbyCode_S2C>.write = _Write_SyncSteamLobbyCode_S2C;
			Writer<RoomJoinRejected_S2C>.write = _Write_RoomJoinRejected_S2C;
			Writer<ELoginErrorCode>.write = _Write_ELoginErrorCode;
			Writer<PlaygroundBroadcastRequest_C2S>.write = _Write_PlaygroundBroadcastRequest_C2S;
			Writer<PlaygroundBroadcastQuery_C2S>.write = _Write_PlaygroundBroadcastQuery_C2S;
			Writer<PlaygroundBroadcastState_S2C>.write = _Write_PlaygroundBroadcastState_S2C;
			Writer<ReceiveQuestMessageRequest_C2S>.write = _Write_ReceiveQuestMessageRequest_C2S;
			Writer<ReceiveQuestMessageResponse_S2C>.write = _Write_ReceiveQuestMessageResponse_S2C;
			Writer<QuestStateChangeMessageRequest_C2S>.write = _Write_QuestStateChangeMessageRequest_C2S;
			Writer<QuestStateChangeMessageResponse_S2C>.write = _Write_QuestStateChangeMessageResponse_S2C;
			Writer<QuestStartEscapeRequest_C2S>.write = _Write_QuestStartEscapeRequest_C2S;
			Writer<QuestStartEscapeResponse_S2C>.write = _Write_QuestStartEscapeResponse_S2C;
			Writer<QuestFinishRequest_C2S>.write = _Write_QuestFinishRequest_C2S;
			Writer<List<ulong>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E;
			Writer<QuestFinishResponse_S2C>.write = _Write_QuestFinishResponse_S2C;
			Writer<ReceiveTaskRequest_C2S>.write = _Write_ReceiveTaskRequest_C2S;
			Writer<ReceiveTaskResponse_S2C>.write = _Write_ReceiveTaskResponse_S2C;
			Writer<TaskInfoChangeRequest_C2S>.write = _Write_TaskInfoChangeRequest_C2S;
			Writer<TaskInfoChangeResponse_S2C>.write = _Write_TaskInfoChangeResponse_S2C;
			Writer<StartQuestRequest_C2S>.write = _Write_StartQuestRequest_C2S;
			Writer<StartQuestResponse_S2C>.write = _Write_StartQuestResponse_S2C;
			Writer<ActivateRadioBroadcast_C2S>.write = _Write_ActivateRadioBroadcast_C2S;
			Writer<RadioBroadcastState_S2C>.write = _Write_RadioBroadcastState_S2C;
			Writer<RadioBroadcastState>.write = _Write_RadioBroadcastState;
			Writer<TrickVoiceSense_S2C>.write = _Write_TrickVoiceSense_S2C;
			Writer<RadioExercisePoseState>.write = _Write_RadioExercisePoseState;
			Writer<RadioExercisePoseQuery_C2S>.write = _Write_RadioExercisePoseQuery_C2S;
			Writer<JoinRoom_C2S>.write = _Write_JoinRoom_C2S;
			Writer<RoomPlayerInfo>.write = _Write_RoomPlayerInfo;
			Writer<RoomSteamIdQuery_C2S>.write = _Write_RoomSteamIdQuery_C2S;
			Writer<RoomSteamId_S2C>.write = _Write_RoomSteamId_S2C;
			Writer<OtherPlayerComing_S2C>.write = _Write_OtherPlayerComing_S2C;
			Writer<SyncRoomExitsUnits_S2C>.write = _Write_SyncRoomExitsUnits_S2C;
			Writer<List<RoomPlayerInfo>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerInfo_003E;
			Writer<List<UnitDataNet>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CUnitDataNet_003E;
			Writer<LeaveRoom_C2S>.write = _Write_LeaveRoom_C2S;
			Writer<LeaveRoom_S2C>.write = _Write_LeaveRoom_S2C;
			Writer<EnterLevelSceneResponse>.write = _Write_EnterLevelSceneResponse;
			Writer<List<LevelPlayerInitData>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CLevelPlayerInitData_003E;
			Writer<LevelPlayerInitData>.write = _Write_LevelPlayerInitData;
			Writer<LeaveLevelSceneResponse>.write = _Write_LeaveLevelSceneResponse;
			Writer<List<RoomPlayerBackData>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerBackData_003E;
			Writer<RoomPlayerBackData>.write = _Write_RoomPlayerBackData;
			Writer<SetNameRequest_C2S>.write = _Write_SetNameRequest_C2S;
			Writer<SetNameResponse_S2C>.write = _Write_SetNameResponse_S2C;
			Writer<PlayerChangeIdentifyRequest_C2S>.write = _Write_PlayerChangeIdentifyRequest_C2S;
			Writer<PlayerChangeIdentifyResponse_S2C>.write = _Write_PlayerChangeIdentifyResponse_S2C;
			Writer<OtherPlayerChangeIdentifyResponse_S2C>.write = _Write_OtherPlayerChangeIdentifyResponse_S2C;
			Writer<RoomKicked_S2C>.write = _Write_RoomKicked_S2C;
			Writer<RoomSettings_S2C>.write = _Write_RoomSettings_S2C;
			Writer<List<RoomVoiceState>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CRoomVoiceState_003E;
			Writer<RoomVoiceState>.write = _Write_RoomVoiceState;
			Writer<UseSkillMessageRequest_C2S>.write = _Write_UseSkillMessageRequest_C2S;
			Writer<UseSkillMessageResponse_S2C>.write = _Write_UseSkillMessageResponse_S2C;
			Writer<AnswerQuestionMessageRequest_C2S>.write = _Write_AnswerQuestionMessageRequest_C2S;
			Writer<AnswerQuestionMessageResponse_S2C>.write = _Write_AnswerQuestionMessageResponse_S2C;
			Writer<TeacherStopWatchMessageRequest_C2S>.write = _Write_TeacherStopWatchMessageRequest_C2S;
			Writer<TeacherStopWatchMessageResponse_S2C>.write = _Write_TeacherStopWatchMessageResponse_S2C;
			Writer<TeacherBindStudentMessageRequest_C2S>.write = _Write_TeacherBindStudentMessageRequest_C2S;
			Writer<TeacherBindStudentMessageResponse_S2C>.write = _Write_TeacherBindStudentMessageResponse_S2C;
			Writer<StudentReleaseMessageRequest_C2S>.write = _Write_StudentReleaseMessageRequest_C2S;
			Writer<StudentReleaseMessageResponse_S2C>.write = _Write_StudentReleaseMessageResponse_S2C;
			Writer<SportsEquipmentRequest_C2S>.write = _Write_SportsEquipmentRequest_C2S;
			Writer<SportsEquipmentQuery_C2S>.write = _Write_SportsEquipmentQuery_C2S;
			Writer<SportsEquipmentState_S2C>.write = _Write_SportsEquipmentState_S2C;
			Writer<UnLockAchievement_S2C>.write = _Write_UnLockAchievement_S2C;
			Writer<StudentCrawlRequest_C2S>.write = _Write_StudentCrawlRequest_C2S;
			Writer<StudentCrawlResponse_S2C>.write = _Write_StudentCrawlResponse_S2C;
			Writer<TaserFire_C2S>.write = _Write_TaserFire_C2S;
			Writer<TaserFired_S2C>.write = _Write_TaserFired_S2C;
			Writer<TaserHit_S2C>.write = _Write_TaserHit_S2C;
			Writer<TaserImpact_C2S>.write = _Write_TaserImpact_C2S;
			Writer<TeacherSlashFire_C2S>.write = _Write_TeacherSlashFire_C2S;
			Writer<TeacherSlashFired_S2C>.write = _Write_TeacherSlashFired_S2C;
			Writer<TeacherSlashEnd_C2S>.write = _Write_TeacherSlashEnd_C2S;
			Writer<TeacherSlashDroneHit_C2S>.write = _Write_TeacherSlashDroneHit_C2S;
			Writer<TeacherSlashEnded_S2C>.write = _Write_TeacherSlashEnded_S2C;
			Writer<ToiletRequest_C2S>.write = _Write_ToiletRequest_C2S;
			Writer<ToiletOperation>.write = _Write_ToiletOperation;
			Writer<ToiletState_S2C>.write = _Write_ToiletState_S2C;
			Writer<ToiletLeftoversDrop_C2S>.write = _Write_ToiletLeftoversDrop_C2S;
			Writer<ToiletLeftoversDrop_S2C>.write = _Write_ToiletLeftoversDrop_S2C;
			Writer<InteractionRejected_S2C>.write = _Write_InteractionRejected_S2C;
			Writer<BroomSweep_C2S>.write = _Write_BroomSweep_C2S;
			Writer<BroomSweepItemFound_S2C>.write = _Write_BroomSweepItemFound_S2C;
			Writer<SyncPlayerPose_S2C>.write = _Write_SyncPlayerPose_S2C;
			Writer<UnitDestroyMessageRequest_C2S>.write = _Write_UnitDestroyMessageRequest_C2S;
			Writer<ItemUseCompleted_C2S>.write = _Write_ItemUseCompleted_C2S;
			Writer<FoodOpenRequest_C2S>.write = _Write_FoodOpenRequest_C2S;
			Writer<FoodOpened_S2C>.write = _Write_FoodOpened_S2C;
			Writer<UnitDestroyMessageResponse_S2C>.write = _Write_UnitDestroyMessageResponse_S2C;
			Writer<BubbleGumScaleRequest_C2S>.write = _Write_BubbleGumScaleRequest_C2S;
			Writer<BubbleGumScaleResponse_C2S>.write = _Write_BubbleGumScaleResponse_C2S;
			Writer<UnitCreateByMarkSyncMessageRequest_C2S>.write = _Write_UnitCreateByMarkSyncMessageRequest_C2S;
			Writer<UnitPoseCatchup_C2S>.write = _Write_UnitPoseCatchup_C2S;
			Writer<UnitCreateByMarkSyncMessageResponse_S2C>.write = _Write_UnitCreateByMarkSyncMessageResponse_S2C;
			Writer<List<MarkedUnitSpawn>>.write = _Write_System_002ECollections_002EGeneric_002EList_00601_003CMarkedUnitSpawn_003E;
			Writer<DrawerStateMessageRequest_C2S>.write = _Write_DrawerStateMessageRequest_C2S;
			Writer<DrawerAddItemRequest_C2S>.write = _Write_DrawerAddItemRequest_C2S;
			Writer<DrawerAddItemResponse_S2C>.write = _Write_DrawerAddItemResponse_S2C;
			Writer<ChairSittedMessageRequest_C2S>.write = _Write_ChairSittedMessageRequest_C2S;
			Writer<ChairSittedMessageResponse_S2C>.write = _Write_ChairSittedMessageResponse_S2C;
			Writer<BookStateChangeMessageRequest_C2S>.write = _Write_BookStateChangeMessageRequest_C2S;
			Writer<EBookState>.write = _Write_EBookState;
			Writer<UseItemMessageRequest_C2S>.write = _Write_UseItemMessageRequest_C2S;
			Writer<UseItemMessageResponse_S2C>.write = _Write_UseItemMessageResponse_S2C;
			Writer<UnitTeleportPositionMessageRequest_C2S>.write = _Write_UnitTeleportPositionMessageRequest_C2S;
			Writer<UnitAddForceMessageRequest_C2S>.write = _Write_UnitAddForceMessageRequest_C2S;
			Writer<ForceMode>.write = _Write_UnityEngine_002EForceMode;
			Writer<UnitAddForceMessageResponse_S2C>.write = _Write_UnitAddForceMessageResponse_S2C;
			Writer<BubbleInMouseRequest_C2S>.write = _Write_BubbleInMouseRequest_C2S;
			Writer<BubbleInMouseResponse_S2C>.write = _Write_BubbleInMouseResponse_S2C;
			Writer<SmokeActiveRequest_C2S>.write = _Write_SmokeActiveRequest_C2S;
			Writer<SmokeActiveResponse_S2C>.write = _Write_SmokeActiveResponse_S2C;
			Writer<SpawnFxSyncRequest_C2S>.write = _Write_SpawnFxSyncRequest_C2S;
			Writer<SpawnFxSyncResponse_S2C>.write = _Write_SpawnFxSyncResponse_S2C;
			Writer<RecycleFxSyncRequest_C2S>.write = _Write_RecycleFxSyncRequest_C2S;
			Writer<RecycleFxSyncResponse_S2C>.write = _Write_RecycleFxSyncResponse_S2C;
			Writer<SpawnFxEffectRequest_C2S>.write = _Write_SpawnFxEffectRequest_C2S;
			Writer<FlashFaceTiming>.write = _Write_FlashFaceTiming;
			Writer<SpawnFxEffectResponse_S2C>.write = _Write_SpawnFxEffectResponse_S2C;
			Writer<RecycleFxEffectRequest_C2S>.write = _Write_RecycleFxEffectRequest_C2S;
			Writer<RecycleFxEffectResponse_S2C>.write = _Write_RecycleFxEffectResponse_S2C;
			Writer<TeacherBookReadingRequest_C2S>.write = _Write_TeacherBookReadingRequest_C2S;
			Writer<TeacherBookReadingResponse_S2C>.write = _Write_TeacherBookReadingResponse_S2C;
			Writer<ChalkHitRequest_C2S>.write = _Write_ChalkHitRequest_C2S;
			Writer<EStunType>.write = _Write_EStunType;
			Writer<ChalkHitConfirmed_S2C>.write = _Write_ChalkHitConfirmed_S2C;
			Writer<StudentGetStunRequest_C2S>.write = _Write_StudentGetStunRequest_C2S;
			Writer<StudentGetStunResponse_S2C>.write = _Write_StudentGetStunResponse_S2C;
			Writer<PhoneLightStateRequest_C2S>.write = _Write_PhoneLightStateRequest_C2S;
			Writer<PhoneLightStateResponse_S2C>.write = _Write_PhoneLightStateResponse_S2C;
			Writer<PlayerInvisibilityRequest_C2S>.write = _Write_PlayerInvisibilityRequest_C2S;
			Writer<PlayerInvisibilityState_S2C>.write = _Write_PlayerInvisibilityState_S2C;
			Writer<DrinkInvisibilityPotion_C2S>.write = _Write_DrinkInvisibilityPotion_C2S;
			Writer<CloakRescueRequest_C2S>.write = _Write_CloakRescueRequest_C2S;
			Writer<CloakRescueState_S2C>.write = _Write_CloakRescueState_S2C;
			Writer<DrinkSpeedPotion_C2S>.write = _Write_DrinkSpeedPotion_C2S;
			Writer<SpeedPotionState_S2C>.write = _Write_SpeedPotionState_S2C;
			Writer<DrinkShrinkPotion_C2S>.write = _Write_DrinkShrinkPotion_C2S;
			Writer<PlayerSizeRestored_C2S>.write = _Write_PlayerSizeRestored_C2S;
			Writer<ShrinkPotionState_S2C>.write = _Write_ShrinkPotionState_S2C;
			Writer<PlayerSizeRelocation_S2C>.write = _Write_PlayerSizeRelocation_S2C;
			Writer<EdgegapAdmissionMessage>.write = _Write_EdgegapAdmissionMessage;
			Writer<EdgegapAdmissionAccepted>.write = _Write_EdgegapAdmissionAccepted;
			Writer<ExamItemRequest>.write = _Write_ExamItemRequest;
			Writer<ExamItemOperation>.write = _Write_ExamItemOperation;
			Writer<ExamItemResult>.write = _Write_ExamItemResult;
			Writer<ExamStudentSnapshot>.write = _Write_ExamStudentSnapshot;
			Writer<int[]>.write = _Write_System_002EInt32_005B_005D;
			Writer<ExamInspirationNet[]>.write = _Write_ExamInspirationNet_005B_005D;
			Writer<ExamInspirationNet>.write = _Write_ExamInspirationNet;
			Writer<ExamPaperSnapshot>.write = _Write_ExamPaperSnapshot;
			Writer<ExamPaperAnswerDelta>.write = _Write_ExamPaperAnswerDelta;
			Writer<ExamInspirationDelta>.write = _Write_ExamInspirationDelta;
			Writer<ExamItemSnapshot>.write = _Write_ExamItemSnapshot;
			Writer<ExamWriteRequest>.write = _Write_ExamWriteRequest;
			Writer<ExamWriteOperation>.write = _Write_ExamWriteOperation;
			Writer<ExamAnswerFinished_C2S>.write = _Write_ExamAnswerFinished_C2S;
			Writer<CampusTrafficHit>.write = _Write_CampusTrafficHit;
			Writer<CampusTrafficQuery_C2S>.write = _Write_CampusTrafficQuery_C2S;
			Writer<CampusTrafficState_S2C>.write = _Write_CampusTrafficState_S2C;
			Writer<CampusGateAlarm_S2C>.write = _Write_CampusGateAlarm_S2C;
			Writer<RingFakeClassBell_C2S>.write = _Write_RingFakeClassBell_C2S;
			Writer<FakeClassBellRang_S2C>.write = _Write_FakeClassBellRang_S2C;
			Writer<CampusDetectorAlarm>.write = _Write_CampusDetectorAlarm;
			Writer<SurveillanceCameraState_S2C>.write = _Write_SurveillanceCameraState_S2C;
			Writer<SurveillanceCameraState>.write = _Write_SurveillanceCameraState;
			Writer<TeacherExhaustionRequest_C2S>.write = _Write_TeacherExhaustionRequest_C2S;
			Writer<TeacherExhaustionState_S2C>.write = _Write_TeacherExhaustionState_S2C;
			Reader<byte>.read = NetworkReaderExtensions.ReadByte;
			Reader<byte?>.read = NetworkReaderExtensions.ReadByteNullable;
			Reader<sbyte>.read = NetworkReaderExtensions.ReadSByte;
			Reader<sbyte?>.read = NetworkReaderExtensions.ReadSByteNullable;
			Reader<char>.read = NetworkReaderExtensions.ReadChar;
			Reader<char?>.read = NetworkReaderExtensions.ReadCharNullable;
			Reader<bool>.read = NetworkReaderExtensions.ReadBool;
			Reader<bool?>.read = NetworkReaderExtensions.ReadBoolNullable;
			Reader<short>.read = NetworkReaderExtensions.ReadShort;
			Reader<short?>.read = NetworkReaderExtensions.ReadShortNullable;
			Reader<ushort>.read = NetworkReaderExtensions.ReadUShort;
			Reader<ushort?>.read = NetworkReaderExtensions.ReadUShortNullable;
			Reader<int>.read = NetworkReaderExtensions.ReadVarInt;
			Reader<int?>.read = NetworkReaderExtensions.ReadIntNullable;
			Reader<uint>.read = NetworkReaderExtensions.ReadVarUInt;
			Reader<uint?>.read = NetworkReaderExtensions.ReadUIntNullable;
			Reader<long>.read = NetworkReaderExtensions.ReadVarLong;
			Reader<long?>.read = NetworkReaderExtensions.ReadLongNullable;
			Reader<ulong>.read = NetworkReaderExtensions.ReadVarULong;
			Reader<ulong?>.read = NetworkReaderExtensions.ReadULongNullable;
			Reader<float>.read = NetworkReaderExtensions.ReadFloat;
			Reader<float?>.read = NetworkReaderExtensions.ReadFloatNullable;
			Reader<double>.read = NetworkReaderExtensions.ReadDouble;
			Reader<double?>.read = NetworkReaderExtensions.ReadDoubleNullable;
			Reader<decimal>.read = NetworkReaderExtensions.ReadDecimal;
			Reader<decimal?>.read = NetworkReaderExtensions.ReadDecimalNullable;
			Reader<Half>.read = NetworkReaderExtensions.ReadHalf;
			Reader<string>.read = NetworkReaderExtensions.ReadString;
			Reader<byte[]>.read = NetworkReaderExtensions.ReadBytesAndSize;
			Reader<ArraySegment<byte>>.read = NetworkReaderExtensions.ReadArraySegmentAndSize;
			Reader<Vector2>.read = NetworkReaderExtensions.ReadVector2;
			Reader<Vector2?>.read = NetworkReaderExtensions.ReadVector2Nullable;
			Reader<Vector3>.read = NetworkReaderExtensions.ReadVector3;
			Reader<Vector3?>.read = NetworkReaderExtensions.ReadVector3Nullable;
			Reader<Vector4>.read = NetworkReaderExtensions.ReadVector4;
			Reader<Vector4?>.read = NetworkReaderExtensions.ReadVector4Nullable;
			Reader<Vector2Int>.read = NetworkReaderExtensions.ReadVector2Int;
			Reader<Vector2Int?>.read = NetworkReaderExtensions.ReadVector2IntNullable;
			Reader<Vector3Int>.read = NetworkReaderExtensions.ReadVector3Int;
			Reader<Vector3Int?>.read = NetworkReaderExtensions.ReadVector3IntNullable;
			Reader<Color>.read = NetworkReaderExtensions.ReadColor;
			Reader<Color?>.read = NetworkReaderExtensions.ReadColorNullable;
			Reader<Color32>.read = NetworkReaderExtensions.ReadColor32;
			Reader<Color32?>.read = NetworkReaderExtensions.ReadColor32Nullable;
			Reader<Quaternion>.read = NetworkReaderExtensions.ReadQuaternion;
			Reader<Quaternion?>.read = NetworkReaderExtensions.ReadQuaternionNullable;
			Reader<Rect>.read = NetworkReaderExtensions.ReadRect;
			Reader<Rect?>.read = NetworkReaderExtensions.ReadRectNullable;
			Reader<Plane>.read = NetworkReaderExtensions.ReadPlane;
			Reader<Plane?>.read = NetworkReaderExtensions.ReadPlaneNullable;
			Reader<Ray>.read = NetworkReaderExtensions.ReadRay;
			Reader<Ray?>.read = NetworkReaderExtensions.ReadRayNullable;
			Reader<LayerMask>.read = NetworkReaderExtensions.ReadLayerMask;
			Reader<LayerMask?>.read = NetworkReaderExtensions.ReadLayerMaskNullable;
			Reader<Matrix4x4>.read = NetworkReaderExtensions.ReadMatrix4x4;
			Reader<Matrix4x4?>.read = NetworkReaderExtensions.ReadMatrix4x4Nullable;
			Reader<Guid>.read = NetworkReaderExtensions.ReadGuid;
			Reader<Guid?>.read = NetworkReaderExtensions.ReadGuidNullable;
			Reader<NetworkIdentity>.read = NetworkReaderExtensions.ReadNetworkIdentity;
			Reader<NetworkBehaviour>.read = NetworkReaderExtensions.ReadNetworkBehaviour;
			Reader<NetworkBehaviourSyncVar>.read = NetworkReaderExtensions.ReadNetworkBehaviourSyncVar;
			Reader<Transform>.read = NetworkReaderExtensions.ReadTransform;
			Reader<GameObject>.read = NetworkReaderExtensions.ReadGameObject;
			Reader<Uri>.read = NetworkReaderExtensions.ReadUri;
			Reader<Texture2D>.read = NetworkReaderExtensions.ReadTexture2D;
			Reader<Sprite>.read = NetworkReaderExtensions.ReadSprite;
			Reader<DateTime>.read = NetworkReaderExtensions.ReadDateTime;
			Reader<DateTime?>.read = NetworkReaderExtensions.ReadDateTimeNullable;
			Reader<TimeSnapshotMessage>.read = _Read_Mirror_002ETimeSnapshotMessage;
			Reader<ReadyMessage>.read = _Read_Mirror_002EReadyMessage;
			Reader<NotReadyMessage>.read = _Read_Mirror_002ENotReadyMessage;
			Reader<AddPlayerMessage>.read = _Read_Mirror_002EAddPlayerMessage;
			Reader<SceneMessage>.read = _Read_Mirror_002ESceneMessage;
			Reader<SceneOperation>.read = _Read_Mirror_002ESceneOperation;
			Reader<CommandMessage>.read = _Read_Mirror_002ECommandMessage;
			Reader<RpcMessage>.read = _Read_Mirror_002ERpcMessage;
			Reader<SpawnMessage>.read = _Read_Mirror_002ESpawnMessage;
			Reader<SpawnFlags>.read = _Read_Mirror_002ESpawnFlags;
			Reader<ChangeOwnerMessage>.read = _Read_Mirror_002EChangeOwnerMessage;
			Reader<ObjectSpawnStartedMessage>.read = _Read_Mirror_002EObjectSpawnStartedMessage;
			Reader<ObjectSpawnFinishedMessage>.read = _Read_Mirror_002EObjectSpawnFinishedMessage;
			Reader<ObjectDestroyMessage>.read = _Read_Mirror_002EObjectDestroyMessage;
			Reader<ObjectHideMessage>.read = _Read_Mirror_002EObjectHideMessage;
			Reader<EntityStateMessage>.read = _Read_Mirror_002EEntityStateMessage;
			Reader<NetworkPingMessage>.read = _Read_Mirror_002ENetworkPingMessage;
			Reader<NetworkPongMessage>.read = _Read_Mirror_002ENetworkPongMessage;
			Reader<SyncData>.read = SyncDataReaderWriter.ReadSyncData;
			Reader<PredictedSyncData>.read = PredictedSyncDataReadWrite.ReadPredictedSyncData;
			Reader<ServerRequest>.read = _Read_Mirror_002EDiscovery_002EServerRequest;
			Reader<ServerResponse>.read = _Read_Mirror_002EDiscovery_002EServerResponse;
			Reader<ChangeAnimationRequest_C2S>.read = AnimationMessageSerialization.ReadChangeAnimationRequest;
			Reader<ChangeAnimationResponse_S2C>.read = AnimationMessageSerialization.ReadChangeAnimationResponse;
			Reader<BalloonBlowState_S2C>.read = BalloonMessageSerialization.ReadBalloonBlowState;
			Reader<BalloonFlightState_S2C>.read = BalloonMessageSerialization.ReadBalloonFlightState;
			Reader<ClassroomUnitSpawn>.read = ClassroomUnitSpawnSerialization.ReadClassroomUnitSpawn;
			Reader<DoodleRequest>.read = DoodleBatchSerialization.ReadDoodleRequest;
			Reader<DoodleQuery>.read = DoodleBatchSerialization.ReadDoodleQuery;
			Reader<DoodleStateBatch>.read = DoodleBatchSerialization.ReadDoodleStateBatch;
			Reader<DroneFlightNet>.read = DroneFlightSerialization.ReadDroneFlight;
			Reader<ExpressionRequest_C2S>.read = ExpressionMessageSerialization.ReadExpressionRequest;
			Reader<ExpressionState_S2C>.read = ExpressionMessageSerialization.ReadExpressionState;
			Reader<SteamRoomInvite_S2C>.read = LoginMessageSerialization.ReadSteamRoomInvite;
			Reader<Login_C2S>.read = LoginMessageSerialization.ReadLoginRequest;
			Reader<Login_S2C>.read = LoginMessageSerialization.ReadLoginResponse;
			Reader<JoinRoom_S2C>.read = JoinRoomResponseSerialization.ReadJoinRoomResponse;
			Reader<RoomRuleSettings_S2C>.read = RoomRuleSettingsSerialization.ReadRoomRuleSettings;
			Reader<RoomRuleValue>.read = RoomRuleSettingsSerialization.ReadRoomRuleValue;
			Reader<UnitStateMessageRequest_C2S>.read = UnitStateMessageSerialization.ReadUnitStateRequest;
			Reader<UnitStateMessageResponse_S2C>.read = UnitStateMessageSerialization.ReadUnitStateResponse;
			Reader<StudentNpcBorn_S2C>.read = StudentNpcBornSerialization.ReadStudentNpcBorn;
			Reader<ClassroomDrawerItemBorn_S2C>.read = ClassroomDrawerItemBornSerialization.ReadClassroomDrawerItemBorn;
			Reader<UnitMountingPointChange_C2S>.read = UnitMountingPointChangeSerialization.ReadMountRequest;
			Reader<UnitMountingPointChange_S2C>.read = UnitMountingPointChangeSerialization.ReadUnitMountingPointChange;
			Reader<MarkedUnitSpawn>.read = MarkedUnitSpawnSerialization.ReadMarkedUnitSpawn;
			Reader<DrawerStateMessageResponse_S2C>.read = DrawerStateSerialization.ReadDrawerState;
			Reader<BookStateChangeMessageResponse_S2C>.read = BookStateChangeSerialization.ReadBookStateChange;
			Reader<UOSInviteCredentials_S2C>.read = UOSInviteCredentialsSerialization.ReadUOSInviteCredentials;
			Reader<PlaySoundRequest>.read = AudioMessageSerialization.ReadPlaySoundRequest;
			Reader<PlaySoundResponse>.read = AudioMessageSerialization.ReadPlaySoundResponse;
			Reader<SyncTransform_C2S>.read = SyncTransformMessageSerialization.ReadSyncTransformRequest;
			Reader<SyncTransform_S2C>.read = SyncTransformMessageSerialization.ReadSyncTransformResponse;
			Reader<SyncHeadTransform_C2S>.read = SyncTransformMessageSerialization.ReadSyncHeadTransformRequest;
			Reader<SyncHeadTransform_S2C>.read = SyncTransformMessageSerialization.ReadSyncHeadTransformResponse;
			Reader<SyncPlayerPose_C2S>.read = SyncTransformMessageSerialization.ReadSyncPlayerPoseRequest;
			Reader<UnitBornMessageRequest_C2S>.read = UnitBornMessageSerialization.ReadUnitBornRequest;
			Reader<UnitBornMessageResponse_S2C>.read = UnitBornMessageSerialization.ReadUnitBornResponse;
			Reader<ExamSyncRequest>.read = ExamSyncRequestSerialization.ReadExamSyncRequest;
			Reader<ExamWriteResult>.read = ExamWriteResultSerialization.ReadExamWriteResult;
			Reader<DissonanceNetworkMessage>.read = DissonanceNetworkMessageExtensions.Deserialize;
			Reader<NpcShieldRequest_C2S>.read = _Read_NpcShieldRequest_C2S;
			Reader<NpcShieldResponse_S2C>.read = _Read_NpcShieldResponse_S2C;
			Reader<ConveyorItemBorn_S2C>.read = _Read_ConveyorItemBorn_S2C;
			Reader<ConveyorBeltPhase_S2C>.read = _Read_ConveyorBeltPhase_S2C;
			Reader<ConveyorBeltState_S2C>.read = _Read_ConveyorBeltState_S2C;
			Reader<ulong[]>.read = _Read_System_002EUInt64_005B_005D;
			Reader<ConveyorReturn_C2S>.read = _Read_ConveyorReturn_C2S;
			Reader<ConveyorReturn_S2C>.read = _Read_ConveyorReturn_S2C;
			Reader<MountingPointDataNet>.read = _Read_MountingPointDataNet;
			Reader<EUnitPartType>.read = _Read_EUnitPartType;
			Reader<ChangeAnimCrossFadeMessageRequest_C2S>.read = _Read_ChangeAnimCrossFadeMessageRequest_C2S;
			Reader<ChangeAnimCrossFadeMessageResponse_S2C>.read = _Read_ChangeAnimCrossFadeMessageResponse_S2C;
			Reader<ChangeAnimSpeedMessageRequest_C2S>.read = _Read_ChangeAnimSpeedMessageRequest_C2S;
			Reader<ChangeAnimSpeedMessageResponse_S2C>.read = _Read_ChangeAnimSpeedMessageResponse_S2C;
			Reader<BalloonPrepare_C2S>.read = _Read_BalloonPrepare_C2S;
			Reader<BalloonBlowResult_C2S>.read = _Read_BalloonBlowResult_C2S;
			Reader<BalloonLaunch_C2S>.read = _Read_BalloonLaunch_C2S;
			Reader<BalloonLaunch_S2C>.read = _Read_BalloonLaunch_S2C;
			Reader<Vector3[]>.read = _Read_UnityEngine_002EVector3_005B_005D;
			Reader<float[]>.read = _Read_System_002ESingle_005B_005D;
			Reader<BalloonFlight_C2S>.read = _Read_BalloonFlight_C2S;
			Reader<BalloonBurst_C2S>.read = _Read_BalloonBurst_C2S;
			Reader<BalloonBurst_S2C>.read = _Read_BalloonBurst_S2C;
			Reader<BananaPeel_C2S>.read = _Read_BananaPeel_C2S;
			Reader<BananaPeeled_S2C>.read = _Read_BananaPeeled_S2C;
			Reader<BananaSlip_S2C>.read = _Read_BananaSlip_S2C;
			Reader<BananaHazard_S2C>.read = _Read_BananaHazard_S2C;
			Reader<BananaStep_C2S>.read = _Read_BananaStep_C2S;
			Reader<BlackboardWritingRequest_C2S>.read = _Read_BlackboardWritingRequest_C2S;
			Reader<BlackboardWritingQuery_C2S>.read = _Read_BlackboardWritingQuery_C2S;
			Reader<BlackboardWritingState_S2C>.read = _Read_BlackboardWritingState_S2C;
			Reader<CampusDelivery_S2C>.read = _Read_CampusDelivery_S2C;
			Reader<UnitTeleportPositionMessageResponse_S2C>.read = _Read_UnitTeleportPositionMessageResponse_S2C;
			Reader<CampusDeliveryItem[]>.read = _Read_CampusDeliveryItem_005B_005D;
			Reader<CampusDeliveryItem>.read = _Read_CampusDeliveryItem;
			Reader<CampusSpeakerQuery_C2S>.read = _Read_CampusSpeakerQuery_C2S;
			Reader<CampusSpeakerState_S2C>.read = _Read_CampusSpeakerState_S2C;
			Reader<CampusGateSet_C2S>.read = _Read_CampusGateSet_C2S;
			Reader<CampusGateQuery_C2S>.read = _Read_CampusGateQuery_C2S;
			Reader<CampusGateState_S2C>.read = _Read_CampusGateState_S2C;
			Reader<ClassroomBackDoorToggle_C2S>.read = _Read_ClassroomBackDoorToggle_C2S;
			Reader<ClassroomBackDoorQuery_C2S>.read = _Read_ClassroomBackDoorQuery_C2S;
			Reader<ClassroomBackDoorState_S2C>.read = _Read_ClassroomBackDoorState_S2C;
			Reader<TrickCountChangeMessageRequest_C2S>.read = _Read_TrickCountChangeMessageRequest_C2S;
			Reader<TrickCountChangeMessageResponse_S2C>.read = _Read_TrickCountChangeMessageResponse_S2C;
			Reader<RadioExerciseItemDropped_S2C>.read = _Read_RadioExerciseItemDropped_S2C;
			Reader<RadioExerciseRewardQuery_C2S>.read = _Read_RadioExerciseRewardQuery_C2S;
			Reader<RadioExerciseRewardOffer_S2C>.read = _Read_RadioExerciseRewardOffer_S2C;
			Reader<ForceChangeIndentifyMessageRequest_C2S>.read = _Read_ForceChangeIndentifyMessageRequest_C2S;
			Reader<ForceChangeIndentifyMessageResponse_S2C>.read = _Read_ForceChangeIndentifyMessageResponse_S2C;
			Reader<StartClassMessageRequest_C2S>.read = _Read_StartClassMessageRequest_C2S;
			Reader<ClassroomStateChangeMessageRequest_C2S>.read = _Read_ClassroomStateChangeMessageRequest_C2S;
			Reader<EClassroomState>.read = _Read_EClassroomState;
			Reader<ClassroomStateChangeMessageResponse_S2C>.read = _Read_ClassroomStateChangeMessageResponse_S2C;
			Reader<ClassroomPhaseClock>.read = _Read_ClassroomPhaseClock;
			Reader<List<StudentBodyMeshData>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CStudentBodyMeshData_003E;
			Reader<StudentBodyMeshData>.read = _Read_StudentBodyMeshData;
			Reader<CaughtStudents_S2C>.read = _Read_CaughtStudents_S2C;
			Reader<ClassSettingCreatedMessageResponse_S2C>.read = _Read_ClassSettingCreatedMessageResponse_S2C;
			Reader<List<ClassroomUnitSpawn>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CClassroomUnitSpawn_003E;
			Reader<ClassEndMessageResponse_S2C>.read = _Read_ClassEndMessageResponse_S2C;
			Reader<ClassFinishPlayerScore[]>.read = _Read_ClassFinishPlayerScore_005B_005D;
			Reader<ClassFinishPlayerScore>.read = _Read_ClassFinishPlayerScore;
			Reader<MechanismUses_S2C>.read = _Read_MechanismUses_S2C;
			Reader<MechanismActivatedTips_S2C>.read = _Read_MechanismActivatedTips_S2C;
			Reader<MechanismActivatedTipsToStudent_S2C>.read = _Read_MechanismActivatedTipsToStudent_S2C;
			Reader<ActivateSurveillanceCamera_C2S>.read = _Read_ActivateSurveillanceCamera_C2S;
			Reader<LoadTableSettingSceneResponse_S2C>.read = _Read_LoadTableSettingSceneResponse_S2C;
			Reader<EBookSubject>.read = _Read_EBookSubject;
			Reader<UnitDataNet>.read = _Read_UnitDataNet;
			Reader<ExamItemNet>.read = _Read_ExamItemNet;
			Reader<List<int>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EInt32_003E;
			Reader<HotPotPlateNet>.read = _Read_HotPotPlateNet;
			Reader<HotPotThrowNet>.read = _Read_HotPotThrowNet;
			Reader<ToiletFlushItemNet[]>.read = _Read_ToiletFlushItemNet_005B_005D;
			Reader<ToiletFlushItemNet>.read = _Read_ToiletFlushItemNet;
			Reader<HotPotIngredientNet>.read = _Read_HotPotIngredientNet;
			Reader<SpeedPotionState>.read = _Read_SpeedPotionState;
			Reader<BusBoarding_S2C>.read = _Read_BusBoarding_S2C;
			Reader<List<UnitTeleportPositionMessageResponse_S2C>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CUnitTeleportPositionMessageResponse_S2C_003E;
			Reader<ClassroomTeacherSpawnPlan_S2C>.read = _Read_ClassroomTeacherSpawnPlan_S2C;
			Reader<ClassroomTeacherReady_C2S>.read = _Read_ClassroomTeacherReady_C2S;
			Reader<ClassroomTeacherPlacement_S2C>.read = _Read_ClassroomTeacherPlacement_S2C;
			Reader<ClassroomTeacherPlaced_C2S>.read = _Read_ClassroomTeacherPlaced_C2S;
			Reader<StudentGameStateRequest_C2S>.read = _Read_StudentGameStateRequest_C2S;
			Reader<StudentGameStateResponse_S2C>.read = _Read_StudentGameStateResponse_S2C;
			Reader<ComputerScreenStateRequest_C2S>.read = _Read_ComputerScreenStateRequest_C2S;
			Reader<ComputerScreenStateResponse_S2C>.read = _Read_ComputerScreenStateResponse_S2C;
			Reader<CorridorReturn_C2S>.read = _Read_CorridorReturn_C2S;
			Reader<CorridorReturn_S2C>.read = _Read_CorridorReturn_S2C;
			Reader<DoodleItemGranted_S2C>.read = _Read_DoodleItemGranted_S2C;
			Reader<DoodleCloseSeat>.read = _Read_DoodleCloseSeat;
			Reader<DoodleState>.read = _Read_DoodleState;
			Reader<BedRequest_C2S>.read = _Read_BedRequest_C2S;
			Reader<BedAction>.read = _Read_BedAction;
			Reader<BedQuery_C2S>.read = _Read_BedQuery_C2S;
			Reader<BedState_S2C>.read = _Read_BedState_S2C;
			Reader<BedPhase>.read = _Read_BedPhase;
			Reader<DroneDeployRequest_C2S>.read = _Read_DroneDeployRequest_C2S;
			Reader<DronePose_C2S>.read = _Read_DronePose_C2S;
			Reader<ExitDrone_C2S>.read = _Read_ExitDrone_C2S;
			Reader<DroneInteract_C2S>.read = _Read_DroneInteract_C2S;
			Reader<DroneInteractionKind>.read = _Read_DroneInteractionKind;
			Reader<DroneLaunched_S2C>.read = _Read_DroneLaunched_S2C;
			Reader<DronePose_S2C>.read = _Read_DronePose_S2C;
			Reader<DroneEnded_S2C>.read = _Read_DroneEnded_S2C;
			Reader<ElevatorTip_S2C>.read = _Read_ElevatorTip_S2C;
			Reader<ElevatorButton_C2S>.read = _Read_ElevatorButton_C2S;
			Reader<ElevatorButtonType>.read = _Read_ElevatorButtonType;
			Reader<ElevatorButtonAnimation_S2C>.read = _Read_ElevatorButtonAnimation_S2C;
			Reader<ElevatorPreviewReady_C2S>.read = _Read_ElevatorPreviewReady_C2S;
			Reader<MechanismStateQuery_C2S>.read = _Read_MechanismStateQuery_C2S;
			Reader<ElevatorState_S2C>.read = _Read_ElevatorState_S2C;
			Reader<ElevatorState>.read = _Read_ElevatorState;
			Reader<ElevatorTransfer_S2C>.read = _Read_ElevatorTransfer_S2C;
			Reader<ElevatorPassengerPose[]>.read = _Read_ElevatorPassengerPose_005B_005D;
			Reader<ElevatorPassengerPose>.read = _Read_ElevatorPassengerPose;
			Reader<FlashbangThrow_C2S>.read = _Read_FlashbangThrow_C2S;
			Reader<FlashbangExploded_S2C>.read = _Read_FlashbangExploded_S2C;
			Reader<FlashbangBlinded_C2S>.read = _Read_FlashbangBlinded_C2S;
			Reader<FlashlightStateRequest_C2S>.read = _Read_FlashlightStateRequest_C2S;
			Reader<FlashlightStateResponse_S2C>.read = _Read_FlashlightStateResponse_S2C;
			Reader<HotPotRequest_C2S>.read = _Read_HotPotRequest_C2S;
			Reader<HotPotOperation>.read = _Read_HotPotOperation;
			Reader<HotPotThrow_C2S>.read = _Read_HotPotThrow_C2S;
			Reader<HotPotState_S2C>.read = _Read_HotPotState_S2C;
			Reader<HotPotPlateState_S2C>.read = _Read_HotPotPlateState_S2C;
			Reader<IceBoxRequest_C2S>.read = _Read_IceBoxRequest_C2S;
			Reader<IceBoxQuery_C2S>.read = _Read_IceBoxQuery_C2S;
			Reader<IceBoxState_S2C>.read = _Read_IceBoxState_S2C;
			Reader<InkThrow_C2S>.read = _Read_InkThrow_C2S;
			Reader<InkFlight_S2C>.read = _Read_InkFlight_S2C;
			Reader<InkPoseMessage>.read = _Read_InkPoseMessage;
			Reader<InkHitMessage>.read = _Read_InkHitMessage;
			Reader<ItemDispenserRequest_C2S>.read = _Read_ItemDispenserRequest_C2S;
			Reader<ItemDispenserResult_S2C>.read = _Read_ItemDispenserResult_S2C;
			Reader<LightGroupRequest_C2S>.read = _Read_LightGroupRequest_C2S;
			Reader<LightGroupQuery_C2S>.read = _Read_LightGroupQuery_C2S;
			Reader<LightGroupState_S2C>.read = _Read_LightGroupState_S2C;
			Reader<SyncSteamLobbyCode_S2C>.read = _Read_SyncSteamLobbyCode_S2C;
			Reader<RoomJoinRejected_S2C>.read = _Read_RoomJoinRejected_S2C;
			Reader<ELoginErrorCode>.read = _Read_ELoginErrorCode;
			Reader<PlaygroundBroadcastRequest_C2S>.read = _Read_PlaygroundBroadcastRequest_C2S;
			Reader<PlaygroundBroadcastQuery_C2S>.read = _Read_PlaygroundBroadcastQuery_C2S;
			Reader<PlaygroundBroadcastState_S2C>.read = _Read_PlaygroundBroadcastState_S2C;
			Reader<ReceiveQuestMessageRequest_C2S>.read = _Read_ReceiveQuestMessageRequest_C2S;
			Reader<ReceiveQuestMessageResponse_S2C>.read = _Read_ReceiveQuestMessageResponse_S2C;
			Reader<QuestStateChangeMessageRequest_C2S>.read = _Read_QuestStateChangeMessageRequest_C2S;
			Reader<QuestStateChangeMessageResponse_S2C>.read = _Read_QuestStateChangeMessageResponse_S2C;
			Reader<QuestStartEscapeRequest_C2S>.read = _Read_QuestStartEscapeRequest_C2S;
			Reader<QuestStartEscapeResponse_S2C>.read = _Read_QuestStartEscapeResponse_S2C;
			Reader<QuestFinishRequest_C2S>.read = _Read_QuestFinishRequest_C2S;
			Reader<List<ulong>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CSystem_002EUInt64_003E;
			Reader<QuestFinishResponse_S2C>.read = _Read_QuestFinishResponse_S2C;
			Reader<ReceiveTaskRequest_C2S>.read = _Read_ReceiveTaskRequest_C2S;
			Reader<ReceiveTaskResponse_S2C>.read = _Read_ReceiveTaskResponse_S2C;
			Reader<TaskInfoChangeRequest_C2S>.read = _Read_TaskInfoChangeRequest_C2S;
			Reader<TaskInfoChangeResponse_S2C>.read = _Read_TaskInfoChangeResponse_S2C;
			Reader<StartQuestRequest_C2S>.read = _Read_StartQuestRequest_C2S;
			Reader<StartQuestResponse_S2C>.read = _Read_StartQuestResponse_S2C;
			Reader<ActivateRadioBroadcast_C2S>.read = _Read_ActivateRadioBroadcast_C2S;
			Reader<RadioBroadcastState_S2C>.read = _Read_RadioBroadcastState_S2C;
			Reader<RadioBroadcastState>.read = _Read_RadioBroadcastState;
			Reader<TrickVoiceSense_S2C>.read = _Read_TrickVoiceSense_S2C;
			Reader<RadioExercisePoseState>.read = _Read_RadioExercisePoseState;
			Reader<RadioExercisePoseQuery_C2S>.read = _Read_RadioExercisePoseQuery_C2S;
			Reader<JoinRoom_C2S>.read = _Read_JoinRoom_C2S;
			Reader<RoomPlayerInfo>.read = _Read_RoomPlayerInfo;
			Reader<RoomSteamIdQuery_C2S>.read = _Read_RoomSteamIdQuery_C2S;
			Reader<RoomSteamId_S2C>.read = _Read_RoomSteamId_S2C;
			Reader<OtherPlayerComing_S2C>.read = _Read_OtherPlayerComing_S2C;
			Reader<SyncRoomExitsUnits_S2C>.read = _Read_SyncRoomExitsUnits_S2C;
			Reader<List<RoomPlayerInfo>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerInfo_003E;
			Reader<List<UnitDataNet>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CUnitDataNet_003E;
			Reader<LeaveRoom_C2S>.read = _Read_LeaveRoom_C2S;
			Reader<LeaveRoom_S2C>.read = _Read_LeaveRoom_S2C;
			Reader<EnterLevelSceneResponse>.read = _Read_EnterLevelSceneResponse;
			Reader<List<LevelPlayerInitData>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CLevelPlayerInitData_003E;
			Reader<LevelPlayerInitData>.read = _Read_LevelPlayerInitData;
			Reader<LeaveLevelSceneResponse>.read = _Read_LeaveLevelSceneResponse;
			Reader<List<RoomPlayerBackData>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomPlayerBackData_003E;
			Reader<RoomPlayerBackData>.read = _Read_RoomPlayerBackData;
			Reader<SetNameRequest_C2S>.read = _Read_SetNameRequest_C2S;
			Reader<SetNameResponse_S2C>.read = _Read_SetNameResponse_S2C;
			Reader<PlayerChangeIdentifyRequest_C2S>.read = _Read_PlayerChangeIdentifyRequest_C2S;
			Reader<PlayerChangeIdentifyResponse_S2C>.read = _Read_PlayerChangeIdentifyResponse_S2C;
			Reader<OtherPlayerChangeIdentifyResponse_S2C>.read = _Read_OtherPlayerChangeIdentifyResponse_S2C;
			Reader<RoomKicked_S2C>.read = _Read_RoomKicked_S2C;
			Reader<RoomSettings_S2C>.read = _Read_RoomSettings_S2C;
			Reader<List<RoomVoiceState>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CRoomVoiceState_003E;
			Reader<RoomVoiceState>.read = _Read_RoomVoiceState;
			Reader<UseSkillMessageRequest_C2S>.read = _Read_UseSkillMessageRequest_C2S;
			Reader<UseSkillMessageResponse_S2C>.read = _Read_UseSkillMessageResponse_S2C;
			Reader<AnswerQuestionMessageRequest_C2S>.read = _Read_AnswerQuestionMessageRequest_C2S;
			Reader<AnswerQuestionMessageResponse_S2C>.read = _Read_AnswerQuestionMessageResponse_S2C;
			Reader<TeacherStopWatchMessageRequest_C2S>.read = _Read_TeacherStopWatchMessageRequest_C2S;
			Reader<TeacherStopWatchMessageResponse_S2C>.read = _Read_TeacherStopWatchMessageResponse_S2C;
			Reader<TeacherBindStudentMessageRequest_C2S>.read = _Read_TeacherBindStudentMessageRequest_C2S;
			Reader<TeacherBindStudentMessageResponse_S2C>.read = _Read_TeacherBindStudentMessageResponse_S2C;
			Reader<StudentReleaseMessageRequest_C2S>.read = _Read_StudentReleaseMessageRequest_C2S;
			Reader<StudentReleaseMessageResponse_S2C>.read = _Read_StudentReleaseMessageResponse_S2C;
			Reader<SportsEquipmentRequest_C2S>.read = _Read_SportsEquipmentRequest_C2S;
			Reader<SportsEquipmentQuery_C2S>.read = _Read_SportsEquipmentQuery_C2S;
			Reader<SportsEquipmentState_S2C>.read = _Read_SportsEquipmentState_S2C;
			Reader<UnLockAchievement_S2C>.read = _Read_UnLockAchievement_S2C;
			Reader<StudentCrawlRequest_C2S>.read = _Read_StudentCrawlRequest_C2S;
			Reader<StudentCrawlResponse_S2C>.read = _Read_StudentCrawlResponse_S2C;
			Reader<TaserFire_C2S>.read = _Read_TaserFire_C2S;
			Reader<TaserFired_S2C>.read = _Read_TaserFired_S2C;
			Reader<TaserHit_S2C>.read = _Read_TaserHit_S2C;
			Reader<TaserImpact_C2S>.read = _Read_TaserImpact_C2S;
			Reader<TeacherSlashFire_C2S>.read = _Read_TeacherSlashFire_C2S;
			Reader<TeacherSlashFired_S2C>.read = _Read_TeacherSlashFired_S2C;
			Reader<TeacherSlashEnd_C2S>.read = _Read_TeacherSlashEnd_C2S;
			Reader<TeacherSlashDroneHit_C2S>.read = _Read_TeacherSlashDroneHit_C2S;
			Reader<TeacherSlashEnded_S2C>.read = _Read_TeacherSlashEnded_S2C;
			Reader<ToiletRequest_C2S>.read = _Read_ToiletRequest_C2S;
			Reader<ToiletOperation>.read = _Read_ToiletOperation;
			Reader<ToiletState_S2C>.read = _Read_ToiletState_S2C;
			Reader<ToiletLeftoversDrop_C2S>.read = _Read_ToiletLeftoversDrop_C2S;
			Reader<ToiletLeftoversDrop_S2C>.read = _Read_ToiletLeftoversDrop_S2C;
			Reader<InteractionRejected_S2C>.read = _Read_InteractionRejected_S2C;
			Reader<BroomSweep_C2S>.read = _Read_BroomSweep_C2S;
			Reader<BroomSweepItemFound_S2C>.read = _Read_BroomSweepItemFound_S2C;
			Reader<SyncPlayerPose_S2C>.read = _Read_SyncPlayerPose_S2C;
			Reader<UnitDestroyMessageRequest_C2S>.read = _Read_UnitDestroyMessageRequest_C2S;
			Reader<ItemUseCompleted_C2S>.read = _Read_ItemUseCompleted_C2S;
			Reader<FoodOpenRequest_C2S>.read = _Read_FoodOpenRequest_C2S;
			Reader<FoodOpened_S2C>.read = _Read_FoodOpened_S2C;
			Reader<UnitDestroyMessageResponse_S2C>.read = _Read_UnitDestroyMessageResponse_S2C;
			Reader<BubbleGumScaleRequest_C2S>.read = _Read_BubbleGumScaleRequest_C2S;
			Reader<BubbleGumScaleResponse_C2S>.read = _Read_BubbleGumScaleResponse_C2S;
			Reader<UnitCreateByMarkSyncMessageRequest_C2S>.read = _Read_UnitCreateByMarkSyncMessageRequest_C2S;
			Reader<UnitPoseCatchup_C2S>.read = _Read_UnitPoseCatchup_C2S;
			Reader<UnitCreateByMarkSyncMessageResponse_S2C>.read = _Read_UnitCreateByMarkSyncMessageResponse_S2C;
			Reader<List<MarkedUnitSpawn>>.read = _Read_System_002ECollections_002EGeneric_002EList_00601_003CMarkedUnitSpawn_003E;
			Reader<DrawerStateMessageRequest_C2S>.read = _Read_DrawerStateMessageRequest_C2S;
			Reader<DrawerAddItemRequest_C2S>.read = _Read_DrawerAddItemRequest_C2S;
			Reader<DrawerAddItemResponse_S2C>.read = _Read_DrawerAddItemResponse_S2C;
			Reader<ChairSittedMessageRequest_C2S>.read = _Read_ChairSittedMessageRequest_C2S;
			Reader<ChairSittedMessageResponse_S2C>.read = _Read_ChairSittedMessageResponse_S2C;
			Reader<BookStateChangeMessageRequest_C2S>.read = _Read_BookStateChangeMessageRequest_C2S;
			Reader<EBookState>.read = _Read_EBookState;
			Reader<UseItemMessageRequest_C2S>.read = _Read_UseItemMessageRequest_C2S;
			Reader<UseItemMessageResponse_S2C>.read = _Read_UseItemMessageResponse_S2C;
			Reader<UnitTeleportPositionMessageRequest_C2S>.read = _Read_UnitTeleportPositionMessageRequest_C2S;
			Reader<UnitAddForceMessageRequest_C2S>.read = _Read_UnitAddForceMessageRequest_C2S;
			Reader<ForceMode>.read = _Read_UnityEngine_002EForceMode;
			Reader<UnitAddForceMessageResponse_S2C>.read = _Read_UnitAddForceMessageResponse_S2C;
			Reader<BubbleInMouseRequest_C2S>.read = _Read_BubbleInMouseRequest_C2S;
			Reader<BubbleInMouseResponse_S2C>.read = _Read_BubbleInMouseResponse_S2C;
			Reader<SmokeActiveRequest_C2S>.read = _Read_SmokeActiveRequest_C2S;
			Reader<SmokeActiveResponse_S2C>.read = _Read_SmokeActiveResponse_S2C;
			Reader<SpawnFxSyncRequest_C2S>.read = _Read_SpawnFxSyncRequest_C2S;
			Reader<SpawnFxSyncResponse_S2C>.read = _Read_SpawnFxSyncResponse_S2C;
			Reader<RecycleFxSyncRequest_C2S>.read = _Read_RecycleFxSyncRequest_C2S;
			Reader<RecycleFxSyncResponse_S2C>.read = _Read_RecycleFxSyncResponse_S2C;
			Reader<SpawnFxEffectRequest_C2S>.read = _Read_SpawnFxEffectRequest_C2S;
			Reader<FlashFaceTiming>.read = _Read_FlashFaceTiming;
			Reader<SpawnFxEffectResponse_S2C>.read = _Read_SpawnFxEffectResponse_S2C;
			Reader<RecycleFxEffectRequest_C2S>.read = _Read_RecycleFxEffectRequest_C2S;
			Reader<RecycleFxEffectResponse_S2C>.read = _Read_RecycleFxEffectResponse_S2C;
			Reader<TeacherBookReadingRequest_C2S>.read = _Read_TeacherBookReadingRequest_C2S;
			Reader<TeacherBookReadingResponse_S2C>.read = _Read_TeacherBookReadingResponse_S2C;
			Reader<ChalkHitRequest_C2S>.read = _Read_ChalkHitRequest_C2S;
			Reader<EStunType>.read = _Read_EStunType;
			Reader<ChalkHitConfirmed_S2C>.read = _Read_ChalkHitConfirmed_S2C;
			Reader<StudentGetStunRequest_C2S>.read = _Read_StudentGetStunRequest_C2S;
			Reader<StudentGetStunResponse_S2C>.read = _Read_StudentGetStunResponse_S2C;
			Reader<PhoneLightStateRequest_C2S>.read = _Read_PhoneLightStateRequest_C2S;
			Reader<PhoneLightStateResponse_S2C>.read = _Read_PhoneLightStateResponse_S2C;
			Reader<PlayerInvisibilityRequest_C2S>.read = _Read_PlayerInvisibilityRequest_C2S;
			Reader<PlayerInvisibilityState_S2C>.read = _Read_PlayerInvisibilityState_S2C;
			Reader<DrinkInvisibilityPotion_C2S>.read = _Read_DrinkInvisibilityPotion_C2S;
			Reader<CloakRescueRequest_C2S>.read = _Read_CloakRescueRequest_C2S;
			Reader<CloakRescueState_S2C>.read = _Read_CloakRescueState_S2C;
			Reader<DrinkSpeedPotion_C2S>.read = _Read_DrinkSpeedPotion_C2S;
			Reader<SpeedPotionState_S2C>.read = _Read_SpeedPotionState_S2C;
			Reader<DrinkShrinkPotion_C2S>.read = _Read_DrinkShrinkPotion_C2S;
			Reader<PlayerSizeRestored_C2S>.read = _Read_PlayerSizeRestored_C2S;
			Reader<ShrinkPotionState_S2C>.read = _Read_ShrinkPotionState_S2C;
			Reader<PlayerSizeRelocation_S2C>.read = _Read_PlayerSizeRelocation_S2C;
			Reader<EdgegapAdmissionMessage>.read = _Read_EdgegapAdmissionMessage;
			Reader<EdgegapAdmissionAccepted>.read = _Read_EdgegapAdmissionAccepted;
			Reader<ExamItemRequest>.read = _Read_ExamItemRequest;
			Reader<ExamItemOperation>.read = _Read_ExamItemOperation;
			Reader<ExamItemResult>.read = _Read_ExamItemResult;
			Reader<ExamStudentSnapshot>.read = _Read_ExamStudentSnapshot;
			Reader<int[]>.read = _Read_System_002EInt32_005B_005D;
			Reader<ExamInspirationNet[]>.read = _Read_ExamInspirationNet_005B_005D;
			Reader<ExamInspirationNet>.read = _Read_ExamInspirationNet;
			Reader<ExamPaperSnapshot>.read = _Read_ExamPaperSnapshot;
			Reader<ExamPaperAnswerDelta>.read = _Read_ExamPaperAnswerDelta;
			Reader<ExamInspirationDelta>.read = _Read_ExamInspirationDelta;
			Reader<ExamItemSnapshot>.read = _Read_ExamItemSnapshot;
			Reader<ExamWriteRequest>.read = _Read_ExamWriteRequest;
			Reader<ExamWriteOperation>.read = _Read_ExamWriteOperation;
			Reader<ExamAnswerFinished_C2S>.read = _Read_ExamAnswerFinished_C2S;
			Reader<CampusTrafficHit>.read = _Read_CampusTrafficHit;
			Reader<CampusTrafficQuery_C2S>.read = _Read_CampusTrafficQuery_C2S;
			Reader<CampusTrafficState_S2C>.read = _Read_CampusTrafficState_S2C;
			Reader<CampusGateAlarm_S2C>.read = _Read_CampusGateAlarm_S2C;
			Reader<RingFakeClassBell_C2S>.read = _Read_RingFakeClassBell_C2S;
			Reader<FakeClassBellRang_S2C>.read = _Read_FakeClassBellRang_S2C;
			Reader<CampusDetectorAlarm>.read = _Read_CampusDetectorAlarm;
			Reader<SurveillanceCameraState_S2C>.read = _Read_SurveillanceCameraState_S2C;
			Reader<SurveillanceCameraState>.read = _Read_SurveillanceCameraState;
			Reader<TeacherExhaustionRequest_C2S>.read = _Read_TeacherExhaustionRequest_C2S;
			Reader<TeacherExhaustionState_S2C>.read = _Read_TeacherExhaustionState_S2C;
		}
	}
}
