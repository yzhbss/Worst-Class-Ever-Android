using Luban;

namespace cfg
{
	public struct vector2
	{
		public readonly float X;

		public readonly float Y;

		public vector2(JSONNode _buf)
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
		}

		public static vector2 Deserializevector2(JSONNode _buf)
		{
			return new vector2(_buf);
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[5] { "{ x:", null, null, null, null };
			float x = X;
			obj[1] = x.ToString();
			obj[2] = ",y:";
			x = Y;
			obj[3] = x.ToString();
			obj[4] = ",}";
			return string.Concat(obj);
		}
	}
}
