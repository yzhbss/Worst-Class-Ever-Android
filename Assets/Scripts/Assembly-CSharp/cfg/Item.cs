using System.Collections.Generic;
using Luban;

namespace cfg
{
	public sealed class Item : BeanBase
	{
		public readonly int Id;

		public readonly string Name;

		public readonly string IconPath;

		public readonly bool UseType1;

		public readonly bool UseType2;

		public readonly float UseType1Duration;

		public readonly float UseType2Duration;

		public readonly float Durability;

		public readonly List<float> Effect;

		public readonly bool NeedLookToTarget;

		public readonly bool LockCameraOnUsing;

		public readonly int MountPos;

		public readonly List<List<string>> OperationCmds;

		public readonly bool? UseFastFlightSync;

		public readonly bool? CanStoreInBackpack;

		public const int __ID__ = 2289459;

		public float BuffDuration => EffectValue(2);

		public float MoveSpeedIncrease => EffectValue(3);

		public float ShrinkScale => EffectValue(3);

		public float SmokeActivationDelay => EffectValue(1);

		public float SmokeActivationMaxSpeed => EffectValue(2);

		public float FlashbangActivationDelay => EffectValue(1);

		public float FlashbangActivationMaxSpeedSquared => EffectValue(2);

		public float BananaActivationMaxSpeedSquared => EffectValue(2);

		public float BananaSettleDuration => EffectValue(3);

		public float BananaTriggerRadius => EffectValue(4);

		public float BananaTriggerHeightTolerance => EffectValue(5);

		public float InkMaxFlightDuration => EffectValue(1);

		public float InkCollisionSweepRadius => EffectValue(2);

		public float PhoneUseScore => EffectValue(0);

		public float PhoneRingIntervalMin => EffectValue(2);

		public float PhoneRingIntervalMax => EffectValue(3);

		public float BroomSweepRadius => EffectValue(0);

		public float FakeBellResponseChance => EffectValue(0);

		public float DroneDuration => EffectValue(0);

		public float DroneRange => EffectValue(1);

		public float DroneSpeed => EffectValue(2);

		public float DroneRescueDistance => EffectValue(3);

		public float DroneVerticalSpeed
		{
			get
			{
				float num = EffectValue(4);
				if (!(num > 0f))
				{
					return DroneSpeed;
				}
				return num;
			}
		}

		private float EffectValue(int index)
		{
			if (Effect == null || index >= Effect.Count)
			{
				return 0f;
			}
			float num = Effect[index];
			if (!float.IsNaN(num) && !float.IsInfinity(num))
			{
				return num;
			}
			return 0f;
		}

