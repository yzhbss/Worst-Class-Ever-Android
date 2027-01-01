using Luban;

namespace cfg.test
{
	public sealed class TestExcelBean2 : BeanBase
	{
		public readonly int Y1;

		public readonly string Y2;

		public readonly float Y3;

		public const int __ID__ = -1738345159;

		public TestExcelBean2(JSONNode _buf)
		{
			if (!_buf["y1"].IsNumber)
			{
				throw new SerializationException();
			}
			Y1 = _buf["y1"];
			if (!_buf["y2"].IsString)
			{
				throw new SerializationException();
			}
			Y2 = _buf["y2"];
			if (!_buf["y3"].IsNumber)
			{
				throw new SerializationException();
			}
			Y3 = _buf["y3"];
		}

		public static TestExcelBean2 DeserializeTestExcelBean2(JSONNode _buf)
		{
			return new TestExcelBean2(_buf);
		}

		public override int GetTypeId()
		{
			return -1738345159;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[7] { "{ y1:", null, null, null, null, null, null };
			int y = Y1;
			obj[1] = y.ToString();
			obj[2] = ",y2:";
			obj[3] = Y2;
			obj[4] = ",y3:";
			float y2 = Y3;
			obj[5] = y2.ToString();
			obj[6] = ",}";
			return string.Concat(obj);
		}
	}
}
