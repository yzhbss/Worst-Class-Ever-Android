using Luban;

namespace cfg
{
	public sealed class StudentNumBalance : BeanBase
	{
		public readonly int Id;

		public readonly float StudentTargetScore;

		public readonly float TeacherEnergyDrainPerTick;

		public readonly float BlackboardEnergyRecovery;

		public readonly int StudentCaptureEnergyReward;

		public readonly float BlackboardEnergyRecoveryPerTick;

		public readonly float RecentRescueExtraTime;

		public readonly float ItemWeightPercent;

		public readonly float TeacherAttackStunDuration;

		public readonly float? ItemRefillCooldownSeconds;

		public const int __ID__ = 1145424113;

		public StudentNumBalance(JSONNode _buf)
		{
			if (!_buf["Id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["Id"];
			if (!_buf["StudentTargetScore"].IsNumber)
			{
				throw new SerializationException();
			}
			StudentTargetScore = _buf["StudentTargetScore"];
			if (!_buf["TeacherEnergyDrainPerTick"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherEnergyDrainPerTick = _buf["TeacherEnergyDrainPerTick"];
			if (!_buf["BlackboardEnergyRecovery"].IsNumber)
			{
				throw new SerializationException();
			}
			BlackboardEnergyRecovery = _buf["BlackboardEnergyRecovery"];
			if (!_buf["StudentCaptureEnergyReward"].IsNumber)
			{
				throw new SerializationException();
			}
			StudentCaptureEnergyReward = _buf["StudentCaptureEnergyReward"];
			if (!_buf["BlackboardEnergyRecoveryPerTick"].IsNumber)
			{
				throw new SerializationException();
			}
			BlackboardEnergyRecoveryPerTick = _buf["BlackboardEnergyRecoveryPerTick"];
			if (!_buf["RecentRescueExtraTime"].IsNumber)
			{
				throw new SerializationException();
			}
			RecentRescueExtraTime = _buf["RecentRescueExtraTime"];
			if (!_buf["ItemWeightPercent"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightPercent = _buf["ItemWeightPercent"];
			if (!_buf["TeacherAttackStunDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherAttackStunDuration = _buf["TeacherAttackStunDuration"];
			JSONNode jSONNode = _buf["ItemRefillCooldownSeconds"];
			if (jSONNode.Tag != JSONNodeType.None && jSONNode.Tag != JSONNodeType.NullValue)
			{
				if (!jSONNode.IsNumber)
				{
					throw new SerializationException();
				}
				ItemRefillCooldownSeconds = jSONNode;
			}
			else
			{
				ItemRefillCooldownSeconds = null;
			}
		}

		public static StudentNumBalance DeserializeStudentNumBalance(JSONNode _buf)
		{
			return new StudentNumBalance(_buf);
		}

		public override int GetTypeId()
		{
			return 1145424113;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] array = new string[21];
			array[0] = "{ Id:";
			int id = Id;
			array[1] = id.ToString();
			array[2] = ",StudentTargetScore:";
			float studentTargetScore = StudentTargetScore;
			array[3] = studentTargetScore.ToString();
			array[4] = ",TeacherEnergyDrainPerTick:";
			studentTargetScore = TeacherEnergyDrainPerTick;
			array[5] = studentTargetScore.ToString();
			array[6] = ",BlackboardEnergyRecovery:";
			studentTargetScore = BlackboardEnergyRecovery;
			array[7] = studentTargetScore.ToString();
			array[8] = ",StudentCaptureEnergyReward:";
			id = StudentCaptureEnergyReward;
			array[9] = id.ToString();
			array[10] = ",BlackboardEnergyRecoveryPerTick:";
			studentTargetScore = BlackboardEnergyRecoveryPerTick;
			array[11] = studentTargetScore.ToString();
			array[12] = ",RecentRescueExtraTime:";
			studentTargetScore = RecentRescueExtraTime;
			array[13] = studentTargetScore.ToString();
			array[14] = ",ItemWeightPercent:";
			studentTargetScore = ItemWeightPercent;
			array[15] = studentTargetScore.ToString();
			array[16] = ",TeacherAttackStunDuration:";
			studentTargetScore = TeacherAttackStunDuration;
			array[17] = studentTargetScore.ToString();
			array[18] = ",ItemRefillCooldownSeconds:";
			array[19] = ItemRefillCooldownSeconds.ToString();
			array[20] = ",}";
			return string.Concat(array);
		}
	}
}
