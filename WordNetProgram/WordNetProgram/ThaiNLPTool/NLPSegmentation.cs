using System;
using System.Collections.Generic;
using System.Linq;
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
	public class NLPSegmentation
	{
		private string strSource=null;
		public char[] cPhaseLevelDelimiter_arr = { ' ', '\n', '\r', '\t' };
		public const int MAX_SEGMENT_PER_PHASE=10000;
		public const int MAX_CHARACTER_PER_SYLLABLE=20000;
		public const int MAX_CHARACTER_IN_SOURCE_TEXT=1000*1000;

		/// <summary>
		/// dummy string[], List<NLPSegmentationToken> and Dictionary<string,string> object to use with SplitToPhase()
		/// </summary>
		private	string[] strDummy_arr={ };
		private	Dictionary<string,NLPSegmentationToken> dictDummy=null;
		private	List<NLPSegmentationToken> listDummy=null;
		private SegmentationTrainSet stsDummmy=null;
		public NLPSegmentation(string strInput)
		{
			strSource = strInput.Trim();
			if ( string.IsNullOrEmpty(strSource) )
				 throw new ArgumentException("Nil or empty input");
		}
		/// <summary>
		/// Delimeter check
		/// </summary>
		/// <param name="c"></param>
		/// <returns>true if the given c is delimeter, otherwise false</returns>
		private bool isDelimeters(char c)
		{
			return cPhaseLevelDelimiter_arr.Contains(c);
		}
		/// <summary>
		/// set Delimeter char set for Phase level sgementation, default is { ' ', '\n', '\r', '\t' } 
		/// </summary>
		/// <param name="cDelimiter_arr"></param>
		/// <returns>Upon success, 0 will be returned, otherwise -1</returns>
		public int setPhaseLevelDelimiters(char[] cDelimiters_arr)
		{
			if (	( cDelimiters_arr == null )
				||	( cDelimiters_arr.Length <= 0 )
				)
				throw new ArgumentException("Nil or empty delimiter not allowed");
			cPhaseLevelDelimiter_arr = cDelimiters_arr;
			return 0;
		}
		/// <summary>
		/// Perform phase level segmentation using typical string.split()
		/// </summary>
		/// <param name="DotNetStringSplit"></param>
		/// <returns>Upon success, array of result phase(string) will be returned, otherwise null</returns>
		public string[] SplitToPhase_StringSplit()
		{
			string[] strPhases_arr = strSource.Split(cPhaseLevelDelimiter_arr, StringSplitOptions.RemoveEmptyEntries);
			if ( strPhases_arr.Length < 1 )
				return null;
			else
				return strPhases_arr;
		}
		/// <summary>
		/// core NLP split to phase function
		/// </summary>
		/// <param name="iType"></param>
		/// <param name="strPhasesResult_arr"></param>
		/// <param name="dictResult"></param>
		/// <param name="listResult"></param>
		/// <returns>0 success, -1 error, +1 result area is fulled(output(s) are trucated)</returns>
		public int SplitToPhase
					(	int iType,	/* result type, 0=string[] result, 1=use Dictionary Result, 2=List result*/
						ref string[] strPhasesResult_arr, 
						ref Dictionary<string, NLPSegmentationToken> dictResult,
						ref List<NLPSegmentationToken> listResult
					)
		{
			List<string> lstTemp = null;
			if ( iType==0 )	/* string array result */
			{
				if ( strPhasesResult_arr == null )
					throw new ArgumentException("SplitToPhase - Nil result string array");
				if ( strPhasesResult_arr.Length > 0 )	/* auto clear output array */
					Array.Clear(strPhasesResult_arr, 0, strPhasesResult_arr.Length);
				lstTemp = new List<string>();
			}
			else if ( iType==1 )
			{
				if ( dictResult == null )
					throw new ArgumentException("SplitToPhase - Nil result dictionary");
				dictResult.Clear();
			}
			else if ( iType==2 )
			{
				if ( listResult == null )
					throw new ArgumentException("SplitToPhase - Nil result list");
				listResult.Clear();
			}
			int iCharIdx=0;
			int iPhaseIdx=0;
			string strCurrPhase="";
			int iCurrMode=0;	/* 0=unknown&space, 1=thai, 2=en, 3=others */
			int iPrevMode=0;
			char cPrev='\0';
			int iBegPos=0;
			string strBreakDescription;
			foreach ( char cCurr in strSource )
			{	/*
			 	 * set up iCurrMode
			 	 */
				strBreakDescription = "";
				bool bBreak=false;
				if (	isDelimeters(cCurr) )
				{
					if ( ! isDelimeters(cPrev) )
					{
						strBreakDescription = "SplitToPhase - found delimeter(such as white space characters)";
						bBreak = true;
					}
					iCurrMode = 0;	/* unknown/space */
				}
				else 
				{
					if ( ThaiClass.IsThaiCharacter(cCurr) )
					{
						if (	ThaiClass.IsDigit(cCurr) 
							||	ThaiClass.IsSymbol(cCurr) 
						   )
							iCurrMode = 3;	/* others */
  						else
							iCurrMode = 1;	/* Thai */
					}
					else if ( EnClass.isEnCharacter(cCurr) )
					{
						if (	char.IsUpper(cCurr) 
							||	char.IsLower(cCurr) 
							)
							iCurrMode = 2;	/* EN */
						else
							iCurrMode = 3;	/* others */
					}
					else
					{
						iCurrMode = 3;	/* others */
					}
					if (	( iCurrMode != iPrevMode )
						&&	( iPrevMode != 0 )
					   )
					{
						bBreak = true;
						strBreakDescription = "SplitToPhase - change character type or change language or change code page";
					}
				}
				
				if ( bBreak )
				{	/* language change, add next phase */
					addResultPhase	(	strCurrPhase, 
										ref strPhasesResult_arr, 
										ref dictResult, 
										ref listResult, 
										ref iPhaseIdx,
										iBegPos
									);
					strCurrPhase = "";
					if ( ! isDelimeters(cCurr) )
						strCurrPhase += cCurr;
					iBegPos = iCharIdx+1;
				}
				else
				{
					if ( ! isDelimeters(cCurr) )
						strCurrPhase += cCurr;
				}
				/*
				 * loop tail
				 */
				iPrevMode = iCurrMode;
				cPrev = cCurr;
				iCharIdx++;
			}
			if ( strCurrPhase.Length > 0 )	/* empty output, something wrong */
			{
				strBreakDescription = "ถึงจุดสิ้นสุดของข้อความ(eoi)";
				addResultPhase	(	strCurrPhase, 
									ref strPhasesResult_arr, 
									ref dictResult, 
									ref listResult, 
									ref iPhaseIdx,
									iBegPos
								);
			}
			if ( iType==0 )
			{	/* create result array from lstTemp */
				strPhasesResult_arr = new string[lstTemp.Count];
				lstTemp.CopyTo(strPhasesResult_arr);
				lstTemp.Clear();
			}
			return 0;
			/*
			 add current phase string to result set
			 */
			void addResultPhase
							(	string strPhase,
								ref string[] strOut_arr, 
								ref Dictionary<string, NLPSegmentationToken> dictOut,
								ref List<NLPSegmentationToken> listOut,
								ref int iOutIdx,
								int iBegPositon
						   )
			{
				if ( iType == 0 )	/* result type: 0=string[] result*/
				{
					lstTemp.Add(strPhase);
					iOutIdx++;
				}
				else if ( iType==1 )	/* result type: 1=use Dictionary Result */
				{
					if (  dictOut.ContainsKey(strPhase) )	/* is Exist */
					{	/* exist, increment counter */
						dictOut[strPhase].incrementCounter();
					}
					else
					{	/* not exist, add new token */
						NLPSegmentationToken token = new NLPSegmentationToken
															(	strPhase,					// phase
																"พบช่องว่าง(white space)",		// description
																"SPACE01" ,					// break code
																iBegPositon,				// position
																1							// counter
															);
						dictOut.Add(strPhase, token);
						iOutIdx++;
					}
				}
				else if ( iType==2 )	/* result type: 2=List result */
				{
					NLPSegmentationToken token = new NLPSegmentationToken
															(	strPhase,				// phase
																strBreakDescription,	// description
																"SPACE01",				// break code
																iBegPositon,			// position
																1						// counter
															);
					listOut.Add(token);
					iOutIdx++;
				}
				else
					throw new ArgumentException("NLPSplitToPhase-Invalid output type");
				return;
			}
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split. Output is Dictionary.Not allow dupplicate word/syllable output
		/// </summary>
		/// <returns>Uppon success split, Dictionary object (contain result word/syllables list) is returned, otherwise null</returns>
		public Dictionary<string,NLPSegmentationToken> SplitToPhase_Dictionary()
		{
			Dictionary<string,NLPSegmentationToken> dictResult = new Dictionary<string,NLPSegmentationToken>();
			SplitToPhase(1 /*dictionary*/, ref strDummy_arr, ref dictResult, ref listDummy);
			if ( dictResult==null )
				throw new ApplicationException("null result Dictionary, something wrong");
			if ( dictResult.Count<=0 )
				throw new ApplicationException("empty result dictionary, something wrong");
			return dictResult;
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split. Output is List, so allow dupplicate word/syllable in output
		/// </summary>
		/// <returns>Uppon success split, List object (contain result word/syllables list) is returned, otherwise null</returns>
		public List<NLPSegmentationToken> SplitToPhase_List()
		{
			List<NLPSegmentationToken> listResult = new List<NLPSegmentationToken>();
			SplitToPhase(2 /*list*/, ref strDummy_arr, ref dictDummy, ref listResult);
			if ( listResult==null )
				throw new ApplicationException("null result List, something wrong");
			if ( listResult.Count <= 0 )
				throw new ApplicationException("empty result list, something wrong");
			return listResult;
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split
		/// </summary>
		/// <returns>Uppon success split, array of string object (contain result word/syllables list) is returned, otherwise null</returns>
		public string[] SplitToPhase_StringArr()
		{
			string[] strResult_arr = {  };
			SplitToPhase(0 /*arry of string*/, ref strResult_arr, ref dictDummy, ref listDummy);
			if ( strResult_arr==null )
				throw new ApplicationException("null result array, something wrong");
			if ( strResult_arr.Length <= 0 )
				throw new ApplicationException("empty result array, something wrong");
			return strResult_arr;
		}
		/// <summary>
		/// ตัดคำ โดยดำเนินการสร้าง ชุดของ คำ/วลีไทย จาก  วลีที่กำหนดให้ 
		/// </summary>
		/// <param name="iType">result type, 0=string[] result, 1=use Dictionary Result, 2=List result</param>
		/// <param name="strPhasesResult_arr">if Type==0, this array must empty, but not nil</param>
		/// <param name="dictResult">if iType==1, this dict should be empty, but not nil</param>
		/// <param name="listResult">if iType==2, this list should be empty, but not nil</param>
		/// <param name="stsDB">Break pattern database</param>
		/// <returns>success 0, failed -1</returns>
		public int SplitToSyllable
					(	int iType,
						ref string[] strPhasesResult_arr, 
						ref Dictionary<string, NLPSegmentationToken> dictResult,
						ref List<NLPSegmentationToken> listResult,
						ref SegmentationTrainSet stsDB
					)
		{
			List<string> lstTemp=null;
			/*
			Validation
			*/
			if ( iType==0 )	/* string array result */
			{
				if ( strPhasesResult_arr == null )
					throw new ArgumentNullException("NLPSplitToSyllable - Nil result string array");
				if ( strPhasesResult_arr.Length>0 )
					Array.Clear(strPhasesResult_arr, 0, strPhasesResult_arr.Length);
				lstTemp = new List<string>();
			}
			else if ( iType==1 )
			{
				if ( dictResult == null )
					throw new ArgumentNullException("NLPSplitToSyllable - Nil result dictionary");
				if ( dictResult.Count>0 )
					dictResult.Clear();
			}
			else if ( iType==2 )
			{
				if ( listResult == null )
					throw new ArgumentNullException("NLPSplitToSyllable - Nil result list");
				if ( listResult.Count>0 )
					listResult.Clear();
			}
			/*
			Perform Phase Level Segmentation, using List 
			*/
			List<NLPSegmentationToken> lstPhases = new List<NLPSegmentationToken>();
			SplitToPhase(2 /*list*/, ref strDummy_arr, ref dictDummy, ref lstPhases);
			/*
			 break preparation
			 */
			CharType[] ctPhase_arr=null;
			ThaiSyllableBreak thbk = new ThaiSyllableBreak();
			int iSyllableIdx = 0;
			/*
			Loop: for each phases
			 */
			foreach ( NLPSegmentationToken nlpPhase in lstPhases)
			{
				int iPhaseBegPosition=nlpPhase.getPosition();
				string strPhase = nlpPhase.getPhase();
				if ( ! ThaiClass.IsThaiPhase(strPhase) )
				{
					addResultSyllable
							(	strPhase, 
								"ต้องเป็นภาษาไทยทั้งวลี-หากไม่ใช่วลีภาษาไทยจะไม่ตัดคำ/พยางค์", 
								ref strPhasesResult_arr, 
								ref dictResult, 
								ref listResult, 
								ref iSyllableIdx,
								iPhaseBegPosition
							);
/*			^<--*/	continue;
				}
				int iLen = strPhase.Length;
				if ( iLen >= MAX_CHARACTER_PER_SYLLABLE )
					throw new ArgumentOutOfRangeException("NLPSplitToSyllable - Size of the input phase(string) larger than limit");
				if ( iLen <= 0 )
					throw new ArgumentOutOfRangeException("NLPSplitToSyllable - Size of the input phase(string) is 0");
	            ctPhase_arr = new CharType[iLen];
				/* preparation: CharType array */
				int iCharIdx = 0;
				foreach (char cCurr in strPhase)
				{
					ctPhase_arr[iCharIdx]=new CharType();
					ctPhase_arr[iCharIdx].SetAll(cCurr);
					iCharIdx++;
				}
				/*
				 Main loop - for each character in the phase
				 */
				int iPreBreak = -1;
				string strTempPhase = "";
				int iBegPos=0;
				for ( iCharIdx=0; iCharIdx<iLen; iCharIdx++ )
				{
					char cCurr = strPhase[iCharIdx];
					if ( thbk.isProbablyBreak(ref strPhase, ref ctPhase_arr, iCharIdx, iLen, iPreBreak) )
					{	/* found break position */
						if ( addFromPattern
									(	ref stsDB,
										strTempPhase+cCurr,
										ref strPhasesResult_arr, 
										ref dictResult, 
										ref listResult, 
										ref iSyllableIdx,
										iPhaseBegPosition+iBegPos
									) != 0 )
						{	/*** add to Syllables output ***/
							addResultSyllable
									(	strTempPhase+cCurr,
										thbk.strResultMessage, 
										ref strPhasesResult_arr, 
										ref dictResult, 
										ref listResult, 
										ref iSyllableIdx,
										iPhaseBegPosition+iBegPos
									);
						}
						iBegPos = iCharIdx+1;
						iPreBreak = iCharIdx;
						strTempPhase = "";
					}
					else
					{	/* not break position */
						strTempPhase += cCurr;
					}
				}
				if ( ! string.IsNullOrEmpty(strTempPhase) )
				{	/* last syllable in the phase not empty */
						if ( addFromPattern
									(	ref stsDB,
										strPhase,
										ref strPhasesResult_arr, 
										ref dictResult, 
										ref listResult, 
										ref iSyllableIdx,
										iPhaseBegPosition+iBegPos
									) != 0 )
						{	/*** add to Syllables output ***/
							addResultSyllable
									(	strPhase,
										"อักขระสุดท้ายของวลี", 
										ref strPhasesResult_arr, 
										ref dictResult, 
										ref listResult, 
										ref iSyllableIdx,
										iPhaseBegPosition+iBegPos
									);
						}
				}
				/*
				 outer loop - Loop tail for each phase
				 */
				Array.Clear(ctPhase_arr,0,ctPhase_arr.Length);
			}
			if ( iType==0 )
			{	/* create result array from lstTemp */
				strPhasesResult_arr = new string[lstTemp.Count];
				lstTemp.CopyTo(strPhasesResult_arr);
				//int iIdx=0;
				//foreach (string strSyllable in lstTemp )
				//{
				//	strPhasesResult_arr[iIdx++] = strSyllable;
				//}
				lstTemp.Clear();
			}
			lstPhases.Clear();
			/*
			success end
			*/
			return 0;
			/*
			 Return: 0=found and add syllables, +1 not found(not add)
			 */
			int addFromPattern
						(	
							ref SegmentationTrainSet stsToCheck,
							string strSearchPhase,
							ref string[] strOut_arr, 
							ref Dictionary<string, NLPSegmentationToken> dictOut,
							ref List<NLPSegmentationToken> listOut,
							ref int iOutIdx,
							int iBeginPosition
						)
			{
				if ( stsToCheck != null )
				{
					UInt32 ui32FoundPatternID=0;
					BreakPattern bpResult = stsToCheck.SearchBinary(strSearchPhase, ref ui32FoundPatternID);
					if ( bpResult != null )
					{	/* found */
						int iPos=0;
						foreach ( string strSyllable in bpResult.strPattern_arr )
						{
							if ( iSyllableIdx >= MAX_SEGMENT_PER_PHASE )
								throw new ArgumentOutOfRangeException("NLPSplitToSyllable - Exceed max support number of segment per phase");
							if ( iType== 0 )	/* result type: 0=string[] result*/
							{
								lstTemp.Add(strSyllable);
								iOutIdx++;
							}
							else if ( iType==1 )	/* result type: 1=use Dictionary Result */
							{
								if (  dictOut.ContainsKey(strSyllable) )	/* is Exist */
								{	/* exist, increment counter */
									dictOut[strSyllable].incrementCounter();
								}
								else
								{	/* not exist, add new token */
									NLPSegmentationToken token = new NLPSegmentationToken
																		(	strSyllable,
																			strSearchPhase + " >>> " + strSyllable, //Description
																			"PatternDB",			// Break Code
																			iBeginPosition+iPos,	//Position
																			1						//Counter
																		);
									dictOut.Add(strSyllable, token);
									iOutIdx++;
								}
							}
							else if ( iType==2 )	/* result type: 2=List result */
							{
								NLPSegmentationToken token = new NLPSegmentationToken
																		(	strSyllable, 
																			strSearchPhase + " >>> " + strSyllable, 
																			"PatternDB",			// break code
																			iBeginPosition+iPos,	// position
																			1						// counter
																		);
								listOut.Add(token);
								iOutIdx++;
							}
							else
								throw new ArgumentException("NLPSplitToSyllable-Invalid output type");
							iPos += strSyllable.Length;
						}
						return 0;	/* found, add syllable(s) */
					}
				}
				return +1;	/* not found in patterndb, not add */
			}
			/*
			 add current sylalble string to result set
			 */
			void addResultSyllable
						(	string strPhase,
							string strBreakDescription,
							ref string[] strOut_arr, 
							ref Dictionary<string, NLPSegmentationToken> dictOut,
							ref List<NLPSegmentationToken> listOut,
							ref int iOutIdx,
							int iBeginPosition
						 )
			{
				if ( iSyllableIdx >= MAX_SEGMENT_PER_PHASE )
					throw new ArgumentOutOfRangeException("NLPSplitToSyllable - Exceed max support number of segment per phase");
				if ( iType== 0 )	/* result type: 0=string[] result*/
				{
					lstTemp.Add(strPhase);
					iOutIdx++;
				}
				else if ( iType==1 )	/* result type: 1=use Dictionary Result */
				{
					if (  dictOut.ContainsKey(strPhase) )	/* is Exist */
					{	/* exist, increment counter */
						dictOut[strPhase].incrementCounter();
					}
					else
					{	/* not exist, add new token */
						NLPSegmentationToken token = new NLPSegmentationToken
															(	strPhase, 
																thbk.strResultMessage, 
																thbk.strRuleCode,		// break-code
																iBeginPosition,			// position
																1						// counter
															);
						dictOut.Add(strPhase, token);
						iOutIdx++;
					}
				}
				else if ( iType==2 )	/* result type: 2=List result */
				{
					NLPSegmentationToken token = new NLPSegmentationToken
														(	strPhase,				// phase
															strBreakDescription,	// description
															thbk.strRuleCode,		// break code
															iBeginPosition,			// position
															1						// counter
														);
					listOut.Add(token);
					iOutIdx++;
				}
				else
					throw new ArgumentException("NLPSplitToSyllable-Invalid output type");
				return;
			}
		}
		/// <summary>
		///  core NLP split to syllable function - result is array of string
		/// </summary>
		/// <returns>uppon success, result array of string, otherwise nil</returns>
		public string[] SplitToSyllable_StringArr()
		{
			string[] strResult_arr = {  };
			SplitToSyllable(0 /*array of string*/, ref strResult_arr, ref dictDummy, ref listDummy, ref stsDummmy);
			if ( strResult_arr==null )
				throw new ApplicationException("null result array, something wrong");
			if ( strResult_arr.Length <= 0 )
				throw new ApplicationException("empty result array, something wrong");
			return strResult_arr;
		}
		/// <summary>
		///  core NLP split to syllable function - result is array of string
		/// This overload also use BreakPattern from the given stsDB
		/// </summary>
		/// <returns>uppon success, result array of string, otherwise nil</returns>
		public string[] SplitToSyllable_StringArr(ref SegmentationTrainSet stsDB)
		{
			string[] strResult_arr = {  };
			SplitToSyllable(0 /*array of string*/, ref strResult_arr, ref dictDummy, ref listDummy, ref stsDummmy);
			if ( strResult_arr==null )
				throw new ApplicationException("null result array, something wrong");
			if ( strResult_arr.Length <= 0 )
				throw new ApplicationException("empty result array, something wrong");
			return strResult_arr;
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split. Output is Dictionary.Not allow dupplicate word/syllable output
		/// </summary>
		/// <returns>Uppon success split, Dictionary object (contain result word/syllables list) is returned, otherwise null</returns>
		public Dictionary<string,NLPSegmentationToken> SplitToSyllable_Dictionay()
		{
			Dictionary<string,NLPSegmentationToken> dictResult = new Dictionary<string,NLPSegmentationToken>();
			SplitToSyllable(1 /*dictionary*/, ref strDummy_arr, ref dictResult, ref listDummy, ref stsDummmy);
			if ( dictResult==null )
				throw new ApplicationException("null result Dictionary, something wrong");
			if ( dictResult.Count<=0 )
				throw new ApplicationException("empty result dictionary, something wrong");
			return dictResult;
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split. Output is Dictionary.Not allow dupplicate word/syllable output
		/// This overload also use BreakPattern from the given stsDB
		/// </summary>
		/// <returns>Uppon success split, Dictionary object (contain result word/syllables list) is returned, otherwise null</returns>
		public Dictionary<string,NLPSegmentationToken> SplitToSyllable_Dictionay(ref SegmentationTrainSet stsDB)
		{
			Dictionary<string,NLPSegmentationToken> dictResult = new Dictionary<string,NLPSegmentationToken>();
			SplitToSyllable(1 /*dictionary*/, ref strDummy_arr, ref dictResult, ref listDummy, ref stsDummmy);
			if ( dictResult==null )
				throw new ApplicationException("null result Dictionary, something wrong");
			if ( dictResult.Count<=0 )
				throw new ApplicationException("empty result dictionary, something wrong");
			return dictResult;
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split. Output is List, so allow dupplicate word/syllable in output
		/// </summary>
		/// <returns>Uppon success split, List object (contain result word/syllables list) is returned, otherwise null</returns>
		public List<NLPSegmentationToken> SplitToSyllable_List()
		{
			List<NLPSegmentationToken> listResult = new List<NLPSegmentationToken>();
			SplitToSyllable(2 /*list*/, ref strDummy_arr, ref dictDummy, ref listResult, ref stsDummmy);
			if ( listResult==null )
				throw new ApplicationException("null result List, something wrong");
			if ( listResult.Count <= 0 )
				throw new ApplicationException("empty result list, something wrong");
			return listResult;
		}
		/// <summary>
		/// Perform phase level segmentation using NLP concept: use both white space and language change to split. Output is List, so allow dupplicate word/syllable in output
		/// This overload also use BreakPattern from the given stsDB
		/// </summary>
		/// <returns>Uppon success split, List object (contain result word/syllables list) is returned, otherwise null</returns>
		public List<NLPSegmentationToken> SplitToSyllable_List(ref SegmentationTrainSet stsDB)
		{
			List<NLPSegmentationToken> listResult = new List<NLPSegmentationToken>();
			SplitToSyllable(2 /*list*/, ref strDummy_arr, ref dictDummy, ref listResult, ref stsDB);
			if ( listResult==null )
				throw new ApplicationException("null result List, something wrong");
			if ( listResult.Count <= 0 )
				throw new ApplicationException("empty result list, something wrong");
			return listResult;
		}
		/// <summary>
		/// find all match strKey in strSource, all match position is in the result list
		/// </summary>
		/// <param name="strSource"></param>
		/// <param name="strKey"></param>
		/// <returns>List of match position, otherwise nil</returns>
		public static List<int> AllIndexOf(string strSource, string strKey)
		{
			if (	( string.IsNullOrEmpty(strSource) )
			   ||	( string.IsNullOrEmpty(strKey) )
				)
			{
				return null;
			}
			List<int> lstResult = new List<int>();
			int iBeg = 0;
			iBeg = strSource.IndexOf(strKey, iBeg);
			while ( iBeg>= 0 )
			{
				lstResult.Add(iBeg);
				iBeg = iBeg+1;
				iBeg = strSource.IndexOf(strKey, iBeg);				
			}
			return lstResult;
		}
		/// <summary>
		/// find all match strKey in strSource, all match position is in the result list, both agrument are breaked syllables
		/// </summary>
		/// <param name="strSource"></param>
		/// <param name="strKey"></param>
		/// <returns>List of match position, otherwise nil</returns>

		public static List<int> AllIndexOf(	ref List<NLPSegmentationToken> lstInputPhase, ref List<NLPSegmentationToken> lstKeyword)
		{
			if (	( lstInputPhase == null )
				||	( lstKeyword == null )
				)
				return null;
			List<int> lstResult = new List<int>();
			int iBeg = 0;
			int iFoundIdx	= ListTools.IndexOfListToken(ref lstInputPhase, ref lstKeyword, iBeg);
			while ( iFoundIdx>=0 )
			{
				lstResult.Add(iFoundIdx);
				iBeg = iFoundIdx+1;
				iFoundIdx = ListTools.IndexOfListToken(ref lstInputPhase, ref lstKeyword, iBeg);
			}
			return lstResult;
		}

	}
}

