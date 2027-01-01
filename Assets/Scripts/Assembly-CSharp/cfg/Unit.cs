using Luban;

namespace cfg
{
	public sealed class Unit : BeanBase
	{
		public readonly int Id;

		public readonly string Name;

		public readonly int Type;

		public readonly int SubType;

		public readonly string ModelPath;

		public readonly string IconPath;

		public readonly float ExtraInterectDistance;

		public const int __ID__ = 2641316;

		public Unit(JSONNode _buf)
		{
			if (!_buf["id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["id"];
			if (!_buf["name"].IsString)
			{
				throw new SerializationException();
			}
			Name = _buf["name"];
			if (!_buf["Type"].IsNumber)
			{
				throw new SerializationException();
			}
			Type = _buf["Type"];
			if (!_buf["SubType"].IsNumber)
			{
				throw new SerializationException();
			}
			SubType = _buf["SubType"];
			if (!_buf["modelPath"].IsString)
			{
				throw new SerializationException();
			}
			ModelPath = _buf["modelPath"];
			if (!_buf["iconPath"].IsString)
			{
				throw new SerializationException();
			}
			IconPath = _buf["iconPath"];
			if (!_buf["ExtraInterectDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			ExtraInterectDistance = _buf["ExtraInterectDistance"];
		}

		public static Unit DeserializeUnit(JSONNode _buf)
		{
			return new Unit(_buf);
		}

		public override int GetTypeId()
		{
			return 2641316;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[15]
			{
				"{ id:", null, null, null, null, null, null, null, null, null,
				null, null, null, null, null
			};
			int id = Id;
			obj[1] = id.ToString();
			obj[2] = ",name:";
			obj[3] = Name;
			obj[4] = ",Type:";
			id = Type;
			obj[5] = id.ToString();
			obj[6] = ",SubType:";
			id = SubType;
			obj[7] = id.ToString();
			obj[8] = ",modelPath:";
			obj[9] = ModelPath;
			obj[10] = ",iconPath:";
			obj[11] = IconPath;
			obj[12] = ",ExtraInterectDistance:";
			float extraInterectDistance = ExtraInterectDistance;
			obj[13] = extraInterectDistance.ToString();
			obj[14] = ",}";
			return string.Concat(obj);
		}
	}
}
