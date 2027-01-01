using System;
using System.Text.RegularExpressions;

public sealed class EdgegapApiException : Exception
{
	public string Code { get; }

	public long StatusCode { get; }

	public override string Message => "Edgegap: " + Code;

	public EdgegapApiException(string code, long statusCode)
	{
		Code = (IsValidCode(code) ? code : "UNKNOWN_ERROR");
		StatusCode = statusCode;
	}

	internal static bool IsValidCode(string code)
	{
		if (!string.IsNullOrEmpty(code) && code.Length <= 64)
		{
			return Regex.IsMatch(code, "\\A[A-Z][A-Z0-9_]*\\z");
		}
		return false;
	}
}
