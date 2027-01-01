using System.Collections.Generic;
using cfg;

public class ExpressionDataManager : SingletonT<ExpressionDataManager>
{
	public enum EExpressionAnimType
	{
		DoubleHand = 1,
		SingleHand = 2,
		Pose = 3
	}

	private readonly List<Expression> mAllExpressions = new List<Expression>();

	public IReadOnlyList<Expression> AllExpressions => mAllExpressions;

	protected override void OnInit()
	{
		base.OnInit();
		InitData();
	}

	protected override void OnDestroy()
	{
		ClearData();
		base.OnDestroy();
	}

	private void InitData()
	{
		ClearData();
		if (Tables.TbExpression != null)
		{
			mAllExpressions.AddRange(Tables.TbExpression.DataList);
			mAllExpressions.Sort(CompareExpressions);
		}
	}

	private static int CompareExpressions(Expression left, Expression right)
	{
		int sort = left.Sort;
		int num = sort.CompareTo(right.Sort);
		if (num == 0)
		{
			sort = left.Id;
			return sort.CompareTo(right.Id);
		}
		return num;
	}

	private void ClearData()
	{
		mAllExpressions.Clear();
	}
}
