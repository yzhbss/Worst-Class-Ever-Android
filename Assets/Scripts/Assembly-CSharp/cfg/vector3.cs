using Luban;

namespace cfg
{
	public struct vector3
	{
		public readonly float X;

		public readonly float Y;

		public readonly float Z;

		public vector3(JSONNode _buf)
		{
			if (!_buf["x"].IsNumber)
			{
				throw new SerializationException();
			}
			X = _buf["x"];
			if (!_buf["y"].IsNumber)
			{
				throw new SerializationException();
			}
			Y = _buf["y"];
			if (!_buf["z"].IsNumber)
			{
				throw new SerializationException();
			}
			Z = _buf["z"];
		}

		public static vector3 Deserializevector3(JSONNode _buf)
		{
			return new vector3(_buf);
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[7] { "{ x:", null, null, null, null, null, null };
			float x = X;
			obj[1] = x.ToString();
			obj[2] = ",y:";
			x = Y;
			obj[3] = x.ToString();
			obj[4] = ",z:";
			x = Z;
			obj[5] = x.ToString();
			obj[6] = ",}";
			return string.Concat(obj);
		}
	}
}
