using Luban;

namespace cfg
{
	public sealed class Fx : BeanBase
	{
		public readonly int ID;

		public readonly int Time;

		public readonly bool Loop;

		public readonly vector3 Offset;

		public readonly string AssetPath;

		public const int __ID__ = 2290;

		public Fx(JSONNode _buf)
		{
			if (!_buf["ID"].IsNumber)
			{
				throw new SerializationException();
			}
			ID = _buf["ID"];
			if (!_buf["Time"].IsNumber)
			{
				throw new SerializationException();
			}
			Time = _buf["Time"];
			if (!_buf["Loop"].IsBoolean)
			{
				throw new SerializationException();
			}
			Loop = _buf["Loop"];
			if (!_buf["Offset"].IsObject)
			{
				throw new SerializationException();
			}
			Offset = vector3.Deserializevector3(_buf["Offset"]);
			if (!_buf["AssetPath"].IsString)
			{
				throw new SerializationException();
			}
			AssetPath = _buf["AssetPath"];
		}

		public static Fx DeserializeFx(JSONNode _buf)
		{
			return new Fx(_buf);
		}

		public override int GetTypeId()
		{
			return 2290;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[11]
			{
				"{ ID:", null, null, null, null, null, null, null, null, null,
				null
			};
			int iD = ID;
			obj[1] = iD.ToString();
			obj[2] = ",Time:";
			iD = Time;
			obj[3] = iD.ToString();
			obj[4] = ",Loop:";
			bool loop = Loop;
			obj[5] = loop.ToString();
			obj[6] = ",Offset:";
			obj[7] = Offset.ToString();
			obj[8] = ",AssetPath:";
			obj[9] = AssetPath;
			obj[10] = ",}";
			return string.Concat(obj);
		}
	}
}
