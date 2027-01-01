using System;

namespace cfg
{
	public class Tables
	{
		public static TbGameSetting TbGameSetting;

		public static TbStudentNumBalance TbStudentNumBalance;

		public static TbLevelBalance TbLevelBalance;

		public static TbExpression TbExpression;

		public static TbFx TbFx;

		public static TbItem TbItem;

		public static TbLanguage TbLanguage;

		public static TbQuestion TbQuestion;

		public static TbRandomPool TbRandomPool;

		public static TbScene TbScene;

		public static TbUnit TbUnit;

		public Tables(Func<string, JSONNode> loader)
		{
			TbGameSetting = new TbGameSetting(loader("tbgamesetting"));
			TbStudentNumBalance = new TbStudentNumBalance(loader("tbstudentnumbalance"));
			TbLevelBalance = new TbLevelBalance(loader("tblevelbalance"));
			TbExpression = new TbExpression(loader("tbexpression"));
			TbFx = new TbFx(loader("tbfx"));
			TbItem = new TbItem(loader("tbitem"));
			TbLanguage = new TbLanguage(loader("tblanguage"));
			TbQuestion = new TbQuestion(loader("tbquestion"));
			TbRandomPool = new TbRandomPool(loader("tbrandompool"));
			TbScene = new TbScene(loader("tbscene"));
			TbUnit = new TbUnit(loader("tbunit"));
			ResolveRef();
		}

		private void ResolveRef()
		{
			TbGameSetting.ResolveRef(this);
			TbStudentNumBalance.ResolveRef(this);
			TbLevelBalance.ResolveRef(this);
			TbExpression.ResolveRef(this);
			TbFx.ResolveRef(this);
			TbItem.ResolveRef(this);
			TbLanguage.ResolveRef(this);
			TbQuestion.ResolveRef(this);
			TbRandomPool.ResolveRef(this);
			TbScene.ResolveRef(this);
			TbUnit.ResolveRef(this);
		}
	}
}
