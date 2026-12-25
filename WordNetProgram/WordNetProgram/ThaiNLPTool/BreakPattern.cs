using System;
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
	public class BreakPattern
	{
		public const ushort CRC_INITIAL=(ushort )0xACAC;
		public string strFullPattern;
		public string[] strPattern_arr;
		public ushort usHash=0;
		/// <summary>
		/// BreakPattern - main overload, create from array of string
		/// </summary>
		/// <param name="strNewPattern_arr"></param>
		public BreakPattern(string[] strNewPattern_arr)
		{
			newFromArray(strNewPattern_arr);
			usHash = ComputeHash(strFullPattern);
		}
		/// <summary>
		/// BreakPattern - 2nd overload, create using delimiter string
		/// </summary>
		/// <param name="strCommaDelimitInput"></param>
		public BreakPattern(string strCommaDelimitInput)
		{
			string strWork=strCommaDelimitInput.Trim();
			if ( EnClass.isEnPhase(strWork) )
				strWork=strWork.ToUpper();
			string[] strNewPattern_arr=strCommaDelimitInput.Split(',');
			newFromArray(strNewPattern_arr);
			usHash = ComputeHash(strFullPattern);
		}
		/// <summary>
		/// newFrom Array - create new entry from the array of string
		/// </summary>
		/// <param name="strNewPattern_arr"></param>
		/// <returns>0 on success, otherwise -1</returns>
		private int newFromArray(string[] strNewPattern_arr)
		{
			int iCount = strNewPattern_arr.Length;
			if ( iCount<=0 )
				throw new ArgumentException("Empty new pattern array");
			strPattern_arr = new string[iCount];
			strFullPattern = "";
			int iIdx=0;
			foreach (string strSection in strNewPattern_arr)
			{
				/* skip empty syllable (e.g. from a trailing comma, "ร่าง," => "ร่าง",""), and
				   remove space around syllable, so syllables always join to strFullPattern */
				string strSyllable = ( strSection==null ) ? "" : strSection.Trim();
				if ( strSyllable.Length <= 0 )
/*			^<--*/	continue;
				strFullPattern += strSyllable;
				strPattern_arr[iIdx] = strSyllable;
				iIdx++;
			}
			if ( iIdx < iCount )
				Array.Resize(ref strPattern_arr, iIdx);
			return 0;
		}
		/// <summary>
		/// GetPatternString - create string for display only
		/// </summary>
		/// <param name="strSeperator"></param>
		/// <returns>upon success generate, the result string will be return, otherwise empty string</returns>
		public string GetPatternString(string strSeperator)
		{
			string strResult="";
			bool bFirst=true;
			foreach ( string strToken in strPattern_arr )
			{
				if ( ! bFirst )
					strResult += strSeperator;
				strResult += strToken;
				bFirst = false;
			}
			return strResult;
		}
		/// <summary>
		/// generate hash from strFullPattern
		/// </summary>
		public static ushort ComputeHash(string strSource)
		{
			ushort usCalHash=CRC_INITIAL;		/* initiial value, should not zero */
			foreach (char cCurr in strSource )
			{
				usCalHash = (ushort)((ushort )(usCalHash << 1) | (ushort )((usCalHash >> 15) & 0x01));	/* Rotate right 1 bit */
				usCalHash = (ushort )(usCalHash ^ (ushort )cCurr);
			}
			return usCalHash;
		}
		public void Clear()
		{
			if ( strPattern_arr.Length > 0 )
			{
				strFullPattern = null;
				Array.Clear(strPattern_arr, 0, strPattern_arr.Length);
			}
		}
		/// <summary>
		/// ToJson - convert BreakPattern to Json string
		/// </summary>
		/// <example>sample output
		///	   {
		///    "phase": "กนกทอง",
		///    "hash": 20627,
		///    "syllables": [
		///           {
		///               "syllable": "ก"
		///           },
		///           {
		///               "syllable": "นก"
		///           },
		///           {
		///               "syllable": "ทอง"
		///           }
		///	      ]
		///    }
		/// </example>
		/// <returns>json string on success, otherwise empty string</returns>
		public string ToJson()
		{
			if ( strFullPattern==null )
				return "";
			if ( strFullPattern.Trim()=="" )
				return "";
			string strResult="";
			strResult += JsonWriter.cLeftCurlyBrace;
			strResult += JsonWriter.coverPair("phase", JsonWriter.cDQoute) 
							+ JsonWriter.cColon 
							+ JsonWriter.coverPair(strFullPattern, JsonWriter.cDQoute) 
							+ JsonWriter.cComma + Environment.NewLine;
			strResult += JsonWriter.coverPair("hash", JsonWriter.cDQoute) 
							+ JsonWriter.cColon 
							+ usHash.ToString() 
							+ JsonWriter.cComma + Environment.NewLine;
			strResult += JsonWriter.coverPair("syllables", JsonWriter.cDQoute) 
							+ JsonWriter.cColon + JsonWriter.cLeftBracket + Environment.NewLine;
			bool bFirst=true;
			foreach ( string strSyllable in strPattern_arr)
			{
				if ( ! bFirst )
					strResult	+= JsonWriter.cComma + Environment.NewLine;

				strResult	+= JsonWriter.cLeftCurlyBrace 
							 + JsonWriter.coverPair("syllable", JsonWriter.cDQoute) 
							 + JsonWriter.cColon 
							 + JsonWriter.coverPair(strSyllable, JsonWriter.cDQoute) 
							 + JsonWriter.cRightCurlyBrace;
				bFirst = false;
			}
			strResult += Environment.NewLine
					   + JsonWriter.cRightBracket + Environment.NewLine
					   + JsonWriter.cRightCurlyBrace;
			return strResult;
		}
	}
}
