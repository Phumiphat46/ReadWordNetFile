using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;
/// <permission cref="https://wwww.cdti.ac.th">Chitralada Technology Institute
/// The person who associated a work with this deed has dedicated the work to the public
/// domain by waiving all of his or her rights to the work worldwide under copyright law,
/// including all related and neighboring rights, to the extent allowed by law.
/// You can copy, modify, distribute and perform the work, even for commercial purposes.
/// </permission>
/// <remarks>
/// 1 2025-05-01 Sarayut Chaisuriya Create on c#
/// </remarks>
/// 

namespace ThaiNLPTool
{
    [SupportedOSPlatform("windows")]
	public class JsonWriter
	{
		public const char cComma=',';
		public const char cColon=':';
		public const char cDQoute='"';
		public const char cLeftBracket='[';
		public const char cRightBracket=']';
		public const char cLeftCurlyBrace='{';
		public const char cRightCurlyBrace='}';

		public const string strDQoute="\"";
		public const string strColon=":";
		public const string strComma=",";
		public const string strLeftBracket="[";
		public const string strRightBracket="]";
		public const string strLeftCurlyBrace="{";
		public const string strRightCurlyBrace="}";
		/// <summary>
		/// create cover pair in json style
		/// </summary>
		/// <param name="strSource"></param>
		/// <param name="cCover"></param>
		/// <returns></returns>
		public static string coverPair(string strSource, char cCover)
		{
			return cCover.ToString() + strSource + cCover.ToString();
		}
		public static string coverPair(string strSource, string strCover)
		{
			return strCover + strSource + strCover;
		}
		/// <summary>
		/// create pair of string token in json format
		///		sample outputs
		///			"city": "Bangkok"
		///			"name": ""
		/// </summary>
		/// <param name="strName">name token, not allow null or empty</param>
		/// <param name="strValue">allow empty</param>
		/// <returns>upon success, string result will be returned, otherwise empty string will be returned</returns>
		public static string pairString(string strName, string strValue)
		{
			string strResult = "";
			if ( string.IsNullOrEmpty(strName) )
				return "";

			strResult	+= strDQoute + strName + strDQoute
						+  strColon;
			if ( string.IsNullOrEmpty(strValue) )
				strResult += strDQoute + strDQoute;		// "" for empty string value
			else
				strResult += strDQoute + strValue.Replace("\"", "\\\"") + strDQoute;

			return strResult;
		}
		/// <summary>
		/// create pair of Integer token in json format
		///		sample outputs
		///			"age": 50
		/// </summary>
		/// <param name="strName">name token, not allow null or empty</param>
		/// <param name="iValue"></param>
		/// <returns>upon success, string result will be returned, otherwise empty string will be returned</returns>
		public static string pairInt(string strName, int iValue)
		{
			string strResult = "";
			if ( string.IsNullOrEmpty(strName) )
				return "";

			strResult	+= strDQoute + strName + strDQoute
						+  strColon;
			strResult += iValue.ToString();

			return strResult;
		}
	}
}
