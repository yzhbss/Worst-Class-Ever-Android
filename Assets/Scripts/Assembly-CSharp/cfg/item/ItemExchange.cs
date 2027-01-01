using Luban;

namespace cfg.item
{
	public sealed class ItemExchange : BeanBase
	{
		public readonly int Id;

		public readonly int Num;

		public const int __ID__ = 1814660465;

		public ItemExchange(JSONNode _buf)
		{
			if (!_buf["id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["id"];
			if (!_buf["num"].IsNumber)
			{
				throw new SerializationException();
			}
			Num = _buf["num"];
		}

		public static ItemExchange DeserializeItemExchange(JSONNode _buf)
		{
			return new ItemExchange(_buf);
		}

		public override int GetTypeId()
		{
			return 1814660465;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[5] { "{ id:", null, null, null, null };
			int id = Id;
			obj[1] = id.ToString();
			obj[2] = ",num:";
			id = Num;
			obj[3] = id.ToString();
			obj[4] = ",}";
			return string.Concat(obj);
		}
	}
}
