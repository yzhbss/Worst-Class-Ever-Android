using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbExpression
	{
		private readonly Dictionary<int, Expression> _dataMap;

		private readonly List<Expression> _dataList;

		public Dictionary<int, Expression> DataMap => _dataMap;

		public List<Expression> DataList => _dataList;

		public Expression this[int key] => _dataMap[key];

		public TbExpression(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, Expression>(count);
			_dataList = new List<Expression>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Expression expression = Expression.DeserializeExpression(child);
				_dataList.Add(expression);
				_dataMap.Add(expression.Id, expression);
			}
		}

		public Expression GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Expression Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Expression data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
