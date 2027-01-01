using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbQuestion
	{
		private readonly Dictionary<int, Question> _dataMap;

		private readonly List<Question> _dataList;

		public Dictionary<int, Question> DataMap => _dataMap;

		public List<Question> DataList => _dataList;

		public Question this[int key] => _dataMap[key];

		public TbQuestion(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, Question>(count);
			_dataList = new List<Question>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Question question = Question.DeserializeQuestion(child);
				_dataList.Add(question);
				_dataMap.Add(question.Id, question);
			}
		}

		public Question GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Question Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Question data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
