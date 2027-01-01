using Luban;

namespace cfg
{
	public struct vector4
	{
		public readonly float X;

		public readonly float Y;

		public readonly float Z;

		public readonly float W;

		public vector4(JSONNode _buf)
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
			if (!_buf["w"].IsNumber)
			{
				throw new SerializationException();
			}
			W = _buf["w"];
		}

		public static vector4 Deserializevector4(JSONNode _buf)
		{
			return new vector4(_buf);
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[9] { "{ x:", null, null, null, null, null, null, null, null };
			float x = X;
			obj[1] = x.ToString();
			obj[2] = ",y:";
			x = Y;
			obj[3] = x.ToString();
			obj[4] = ",z:";
			x = Z;
			obj[5] = x.ToString();
			obj[6] = ",w:";
			x = W;
			obj[7] = x.ToString();
			obj[8] = ",}";
			return string.Concat(obj);
		}
	}
}
