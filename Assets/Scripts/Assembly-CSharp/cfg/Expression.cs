using Luban;

namespace cfg
{
	public sealed class Expression : BeanBase
	{
		public readonly int Id;

		public readonly string Name;

		public readonly int Type;

		public readonly string Icon;

		public readonly string AnimParam;

		public readonly int Sort;

		public readonly float Time;

		public const int __ID__ = 198012600;

		public Expression(JSONNode _buf)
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
			if (!_buf["Type"].IsNumber)
			{
				throw new SerializationException();
			}
			Type = _buf["Type"];
			if (!_buf["Icon"].IsString)
			{
				throw new SerializationException();
			}
			Icon = _buf["Icon"];
			if (!_buf["AnimParam"].IsString)
			{
				throw new SerializationException();
			}
			AnimParam = _buf["AnimParam"];
			if (!_buf["Sort"].IsNumber)
			{
				throw new SerializationException();
			}
			Sort = _buf["Sort"];
			if (!_buf["Time"].IsNumber)
			{
				throw new SerializationException();
			}
			Time = _buf["Time"];
		}

		public static Expression DeserializeExpression(JSONNode _buf)
		{
			return new Expression(_buf);
		}

		public override int GetTypeId()
		{
			return 198012600;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[15]
			{
				"{ Id:", null, null, null, null, null, null, null, null, null,
				null, null, null, null, null
			};
			int id = Id;
			obj[1] = id.ToString();
			obj[2] = ",Name:";
			obj[3] = Name;
			obj[4] = ",Type:";
			id = Type;
			obj[5] = id.ToString();
			obj[6] = ",Icon:";
			obj[7] = Icon;
			obj[8] = ",AnimParam:";
			obj[9] = AnimParam;
			obj[10] = ",Sort:";
			id = Sort;
			obj[11] = id.ToString();
			obj[12] = ",Time:";
			float time = Time;
			obj[13] = time.ToString();
			obj[14] = ",}";
			return string.Concat(obj);
		}
	}
}