		public Item(JSONNode _buf)
		{
			if (!_buf["Id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["Id"];
			if (!_buf["Name"].IsString)
			{
				throw new SerializationException();
			}
			Name = _buf["Name"];
			if (!_buf["IconPath"].IsString)
			{
				throw new SerializationException();
			}
			IconPath = _buf["IconPath"];
			if (!_buf["UseType1"].IsBoolean)
			{
				throw new SerializationException();
			}
			UseType1 = _buf["UseType1"];
			if (!_buf["UseType2"].IsBoolean)
			{
				throw new SerializationException();
			}
			UseType2 = _buf["UseType2"];
			if (!_buf["UseType1Duration"].IsNumber)
			{
				throw new SerializationException();
			}
			UseType1Duration = _buf["UseType1Duration"];
			if (!_buf["UseType2Duration"].IsNumber)
			{
				throw new SerializationException();
			}
			UseType2Duration = _buf["UseType2Duration"];
			if (!_buf["Durability"].IsNumber)
			{
				throw new SerializationException();
			}
			Durability = _buf["Durability"];
			JSONNode jSONNode = _buf["Effect"];
			if (!jSONNode.IsArray)
			{
				throw new SerializationException();
			}
			Effect = new List<float>(jSONNode.Count);
			foreach (JSONNode child in jSONNode.Children)
			{
				if (!child.IsNumber)
				{
					throw new SerializationException();
				}
				float item = child;
				Effect.Add(item);
			}
			if (!_buf["NeedLookToTarget"].IsBoolean)
			{
				throw new SerializationException();
			}
			NeedLookToTarget = _buf["NeedLookToTarget"];
			if (!_buf["LockCameraOnUsing"].IsBoolean)
			{
				throw new SerializationException();
			}
			LockCameraOnUsing = _buf["LockCameraOnUsing"];
			if (!_buf["MountPos"].IsNumber)
			{
				throw new SerializationException();
			}
			MountPos = _buf["MountPos"];
			JSONNode jSONNode2 = _buf["OperationCmds"];
			if (!jSONNode2.IsArray)
			{
				throw new SerializationException();
			}
			OperationCmds = new List<List<string>>(jSONNode2.Count);
			foreach (JSONNode child2 in jSONNode2.Children)
			{
				if (!child2.IsArray)
				{
					throw new SerializationException();
				}
				List<string> list = new List<string>(child2.Count);
				foreach (JSONNode child3 in child2.Children)
				{
					if (!child3.IsString)
					{
						throw new SerializationException();
					}
					string item2 = child3;
					list.Add(item2);
				}
				OperationCmds.Add(list);
			}
			JSONNode jSONNode3 = _buf["UseFastFlightSync"];
			if (jSONNode3.Tag != JSONNodeType.None && jSONNode3.Tag != JSONNodeType.NullValue)
			{
				if (!jSONNode3.IsBoolean)
				{
					throw new SerializationException();
				}
				UseFastFlightSync = jSONNode3;
			}
			else
			{
				UseFastFlightSync = null;
			}
			JSONNode jSONNode4 = _buf["CanStoreInBackpack"];
			if (jSONNode4.Tag != JSONNodeType.None && jSONNode4.Tag != JSONNodeType.NullValue)
			{
				if (!jSONNode4.IsBoolean)
				{
					throw new SerializationException();
				}
				CanStoreInBackpack = jSONNode4;
			}
			else
			{
				CanStoreInBackpack = null;
			}
		}

		public static Item DeserializeItem(JSONNode _buf)
		{
			return new Item(_buf);
		}

		public override int GetTypeId()
		{
			return 2289459;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] array = new string[31];
			array[0] = "{ Id:";
			int id = Id;
			array[1] = id.ToString();
			array[2] = ",Name:";
			array[3] = Name;
			array[4] = ",IconPath:";
			array[5] = IconPath;
			array[6] = ",UseType1:";
			bool useType = UseType1;
			array[7] = useType.ToString();
			array[8] = ",UseType2:";
			useType = UseType2;
			array[9] = useType.ToString();
			array[10] = ",UseType1Duration:";
			float useType1Duration = UseType1Duration;
			array[11] = useType1Duration.ToString();
			array[12] = ",UseType2Duration:";
			useType1Duration = UseType2Duration;
			array[13] = useType1Duration.ToString();
			array[14] = ",Durability:";
			useType1Duration = Durability;
			array[15] = useType1Duration.ToString();
			array[16] = ",Effect:";
			array[17] = StringUtil.CollectionToString(Effect);
			array[18] = ",NeedLookToTarget:";
			useType = NeedLookToTarget;
			array[19] = useType.ToString();
			array[20] = ",LockCameraOnUsing:";
			useType = LockCameraOnUsing;
			array[21] = useType.ToString();
			array[22] = ",MountPos:";
			id = MountPos;
			array[23] = id.ToString();
			array[24] = ",OperationCmds:";
			array[25] = StringUtil.CollectionToString(OperationCmds);
			array[26] = ",UseFastFlightSync:";
			array[27] = UseFastFlightSync.ToString();
			array[28] = ",CanStoreInBackpack:";
			array[29] = CanStoreInBackpack.ToString();
			array[30] = ",}";
			return string.Concat(array);
		}
	}
}
