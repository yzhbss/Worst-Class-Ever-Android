using Luban;

namespace cfg
{
	public sealed class Language : BeanBase
	{
		public readonly string Id;

		public readonly string Chinese;

		public readonly string English;

		public readonly string Japanese;

		public readonly string Korean;

		public readonly string French;

		public readonly string German;

		public readonly string Russian;

		public readonly string Tchinese;

		public readonly string ChineseSprite;

		public readonly string EnglishSprite;

		public readonly string JapaneseSprite;

		public readonly string KoreanSprite;

		public readonly string FrenchSprite;

		public readonly string GermanSprite;

		public readonly string RussianSprite;

		public readonly string TchineseSprite;

		public readonly string Vietnamese;

		public readonly string Indonesian;

		public readonly string Thai;

		public readonly string Malay;

		public readonly string Filipino;

		public readonly string Hindi;

		public readonly string SpanishSpain;

		public readonly string PortugueseBrazil;

		public readonly string Polish;

		public readonly string Italian;

		public readonly string SpanishLatinAmerica;

		public readonly string Ukrainian;

		public const int __ID__ = -1548945544;

		public Language(JSONNode _buf)
		{
			if (!_buf["id"].IsString)
			{
				throw new SerializationException();
			}
			Id = _buf["id"];
			if (!_buf["chinese"].IsString)
			{
				throw new SerializationException();
			}
			Chinese = _buf["chinese"];
			if (!_buf["English"].IsString)
			{
				throw new SerializationException();
			}
			English = _buf["English"];
			if (!_buf["Japanese"].IsString)
			{
				throw new SerializationException();
			}
			Japanese = _buf["Japanese"];
			if (!_buf["Korean"].IsString)
			{
				throw new SerializationException();
			}
			Korean = _buf["Korean"];
			if (!_buf["French"].IsString)
			{
				throw new SerializationException();
			}
			French = _buf["French"];
			if (!_buf["German"].IsString)
			{
				throw new SerializationException();
			}
			German = _buf["German"];
			if (!_buf["Russian"].IsString)
			{
				throw new SerializationException();
			}
			Russian = _buf["Russian"];
			if (!_buf["Tchinese"].IsString)
			{
				throw new SerializationException();
			}
			Tchinese = _buf["Tchinese"];
			if (!_buf["chinese_sprite"].IsString)
			{
				throw new SerializationException();
			}
			ChineseSprite = _buf["chinese_sprite"];
			if (!_buf["English_sprite"].IsString)
			{
				throw new SerializationException();
			}
			EnglishSprite = _buf["English_sprite"];
			if (!_buf["Japanese_sprite"].IsString)
			{
				throw new SerializationException();
			}
			JapaneseSprite = _buf["Japanese_sprite"];
			if (!_buf["Korean_sprite"].IsString)
			{
				throw new SerializationException();
			}
			KoreanSprite = _buf["Korean_sprite"];
			if (!_buf["French_sprite"].IsString)
			{
				throw new SerializationException();
			}
			FrenchSprite = _buf["French_sprite"];
			if (!_buf["German_sprite"].IsString)
			{
				throw new SerializationException();
			}
			GermanSprite = _buf["German_sprite"];
			if (!_buf["Russian_sprite"].IsString)
			{
				throw new SerializationException();
			}
			RussianSprite = _buf["Russian_sprite"];
			if (!_buf["Tchinese_sprite"].IsString)
			{
				throw new SerializationException();
			}
			TchineseSprite = _buf["Tchinese_sprite"];
			if (!_buf["Vietnamese"].IsString)
			{
				throw new SerializationException();
			}
			Vietnamese = _buf["Vietnamese"];
			if (!_buf["Indonesian"].IsString)
			{
				throw new SerializationException();
			}
			Indonesian = _buf["Indonesian"];
			if (!_buf["Thai"].IsString)
			{
				throw new SerializationException();
			}
			Thai = _buf["Thai"];
			if (!_buf["Malay"].IsString)
			{
				throw new SerializationException();
			}
			Malay = _buf["Malay"];
			if (!_buf["Filipino"].IsString)
			{
				throw new SerializationException();
			}
			Filipino = _buf["Filipino"];
			if (!_buf["Hindi"].IsString)
			{
				throw new SerializationException();
			}
			Hindi = _buf["Hindi"];
			if (!_buf["SpanishSpain"].IsString)
			{
				throw new SerializationException();
			}
			SpanishSpain = _buf["SpanishSpain"];
			if (!_buf["PortugueseBrazil"].IsString)
			{
				throw new SerializationException();
			}
			PortugueseBrazil = _buf["PortugueseBrazil"];
			if (!_buf["Polish"].IsString)
			{
				throw new SerializationException();
			}
			Polish = _buf["Polish"];
			if (!_buf["Italian"].IsString)
			{
				throw new SerializationException();
			}
			Italian = _buf["Italian"];
			if (!_buf["SpanishLatinAmerica"].IsString)
			{
				throw new SerializationException();
			}
			SpanishLatinAmerica = _buf["SpanishLatinAmerica"];
			if (!_buf["Ukrainian"].IsString)
			{
				throw new SerializationException();
			}
			Ukrainian = _buf["Ukrainian"];
		}

		public static Language DeserializeLanguage(JSONNode _buf)
		{
			return new Language(_buf);
		}

		public override int GetTypeId()
		{
			return -1548945544;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			return "{ id:" + Id + ",chinese:" + Chinese + ",English:" + English + ",Japanese:" + Japanese + ",Korean:" + Korean + ",French:" + French + ",German:" + German + ",Russian:" + Russian + ",Tchinese:" + Tchinese + ",chineseSprite:" + ChineseSprite + ",EnglishSprite:" + EnglishSprite + ",JapaneseSprite:" + JapaneseSprite + ",KoreanSprite:" + KoreanSprite + ",FrenchSprite:" + FrenchSprite + ",GermanSprite:" + GermanSprite + ",RussianSprite:" + RussianSprite + ",TchineseSprite:" + TchineseSprite + ",Vietnamese:" + Vietnamese + ",Indonesian:" + Indonesian + ",Thai:" + Thai + ",Malay:" + Malay + ",Filipino:" + Filipino + ",Hindi:" + Hindi + ",SpanishSpain:" + SpanishSpain + ",PortugueseBrazil:" + PortugueseBrazil + ",Polish:" + Polish + ",Italian:" + Italian + ",SpanishLatinAmerica:" + SpanishLatinAmerica + ",Ukrainian:" + Ukrainian + ",}";
		}
	}
}
