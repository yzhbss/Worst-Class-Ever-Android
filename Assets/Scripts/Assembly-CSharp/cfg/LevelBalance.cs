using Luban;

namespace cfg
{
	public sealed class LevelBalance : BeanBase
	{
		public readonly int FloorId;

		public readonly float TeacherPassiveDrainMultiplierMale;

		public readonly float TeacherPassiveDrainMultiplierFemale;

		public readonly float TeacherSprintDrainMultiplierMale;

		public readonly float TeacherSprintDrainMultiplierFemale;

		public readonly float BlackboardRecoveryRateMultiplierMale;

		public readonly float BlackboardRecoveryRateMultiplierFemale;

		public readonly float TeacherSprintSpeedMultiplierMale;

		public readonly float TeacherSprintSpeedMultiplierFemale;

		public readonly float ChalkThrowSpeedMale;

		public readonly float ChalkThrowSpeedFemale;

		public readonly float EraserThrowSpeedMale;

		public readonly float EraserThrowSpeedFemale;

		public const int __ID__ = 1104249560;

		public LevelBalance(JSONNode _buf)
		{
			if (!_buf["FloorId"].IsNumber)
			{
				throw new SerializationException();
			}
			FloorId = _buf["FloorId"];
			if (!_buf["TeacherPassiveDrainMultiplierMale"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherPassiveDrainMultiplierMale = _buf["TeacherPassiveDrainMultiplierMale"];
			if (!_buf["TeacherPassiveDrainMultiplierFemale"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherPassiveDrainMultiplierFemale = _buf["TeacherPassiveDrainMultiplierFemale"];
			if (!_buf["TeacherSprintDrainMultiplierMale"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSprintDrainMultiplierMale = _buf["TeacherSprintDrainMultiplierMale"];
			if (!_buf["TeacherSprintDrainMultiplierFemale"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSprintDrainMultiplierFemale = _buf["TeacherSprintDrainMultiplierFemale"];
			if (!_buf["BlackboardRecoveryRateMultiplierMale"].IsNumber)
			{
				throw new SerializationException();
			}
			BlackboardRecoveryRateMultiplierMale = _buf["BlackboardRecoveryRateMultiplierMale"];
			if (!_buf["BlackboardRecoveryRateMultiplierFemale"].IsNumber)
			{
				throw new SerializationException();
			}
			BlackboardRecoveryRateMultiplierFemale = _buf["BlackboardRecoveryRateMultiplierFemale"];
			if (!_buf["TeacherSprintSpeedMultiplierMale"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSprintSpeedMultiplierMale = _buf["TeacherSprintSpeedMultiplierMale"];
			if (!_buf["TeacherSprintSpeedMultiplierFemale"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSprintSpeedMultiplierFemale = _buf["TeacherSprintSpeedMultiplierFemale"];
			if (!_buf["ChalkThrowSpeedMale"].IsNumber)
			{
				throw new SerializationException();
			}
			ChalkThrowSpeedMale = _buf["ChalkThrowSpeedMale"];
			if (!_buf["ChalkThrowSpeedFemale"].IsNumber)
			{
				throw new SerializationException();
			}
			ChalkThrowSpeedFemale = _buf["ChalkThrowSpeedFemale"];
			if (!_buf["EraserThrowSpeedMale"].IsNumber)
			{
				throw new SerializationException();
			}
			EraserThrowSpeedMale = _buf["EraserThrowSpeedMale"];
			if (!_buf["EraserThrowSpeedFemale"].IsNumber)
			{
				throw new SerializationException();
			}
			EraserThrowSpeedFemale = _buf["EraserThrowSpeedFemale"];
		}

		public static LevelBalance DeserializeLevelBalance(JSONNode _buf)
		{
			return new LevelBalance(_buf);
		}

		public override int GetTypeId()
		{
			return 1104249560;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] array = new string[27];
			array[0] = "{ FloorId:";
			int floorId = FloorId;
			array[1] = floorId.ToString();
			array[2] = ",TeacherPassiveDrainMultiplierMale:";
			float teacherPassiveDrainMultiplierMale = TeacherPassiveDrainMultiplierMale;
			array[3] = teacherPassiveDrainMultiplierMale.ToString();
			array[4] = ",TeacherPassiveDrainMultiplierFemale:";
			teacherPassiveDrainMultiplierMale = TeacherPassiveDrainMultiplierFemale;
			array[5] = teacherPassiveDrainMultiplierMale.ToString();
			array[6] = ",TeacherSprintDrainMultiplierMale:";
			teacherPassiveDrainMultiplierMale = TeacherSprintDrainMultiplierMale;
			array[7] = teacherPassiveDrainMultiplierMale.ToString();
			array[8] = ",TeacherSprintDrainMultiplierFemale:";
			teacherPassiveDrainMultiplierMale = TeacherSprintDrainMultiplierFemale;
			array[9] = teacherPassiveDrainMultiplierMale.ToString();
			array[10] = ",BlackboardRecoveryRateMultiplierMale:";
			teacherPassiveDrainMultiplierMale = BlackboardRecoveryRateMultiplierMale;
			array[11] = teacherPassiveDrainMultiplierMale.ToString();
			array[12] = ",BlackboardRecoveryRateMultiplierFemale:";
			teacherPassiveDrainMultiplierMale = BlackboardRecoveryRateMultiplierFemale;
			array[13] = teacherPassiveDrainMultiplierMale.ToString();
			array[14] = ",TeacherSprintSpeedMultiplierMale:";
			teacherPassiveDrainMultiplierMale = TeacherSprintSpeedMultiplierMale;
			array[15] = teacherPassiveDrainMultiplierMale.ToString();
			array[16] = ",TeacherSprintSpeedMultiplierFemale:";
			teacherPassiveDrainMultiplierMale = TeacherSprintSpeedMultiplierFemale;
			array[17] = teacherPassiveDrainMultiplierMale.ToString();
			array[18] = ",ChalkThrowSpeedMale:";
			teacherPassiveDrainMultiplierMale = ChalkThrowSpeedMale;
			array[19] = teacherPassiveDrainMultiplierMale.ToString();
			array[20] = ",ChalkThrowSpeedFemale:";
			teacherPassiveDrainMultiplierMale = ChalkThrowSpeedFemale;
			array[21] = teacherPassiveDrainMultiplierMale.ToString();
			array[22] = ",EraserThrowSpeedMale:";
			teacherPassiveDrainMultiplierMale = EraserThrowSpeedMale;
			array[23] = teacherPassiveDrainMultiplierMale.ToString();
			array[24] = ",EraserThrowSpeedFemale:";
			teacherPassiveDrainMultiplierMale = EraserThrowSpeedFemale;
			array[25] = teacherPassiveDrainMultiplierMale.ToString();
			array[26] = ",}";
			return string.Concat(array);
		}
	}
}
