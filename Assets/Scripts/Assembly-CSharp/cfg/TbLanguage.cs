using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbLanguage
	{
		private readonly Dictionary<string, Language> _dataMap;

		private readonly List<Language> _dataList;

		public Dictionary<string, Language> DataMap => _dataMap;

		public List<Language> DataList => _dataList;

		public Language this[string key] => _dataMap[key];

		public TbLanguage(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<string, Language>(count);
			_dataList = new List<Language>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Language language = Language.DeserializeLanguage(child);
				_dataList.Add(language);
				_dataMap.Add(language.Id, language);
			}
		}

		public Language GetOrDefault(string key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Language Get(string key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Language data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
