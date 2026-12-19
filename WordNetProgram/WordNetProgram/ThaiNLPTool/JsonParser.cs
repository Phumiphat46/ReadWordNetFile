using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;

namespace ThaiNLPTool
{
    [SupportedOSPlatform("windows")]
	public class JsonParser
	{
		/// <summary>
		/// get token pair of integer value, also validate with the expect name
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="strExpectName"></param>
		/// <param name="iResult"></param>
		/// <returns>Upon success read, the DateTime data will be return, Otherwise DateTime.MinValue</returns>
		public static bool GetPairInteger
									(	ref JsonTextReader jreader, 
										string strExpectName, 
										ref int iResult
									)
		{
			/*
			 * First token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
			if ( jreader.Value == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.PropertyName )
				return false; /* here we expect Property name*/
			if ( string.Compare(jreader.Value.ToString(), strExpectName) != 0 )
				return false; /* here we expect name in strExpectName '*/
			/*
			 * 2nd token
			 */
			Nullable<int> i32Result=jreader.ReadAsInt32();
			if ( i32Result == null )
				return false;	/* unexpect end*/
			if (  jreader.Value == null )
				return false;	/* unexpect end*/
			if ( jreader.TokenType != JsonToken.Integer )
				return false; /* here we expect int value */
			iResult = (int )i32Result;
			return true;
		}
		/// <summary>
		/// get token pair of integer value, also validate with the expect name
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="strExpectName"></param>
		/// <param name="iResult"></param>
		/// <returns>Upon success read, the DateTime data will be return, Otherwise DateTime.MinValue</returns>
		public static bool GetPairFloat
									(	ref JsonTextReader jreader, 
										string strExpectName, 
										ref float fResult
									)
		{
			/*
			 * First token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
			if ( jreader.Value == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.PropertyName )
				return false; /* here we expect Property name*/
			if ( string.Compare(jreader.Value.ToString(), strExpectName) != 0 )
				return false; /* here we expect name in strExpectName '*/
			/*
			 * 2nd token
			 */
			Nullable<double> dResult=jreader.ReadAsDouble();
			if ( dResult == null )
				return false;	/* unexpect end*/
			if (  jreader.Value == null )
				return false;	/* unexpect end*/
			if ( jreader.TokenType != JsonToken.Float )
				return false; /* here we expect int value */
			fResult = (float )dResult;
			return true;
		}
		/// <summary>
		/// parse an Object
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="jsonExpectToken"></param>
		/// <returns></returns>
		public static int GetObject(ref JsonTextReader jreader, JsonToken jsonExpectToken)
		{
			/*
			 * get token
			 */
			if ( ! jreader.Read() )
				return -1;	/* unexpect end*/
			if ( jreader.TokenType != jsonExpectToken )
				return -1; /* here we expect Start Object { */
			return 0;
		}
		/// <summary>
		/// get dateTime pair
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="strExpectName"></param>
		/// <returns>Upon success read, the DateTime data will be return, Otherwise DateTime.MinValue</returns>
		public static bool GetPairDateTime
								(	ref JsonTextReader jreader, 
									string strExpectName,
									ref DateTime dtResult
								)
		{
			/*
			 * First token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
			if ( jreader.Value == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.PropertyName )
				return false; /* here we expect Property name*/
			if ( string.Compare(jreader.Value.ToString(), strExpectName) != 0 )
				return false; /* here we expect name in strExpectName '*/
			/*
			 * 2nd token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
			if (  jreader.Value == null )
				return false;	/* unexpect end*/
			if ( jreader.TokenType != JsonToken.Date )
				return false; /* here we expect int value */
			dtResult =  (DateTime )jreader.Value;
			return true;
		}
		/// <summary>
		/// get string of token pair, validate with the expect name
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="strExpectName">expect name, not allow null</param>
		/// <param name="strValue">The Read value</param>
		/// <returns>Upon success read, the string data will be return, Otherwise empty string</returns>
		public static bool GetPairString
									(	ref JsonTextReader	jreader, 
										string				strExpectName,
										ref string			strValue
									)
		{
			/*
			 * First token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
			if ( jreader.Value == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.PropertyName )
				return false; /* here we expect Property name*/
			if ( string.Compare(jreader.Value.ToString(), strExpectName) != 0 )
				return false; /* here we expect name in strExpectName '*/
			/*
			 * 2nd token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
			object oValue = jreader.Value;
			if ( oValue == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.String )
				return false; /* here we expect string value */
			if ( oValue.ToString() != null )
			{
#pragma warning disable CS8601 // Possible null reference assignment.
				strValue = oValue.ToString();
#pragma warning restore CS8601 // Possible null reference assignment.
			}
			else
				strValue = "";
			return true;
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="strExpectName">allow nul</param>
		/// <param name="strName">the read Name</param>
		/// <param name="strResult">the read Value</param>
		/// <returns>Upon success read, the string data will be return, Otherwise empty string</returns>
		public static bool GetPairString
									(	ref JsonTextReader	jreader, 
										string				strExpectName,
										ref string			strName,
										ref string			strValue
									)
		{
			/*
			 * First token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
#pragma warning disable CS8600 // Converting null literall or possible null value to non-nullable type
			object oName = jreader.Value;
#pragma warning restore CS8600 
			if ( oName == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.PropertyName )
				return false; /* here we expect Property name*/
			if ( oName.ToString() != null )
			{
#pragma warning disable CS8601 // Possible null reference assignment.
				strName = oName.ToString();
#pragma warning restore CS8601
			}
			else
				strName = "";
			/*
			 * if strExpectName is null, skip the comparison 
			 */
			if ( ! string.IsNullOrEmpty(strExpectName) ) 
			{
				if ( string.Compare(strName, strExpectName) != 0 )
					return false; /* here we expect name in strExpectName '*/
			}
			/*
			 * 2nd token
			 */
			if ( ! jreader.Read() )
				return false;	/* unexpect end*/
#pragma warning disable CS8600 // Converting null literall or possible null value to non-nullable type
			object oValue = jreader.Value;
#pragma warning restore CS8600 
			if ( oValue == null )
				return false;	/* unexec null token */
			if ( jreader.TokenType != JsonToken.String )
				return false; /* here we expect string value */
			if ( oValue.ToString() != null )
			{
#pragma warning disable CS8601 // Possible null reference assignment.
				strValue = oValue.ToString();
#pragma warning restore CS8601 
			}
			else
				strValue = "";
			return true;
		}

	}
}
