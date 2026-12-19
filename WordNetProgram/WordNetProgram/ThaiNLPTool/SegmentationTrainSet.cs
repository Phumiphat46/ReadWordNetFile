using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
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
	public class SegmentationTrainSet
	{
		private PackBreakPattern[] bpPacks_arr=null;
		private UInt32[] ui32Index_arr=null;
		private UInt32 ui32NumAllocPack=0;
		private UInt32 ui32PackSize=0;
		private bool bDirty=false;
		private bool bSortedIndex=false;

		private UInt32 ui32CurrPack=0;			/**< current working pack (to be add pattern in ) */
		private UInt32 ui32NumPattern=0;		/**< current num pattern in this trainset */
		private UInt32 ui32MaxPattern=0;		/**< max pattern that could be add to this Trainset */
		private UInt32 ui32NumIndex=0;			/**< current num index entries, warning might not equ to ui32NumPattern */

		public SegmentationTrainSet(UInt32 ui32NewNumPack, UInt32 ui32NewPackSize)
		{
			try 
			{
				if (	( ui32NewNumPack <= 0 )
					||	( ui32NewPackSize <= 0 )
					)
					throw new ArgumentException("NumPack and PackSize must greaten than 0");
				bpPacks_arr = new PackBreakPattern[ui32NewNumPack];

				ui32NumAllocPack = ui32NewNumPack;
				ui32PackSize = ui32NewPackSize;

				ui32NumPattern = 0;
				ui32CurrPack = 0;
				ui32MaxPattern = (ui32NumAllocPack * ui32PackSize) - 1;
				bDirty = false;
				bSortedIndex = false;
			}
			catch (ArgumentException)
			{
				Console.WriteLine("Error: SegmentationTrainSet-construct SegmentatinTrainSet expect ui32NumPack > 0");
			}
		}
		/// <summary>
		/// createIndex - create the content index
		/// </summary>
		/// <returns>0 success perform index, +1 nothing change-not need to sort, -1 error</returns>
		public int createIndex()
		{
			/*
			 * Validation
			 */
			if ( ui32NumPattern<=0 )
				goto labError;
			if ( ! bDirty )
				goto labNoop;	/* nothing to do */
			/* allocate */
			ui32NumIndex = ui32NumPattern;
			ui32Index_arr = new UInt32[ui32NumIndex];
			/* create index content */
			UInt32 ui32Idx;
			for ( ui32Idx=0; ui32Idx<ui32NumIndex; ui32Idx++ )
			{
				ui32Index_arr[ui32Idx] = ui32Idx;
			}
			/*
			 * Close & Clear
			 */
			bDirty = false;
			bSortedIndex = true;
			/*
			 * Success end
			 */
			return 0;
		labNoop:
			return +1;
		labError:
			/*
			 * Error handling
			 */
			return -1;
		}
		/// <summary>
		/// assign value to the given index id
		/// </summary>
		/// <param name="ui32IndexID"></param>
		/// <param name="ui32PatternID"></param>
		/// <returns>0 on success, otherwise -1</returns>
		public int setIndex
				(	UInt32	ui32DestIndexID,
					UInt32	ui32PatternID
				)
		{
			try
			{
				if ( ui32Index_arr == null )
					throw new ArgumentException("empty index array");
				if ( ui32DestIndexID >= ui32NumIndex )
					throw new ArgumentException("DestIndexID out of range");
				if ( ui32PatternID >= ui32NumPattern )
					throw new ArgumentException("PatternID out of range");
				ui32Index_arr[ui32DestIndexID] = ui32PatternID;
			}
			catch (ArgumentException)
			{
				return -1;
			}
			return 0;
		}
		public int SortIndexBubble()
		{
			UInt32 ui32I;
			UInt32 ui32J;

			for (ui32I=0; ui32I+1<ui32NumIndex; ui32I++ )
			{
				for (ui32J=0; ui32J+1<ui32NumIndex; ui32J++ )
				{
					BreakPattern bp1 = getBreakPatternByIndexID(ui32J);
					BreakPattern bp2 = getBreakPatternByIndexID(ui32J+1);
					int iCompareResult;
					if ( bp1.usHash < bp2.usHash )
						iCompareResult = -1;
					else if ( bp1.usHash > bp2.usHash )
						iCompareResult = +1;
					else 
					{
						iCompareResult = string.Compare(bp1.strFullPattern, bp2.strFullPattern, true, new CultureInfo("th-TH"));
					}
					if ( iCompareResult > 0 )	/* ascending sort */
					{
						UInt32 ui32Temp;
						ui32Temp = ui32Index_arr[ui32J];
						ui32Index_arr[ui32J] = ui32Index_arr[ui32J+1];
						ui32Index_arr[ui32J+1] = ui32Temp;
					}
				}
			}
			bDirty = false;
			bSortedIndex = true;
			return 0;
		}

		public Int32 SortIndexQuicksort(Int32 i32low, Int32 i32high)
		{

			if (i32low < i32high)
			{
				Int32 i32pivot_loc = QuicksortSupport_partition(i32low, i32high);

				SortIndexQuicksort(i32low, i32pivot_loc - 1);
				SortIndexQuicksort(i32pivot_loc + 1, i32high);
			}
			return 0;
		}
		private Int32 QuicksortSupport_partition(Int32 i32low, Int32 i32high)
		{
			UInt32 ui32Temp;
			Int32 i32pivot = (Int32 )ui32Index_arr[i32high];
			Int32 i32i = i32low - 1;
			for (Int32 i32j = i32low; i32j < i32high; i32j++)
			{
				BreakPattern bpCurr = getBreakPatternByIndexID((UInt32 )i32j);
				BreakPattern bpPivot = getBreakPattern((UInt32 )i32pivot);
				int iCompareResult;
				if ( bpCurr.usHash < bpPivot.usHash )
					iCompareResult = -1;
				else if ( bpCurr.usHash > bpPivot.usHash )
					iCompareResult = +1;
				else 
				{
					iCompareResult = string.Compare(bpCurr.strFullPattern, bpPivot.strFullPattern, true, new CultureInfo("th-TH"));
				}
				if ( iCompareResult <= 0 )	//if (ui32Index_arr[ui32j] <= ui32pivot)
				{
					i32i++;
					//SwapIndexPair(i32i, i32j);
					ui32Temp = ui32Index_arr[i32i];
					ui32Index_arr[i32i] = ui32Index_arr[i32j];
					ui32Index_arr[i32j] = ui32Temp;
				}
			}
			// SwapIndexPair(i32i + 1, i32high);
			ui32Temp = ui32Index_arr[i32i+1];
			ui32Index_arr[i32i+1] = ui32Index_arr[i32high];
			ui32Index_arr[i32high] = ui32Temp;

			return i32i + 1;
		}


		public string ListIndex(UInt32 ui32MaxEntries)
		{
			string strResult="";
			UInt32 ui32Idx;
			BreakPattern bp;
			for ( ui32Idx=0; ui32Idx<ui32NumIndex; ui32Idx++ )
			{
				if ( ui32Idx > ui32MaxEntries )
		/*	v<--*/	break;
				bp = getBreakPatternByIndexID(ui32Idx);
				strResult += "IndexID:" + ui32Idx.ToString();
				strResult += ", PatternID:"+ui32Index_arr[ui32Idx].ToString()
						  +  ", Hash:" + bp.usHash.ToString("X4");
				if ( bp == null )
					strResult += ", Text:(null)";
				else
					strResult += ", Text:" +bp.strFullPattern;
				strResult +=  Environment.NewLine;
			}
			return strResult;
		}
		public UInt32 getCurrPack()
		{
			return ui32CurrPack;
		}
		public UInt32 getMaxPattern()
		{
			return ui32MaxPattern;
		}
		public UInt32 getNumAllocPack()
		{
			return ui32NumAllocPack;
		}
		public UInt32 getPackSize()
		{
			return ui32PackSize;
		}
		public UInt32 getNumPattern()
		{
			return ui32NumPattern;
		}
		public UInt32 getNumIndex()
		{
			return ui32NumIndex;
		}
		public void Clear()
		{
			if ( bpPacks_arr == null )
				return;
			if ( bpPacks_arr.Length <= 0 )
				return;
			UInt32 ui32PackID;
			for (ui32PackID=0; ui32PackID<bpPacks_arr.Length; ui32PackID ++)
			{
				if ( bpPacks_arr[ui32PackID] == null )
					continue;
				bpPacks_arr[ui32PackID].Clear();
			}
			if ( bpPacks_arr != null )
				Array.Clear(bpPacks_arr, 0, bpPacks_arr.Length);
			if ( ui32Index_arr != null )
				Array.Clear(ui32Index_arr, 0, ui32Index_arr.Length);
			ui32NumAllocPack=0;
			ui32PackSize=0;
			ui32CurrPack = 0;
			ui32NumAllocPack = 0;
			ui32MaxPattern = 0;

			bDirty = false;
			bSortedIndex = false;

			return;
		}
		public int ImportPatternFromCSV(string strPath)
		{
			try
			{
				int iLineCounter = 0;
				foreach (string strLine in System.IO.File.ReadLines(strPath))
				{
					BreakPattern bpPattern = new BreakPattern(strLine);
					if ( addPattern(bpPattern) != 0 )
						return -1;
					iLineCounter++;
				}
				bDirty = true;
				bSortedIndex = false;
			}
			catch (System.IO.FileNotFoundException ex1)
			{
				Console.WriteLine("File Not found:"+ex1.Message);
				return -1;
			}
			catch (System.IO.DirectoryNotFoundException ex2)
			{
				Console.WriteLine("Directory Not found:"+ex2.Message);
				return -1;
			}
			catch (System.UnauthorizedAccessException ex3)
			{
				Console.WriteLine("Unauthorized Access:"+ex3.Message);
				return -1;
			}

			return 0;
		}

	
		/// <summary>
		/// SearchBinary - binrary search using indexed array
		/// </summary>
		/// <param name="strSearchPhase"></param>
		/// <param name="ui32FoundPatternID"></param>
		/// <returns>found BreakPattern object (not nil) and ui32FoundPatternID will be set, otherwise nill will return</returns>
		public BreakPattern SearchBinary(string strSearchPhase, ref UInt32 ui32FoundPatternID)
		{
			try
			{
				/*
				 * Parameter validation
				 */
				if ( ui32NumIndex <= 0 )
					throw new ArgumentException("Empty index, NumIndex must greaten than 0");
				else if ( ui32NumIndex == 1 )
				{
					return getBreakPatternByIndexID(0);
				}
				if ( ! bSortedIndex )
					throw new ArgumentException("Not yet sort the indexes");
				/*
				 * basic search algorithm
				 */
				ui32FoundPatternID = 0;
				Int32 i32MinIdx = 0;
				Int32 i32MaxIdx = (Int32 )ui32NumIndex - 1;
				while (i32MinIdx <= i32MaxIdx)
				{
					Int32 i32MidIdx = (i32MinIdx + i32MaxIdx) / 2;
					BreakPattern bpCurr = getBreakPatternByIndexID((UInt32 )i32MidIdx);
					ushort usSearchHash = BreakPattern.ComputeHash(strSearchPhase);
					//// without hash logic
					/// int iCompareResult = string.Compare(strSearchPhase, bpCurr.strFullPattern, true, new CultureInfo("th-TH"));
					///  begin ////////////////////////
					int iCompareResult;
					if ( usSearchHash < bpCurr.usHash  )
						iCompareResult = -1;
					else if ( usSearchHash > bpCurr.usHash )
						iCompareResult = +1;
					else 
					{
						iCompareResult = string.Compare(strSearchPhase, bpCurr.strFullPattern, true, new CultureInfo("th-TH"));
					}
					/// end /////////////////
					if ( iCompareResult==0 )
					{
						/*
						 * Main success end
						 */
						ui32FoundPatternID = ui32Index_arr[i32MidIdx];
						return bpCurr;
					}
					else if (iCompareResult < 0 )
					{
						i32MaxIdx = i32MidIdx - 1;
					}
					else
					{
						i32MinIdx = i32MidIdx + 1;
					}
				}
				/* not found
				 */
				return (BreakPattern )null;
			}
			catch ( Exception )
			{
				return (BreakPattern )null;	/* error */
			}
		}
		/// <summary>
		/// SearchSequential
		/// </summary>
		/// <param name="strSearchPhase"></param>
		/// <param name="ui32FoundPatternID"></param>
		/// <returns>found BreakPattern object (not nil) and ui32FoundPatternID will be set, otherwise nill will return</returns>
		public BreakPattern SearchSequential(string strSearchPhase, ref UInt32 ui32FoundPatternID)
		{
			BreakPattern bp=null;
			PackBreakPattern bpPack;
			UInt32 ui32Pack;
			ushort usOffset;
			ui32FoundPatternID = 0;
			for ( ui32Pack=0; ui32Pack<=ui32CurrPack; ui32Pack++ )
			{
				bpPack = bpPacks_arr[ui32Pack];
				if ( bpPack == null )
/*			v<--*/	continue;
				usOffset = 0;
				if ( (bp = bpPack.SearchSequential(strSearchPhase, ref usOffset))!=null )
				{
					ui32FoundPatternID = calPatternID(ui32Pack, usOffset);
					return bp;
				}
			}
			return (BreakPattern )null;
		}

		/// <summary>
		/// SearchSequential - search the whole pattern database using sequential search, should be very slow.
		/// 	</summary>
		/** 	@ warning Very slow, should not use. THis is for refrence only 
		 */
		/// <param name="strPhase">text to find</param>
		/// <returns>BreakPattern of the match keyword, otherwise null</returns>
		public BreakPattern SearchSequential(string strPhase)
		{
			BreakPattern bp=null;
			PackBreakPattern bpPack;
			UInt32 ui32Pack;
			for ( ui32Pack=0; ui32Pack<=ui32CurrPack; ui32Pack++ )
			{
				bpPack = bpPacks_arr[ui32Pack];
				if ( bpPack == null )
/*			v<--*/	continue;
				if ( (bp = bpPack.SearchSequential(strPhase))!=null )
					return bp;
			}
			bDirty = true;
			return (BreakPattern )null;
		}
		/// <summary>
		/// isFull - test for full Trainset
		/// </summary>
		/// <returns>if full, return true, otherwise false</returns>
		public bool isFull()
		{
			if ( ui32NumPattern > ui32MaxPattern )
				return true;
			return false;
		}
		/// <summary>
		/// addPack - add new pack, Current Pack should be already fulled
		/// </summary>
		/// <returns>on success, zero will be return, otherwise -1</returns>
		private int addPack()
		{
			try
			{
				if ( (ui32CurrPack+1) >= ui32NumAllocPack )
					throw new Exception("can't add new Pack(no more space)");
				ui32CurrPack++;
				bpPacks_arr[ui32CurrPack] = new PackBreakPattern((ushort )ui32PackSize);
				return 0;
			}
			catch(Exception)
			{
				return -1;
			}
		}
		/// <summary>
		/// addPattern - add a pattern into SegmentaionTrainSet
		/// </summary>
		/// <param name="bp"></param>
		/// <returns>0 if success, otherwise false</returns>
		public int addPattern(BreakPattern bp)
		{
			try 
			{
				if ( isFull() )
					throw new Exception("Fulled");
				if ( bpPacks_arr[ui32CurrPack] == null )
					bpPacks_arr[ui32CurrPack] = new PackBreakPattern((ushort )ui32PackSize);
				else if ( bpPacks_arr[ui32CurrPack].isFull() )
				{
					if ( addPack()!=0 )
						throw new Exception("SegmentationTrainSet.addPattern-Add pack failed");
				}
				bpPacks_arr[ui32CurrPack].addMember(bp);
				ui32NumPattern++;
				bDirty = true;
				bSortedIndex = false;
			}
			catch (Exception)
			{
				return -1;
			}
			return 0;
		}
		public UInt32 calPatternID(UInt32 ui32PackID, ushort usOffsetInPack)
		{
			return (UInt32 )((ui32PackID * ui32PackSize) + usOffsetInPack);
		}
		public UInt32 calPackID(UInt32 ui32PatternID)
		{
			return (ui32PatternID / ui32PackSize);
		}
		/// <summary>
		/// CalCulate Index in Pack using PatternID
		/// </summary>
		/// <param name="ui32PatternID"></param>
		/// <returns>Positive integer result</returns>
		public ushort calPackMemberIndex(UInt32 ui32PatternID)
		{
			return (ushort )(ui32PatternID % ui32PackSize);
		}
		public BreakPattern getBreakPattern(UInt32 ui32PatternID)
		{
			try
			{
				if ( ui32PatternID >= ui32NumPattern )
					throw new ArgumentException("PatternID  out of range");
				UInt32 ui32PackID = calPackID(ui32PatternID);
				return bpPacks_arr[ui32PackID].getMember(calPackMemberIndex(ui32PatternID));
			}
			catch (ArgumentException)
			{
				return null;
			}
		}
		public BreakPattern getBreakPatternByIndexID(UInt32 ui32IndexID)
		{
			try
			{
				if ( ui32IndexID >= ui32NumIndex )
					throw new ArgumentException("IndexID  out of range");
				UInt32 ui32PatternID = ui32Index_arr[ui32IndexID];
				if ( ui32PatternID >= ui32NumPattern )
					throw new ArgumentException("PatternID  out of range");
				UInt32 ui32PackID = calPackID(ui32PatternID);
				return bpPacks_arr[ui32PackID].getMember(calPackMemberIndex(ui32PatternID));
			}
			catch (ArgumentException)
			{
				return null;
			}
		}
		/// <summary>
		/// saveDBFile - save as database file
		/// </summary>
		/// <param name="strPath"></param>
		/// <returns>0 on success, otherwise -1 </returns>
		public int saveDBFile(string strPath)
		{
			/*
			 * Sample Save file content
			 *
			{
				"system": "NLP Tool",
				"version": "1.0",
				"type": "BreakRule Database",
				"date": "2024-05-11T06:21:26.8231520+07:00",
				"NumEntries": 2,
				"NumPack": 1,
				"PackSize": 128,
				"PatternList": [
					{
						"phase": "โฮมอ",
						"hash": 37389,
						"syllables": [
							{
								"syllable": "โฮ"
							},
							{
								"syllable": "มอ"
							}
						]
					},
					{
						"phase": "กนกทอง",
						"hash": 20627,
						"syllables": [
							{
								"syllable": "ก"
							},
							{
								"syllable": "นก"
							},
							{
								"syllable": "ทอง"
							}
						]
					}
				],
				"IndexList": [
					{
						"IndexID": 0,
						"PatternID": 1
					},
					{
						"IndexID": 1,
						"PatternID": 0
					}
				]
			}
			*/
            if ( string.IsNullOrEmpty(strPath) )
                return -1;
			if ( ui32NumPattern<=0 )
                return -1;
            DateTime dtNow = DateTime.Now;
			try
			{
                StreamWriter stWriter = new StreamWriter(strPath, false /*append:true or overwrite:false*/, Encoding.GetEncoding("UTF-8"));
				/* 
				 * Header
				 */
				stWriter.WriteLine(JsonWriter.cLeftCurlyBrace);
				/* system */
				stWriter.WriteLine(JsonWriter.coverPair("system", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ JsonWriter.coverPair("NLP Tool", JsonWriter.cDQoute) 
										+ JsonWriter.cComma);
				/* version */
				stWriter.WriteLine(JsonWriter.coverPair("version", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ JsonWriter.coverPair("1.0", JsonWriter.cDQoute) 
										+ JsonWriter.cComma);
				/* type */
				stWriter.WriteLine(JsonWriter.coverPair("type", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ JsonWriter.coverPair("BreakRule Database", JsonWriter.cDQoute) 
										+ JsonWriter.cComma);
				/* Date */
				stWriter.WriteLine(JsonWriter.coverPair("date", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ JsonWriter.coverPair(dtNow.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffffffzzz", CultureInfo.InvariantCulture), JsonWriter.cDQoute) 
										+ JsonWriter.cComma);
				/* NumEntries */
				stWriter.WriteLine(JsonWriter.coverPair("NumEntries", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ ui32NumPattern.ToString()
										+ JsonWriter.cComma);
				/* UsedPack */
				UInt32 ui32UsedPack=ui32CurrPack+1;
				stWriter.WriteLine(JsonWriter.coverPair("NumPack", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ ui32UsedPack.ToString()
										+ JsonWriter.cComma);
				/* PackSize */
				stWriter.WriteLine(JsonWriter.coverPair("PackSize", JsonWriter.cDQoute) 
										+ JsonWriter.cColon
										+ ui32PackSize.ToString()
										+ JsonWriter.cComma);
				/*
				 * Pattern DB 
				 */
				stWriter.WriteLine(JsonWriter.coverPair("PatternList", JsonWriter.cDQoute)
										+ JsonWriter.cColon);
				stWriter.WriteLine(JsonWriter.cLeftBracket);
				UInt32 ui32PatternID;
				for ( ui32PatternID=0; ui32PatternID<ui32NumPattern; ui32PatternID++ )
				{
					if ( ui32PatternID>0 )
						stWriter.WriteLine(JsonWriter.cComma);
					stWriter.WriteLine(getBreakPattern(ui32PatternID).ToJson());
				}
				stWriter.WriteLine(JsonWriter.cRightBracket);
				/*
				 * Indexes 
				 */
				if ( ui32NumIndex>0 )
				{
					stWriter.WriteLine(JsonWriter.cComma);
					stWriter.WriteLine(JsonWriter.coverPair("IndexList", JsonWriter.cDQoute)
											+ JsonWriter.cColon);
					stWriter.WriteLine(JsonWriter.cLeftBracket);
					UInt32 ui32IndexID;
					for ( ui32IndexID=0; ui32IndexID<ui32NumPattern; ui32IndexID++ )
					{
						/* seperator , */
						if ( ui32IndexID>0 )
							stWriter.WriteLine(JsonWriter.cComma);
						/* } */
						/* IndexID */
						stWriter.WriteLine(JsonWriter.cLeftCurlyBrace);
						stWriter.WriteLine(JsonWriter.coverPair("IndexID", JsonWriter.cDQoute) 
												+ JsonWriter.cColon
												+ ui32IndexID.ToString() 
												+ JsonWriter.cComma);
						/* PatternID */
						stWriter.WriteLine(JsonWriter.coverPair("PatternID", JsonWriter.cDQoute) 
												+ JsonWriter.cColon
												+ ui32Index_arr[ui32IndexID].ToString());
						/* } */
						stWriter.WriteLine(JsonWriter.cRightCurlyBrace);
					}
					stWriter.WriteLine(JsonWriter.cRightBracket);
				}
				/* 
				 * Tail
				 */
				stWriter.WriteLine(JsonWriter.cRightCurlyBrace);
                stWriter.Flush();
				stWriter.Close();
			}
            catch ( System.UnauthorizedAccessException eAuth )
            {
                Console.WriteLine("Error(SegmentationTrainSet): Save failed-"+ eAuth.Message +Environment.NewLine);
				return -1;
            }
            catch ( System.IO.DirectoryNotFoundException eDir )
            {
                Console.WriteLine("Error(SegmentationTrainSet): Save failed-"+ eDir.Message +Environment.NewLine);
				return -1;
            }
            catch ( System.IO.IOException eIO )
            {
                Console.WriteLine("Error(SegmentationTrainSet): Save failed-"+ eIO.Message +Environment.NewLine);
				return -1;
            }
            catch ( System.Security.SecurityException eSec )
            {
                Console.WriteLine("Error(SegmentationTrainSet): Save failed-"+ eSec.Message +Environment.NewLine);
				return -1;
            }
            catch ( System.ObjectDisposedException eDisp )
            {
                Console.WriteLine("Error(SegmentationTrainSet): Save failed-"+ eDisp.Message +Environment.NewLine);
				return -1;
            }
			return 0;
		}
		/// <summary>
		/// Load SegmentationTrainSet data with index from the json format saved file
		/// </summary>
		/// <param name="strPath"></param>
		/// <param name="stsDest_Ref">should be nul</param>
		/// <param name="ui32PackSize_Ref"></param>
		/// <param name="ui32AllocPack_Ref"></param>
		/// <returns>Upon success load, 0 will be returned, othehrwise -1 returns</returns>
		public static int LoadDBFile
						(	string strPath, 
							ref SegmentationTrainSet stsDestDB_Ref
						)
		{
			try
			{
//				string str1=strPath;
//				string str2= ( File.Exists(strPath) ? "File exists" : "File not found" );
				/*
				 * Read thru file header
				 */
				JsonTextReader jreader = new JsonTextReader(new StreamReader(strPath));
				/*
				* Basic flow
				*    get start token {
				*/
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartObject) != 0 )
					throw new ArgumentException("SegmentationTrainSet::LoadDBFile()- file corrupt, Expect start obejct");
				/* 
				 * "system" : "NLP Tool"
				 */
				string strResult="";
				if ( ! JsonParser.GetPairString(ref jreader, "system", ref strResult) )
					throw new ArgumentException("SegmentationTrainSet::LoadDBFile()- expect property name 'system'");
				//Console.WriteLine("Found: \"system\":\"{0}\"", strResult);
				/* 
				 * "version" : "1.0"
				 */
				if ( ! JsonParser.GetPairString(ref jreader, "version", ref strResult) )
					throw new ArgumentException("expect property name 'version'");
				//Console.WriteLine("Found: \"version=\":\"{0}\"", strResult);
				/* 
				 * "type" : "BreakRule Database"
				 */
				if ( ! JsonParser.GetPairString(ref jreader, "type", ref strResult) )
					throw new ArgumentException("expect property name 'type'");
				//Console.WriteLine("Found: \"type=\":\"{0}\"", strResult);
				/* 
				 * "date" : "2024-05-11T06:21:26.8231520+07:00"
				 */
				DateTime dtDate=DateTime.MinValue;
				if ( ! JsonParser.GetPairDateTime(ref jreader, "date", ref dtDate) )
					throw new ArgumentException("expect property name 'date'");
				//Console.WriteLine("Found: \"date=\":\"{0}\"", dtDate.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffffffzzz", CultureInfo.InvariantCulture));
				/* 
				 * "NumEntries" : 14
				 */
				int iSavedNumEntries=0;
				if ( ! JsonParser.GetPairInteger(ref jreader, "NumEntries", ref iSavedNumEntries) )
					throw new ArgumentException("expect property name 'NumEntries'");
				//Console.WriteLine("SegmentationTrainSet::LoadDBFile()- Found \"NumEntries=\":\"{0}\"", iSavedNumEntries);
				/* 
				 * "NumPack" : 1
				 */
				int iSavedAllocPack = 0;
				if ( ! JsonParser.GetPairInteger(ref jreader, "NumPack", ref iSavedAllocPack) )
					throw new ArgumentException("expect property name 'NumPack'");
				//Console.WriteLine("SegmentationTrainSet::LoadDBFile()- Found \"NumPack=\":\"{0}\"", iSavedAllocPack);
				/* 
				 * "PackSize" : 1
				 */
				int iSavedPackSize = 0;
				if ( ! JsonParser.GetPairInteger(ref jreader, "PackSize", ref iSavedPackSize) )
					throw new ArgumentException("expect property name 'PackSize'");
				//Console.WriteLine("SegmentationTrainSet::LoadDBFile()- Found \"PackSize=\":\"{0}\"", iSavedPackSize);

				if (	( iSavedAllocPack <= 0 )
					||	( iSavedPackSize <= 0 )
					)
					throw new ArgumentException("SegmentationTrainSet::LoadDBFile()- Invalid PackSize or NumPack");
				/*
				 * Create SegmentationTrainSet
				 */
				stsDestDB_Ref=new SegmentationTrainSet((UInt32 )iSavedAllocPack, (UInt32 )iSavedPackSize);
				/*
				 * Loop - load Pattern array
				 */
				if ( ! jsonParserGetPatternList(ref jreader, ref stsDestDB_Ref) )
					throw new ArgumentException("SegmentationTrainSet::LoadDBFile()- file corrupt, get PatternList failed");
				/*
				 * Create index
				 */
				stsDestDB_Ref.bDirty = true;
				stsDestDB_Ref.createIndex();
				/*
				 * Create Index list
				 */
				if ( ! jsonParserGetIndexList(ref jreader, ref stsDestDB_Ref) )
					throw new ArgumentException("SegmentationTrainSet::LoadDBFile()- file corrupt, get IndexList failed");
				jreader.Close();
			}
			catch (System.IO.FileNotFoundException ex1)
			{
				Console.WriteLine("File Not found:"+ex1.Message);
				return -1;
			}
			catch (System.IO.DirectoryNotFoundException ex2)
			{
				Console.WriteLine("Directory Not found:"+ex2.Message);
				return -1;
			}
			catch (System.UnauthorizedAccessException ex3)
			{
				Console.WriteLine("Unauthorized Access:"+ex3.Message);
				return -1;
			}
			catch ( ArgumentException ex)
			{
				Console.WriteLine("SegmentationTrainSet::LoadDBFile() - "+ex.Message);
				return -1;
			}
			return 0;
		}
		private static bool jsonParserGetIndexList
								(	ref JsonTextReader	jreader,
									ref SegmentationTrainSet stsDestDB_Ref
								)
		{/*	the Indexes sample 
			"IndexList":
			[
				{
					"IndexID":0,
					"PatternID":0
				}
				,
				{
					"IndexID":1,
					"PatternID":1
				}
			]
		  */
			try 
			{
				/*
				 * First token- IndexList
				 */
				if ( ! jreader.Read() )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetIndexList()- file corrupt, unexpect end");
				if ( jreader.Value == null )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetIndexList()- file corrupt, unexpect null value");
				if ( jreader.TokenType != JsonToken.PropertyName )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetIndexList()- file corrupt, can't get property name");
				if ( string.Compare(jreader.Value.ToString(), "IndexList") != 0 )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetIndexList()- file corrupt, can't get IndexList property name");
				//Console.WriteLine("jsonParserGetIndexList() - 10 Found IndexList");
				/*
				 * StartArray [
				 */
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartArray) != 0 )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetIndexList()- file corrupt, Expect start Array");
				//Console.WriteLine("jsonParserGetIndexList() - 20 Found StartArray [");
				/* get StartObject {  
				 */
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartObject) != 0 )
					throw new ArgumentException("jsonParserGetPatternList::jsonParserGetIndexList()- file corrupt, Expect StartObject");
				//Console.WriteLine("jsonParserGetIndexList() - 90 Found StartObject [");
				/*
				 * Loop read phase array
				 */
				while ( jsonParserGetIndexEntry(ref jreader, ref stsDestDB_Ref)==0 )
				{
					/// read then add "PatternID" to index array
					//Console.WriteLine("jsonParserGetIndexList() - In loop 100: Current token ={0}", jreader.TokenType);
					if ( ! jreader.Read() )
						return false;	/* unexpect end*/
					//Console.WriteLine("jsonParserGetIndexList() - In loop 110: Current token ={0}", jreader.TokenType);
					if ( jreader.TokenType==JsonToken.EndArray )
/*				v<--*/	break;
				}
			}
			catch ( ArgumentException ex)
			{
				Console.WriteLine("SegmentationTrainSet::jsonParserGetIndexList() - "+ex.Message);
				return false;
			}
			return true;
		}
		private static int jsonParserGetIndexEntry
								(	ref JsonTextReader	jreader,
									ref SegmentationTrainSet stsDestDB_Ref
								)
		{	/* the Index Entry sample 
				{
				"IndexID":0,
				"PatternID":0
				}
			*/
			try
			{
				/*
				 *** get token pair "IndexID":0 ***/
				int iSavedIndexID = 0;
				if ( ! JsonParser.GetPairInteger(ref jreader, "IndexID", ref iSavedIndexID) )
					throw new ArgumentException("expect property name 'IndexID'");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetIndexEntry()- Found \"IndexID=\":\"{0}\"", iSavedIndexID);
				/*
				 *** get token pair "PatternID":0 ***/
				int iSavedPatternID = 0;
				if ( ! JsonParser.GetPairInteger(ref jreader, "PatternID", ref iSavedPatternID) )
					throw new ArgumentException("expect property name 'PatternID'");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetIndexEntry()- Found \"PatternID=\":\"{0}\"", iSavedPatternID);
				/*
				 *** get EndObject ***/
				if ( JsonParser.GetObject(ref jreader, JsonToken.EndObject) != 0 )
					throw new ArgumentException("jsonParserGetPatternList::jsonParserGetIndexEntry()- file corrupt, Expect EndObject");
				//Console.WriteLine("jsonParserGetIndexList() - 90 Found EndObject }");
				/*
				 * Create Index entry , the append to the index's array
				 */
				stsDestDB_Ref.setIndex((UInt32 )iSavedIndexID, (UInt32 )iSavedPatternID);
			}
			catch ( ArgumentException)
			{
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetIndexEntry() - "+ex.Message);
				return -1;
			}
			return 0;
		}
		/// <summary>
		/// Read PatternList array from json file
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="stsDestDB_Ref"></param>
		/// <returns>Upon success load, true will be returned, othehrwise false returns</returns>
		private static bool jsonParserGetPatternList
								(	ref JsonTextReader	jreader,
									ref SegmentationTrainSet stsDestDB_Ref
								)
		{
			try {
				/*
				 * First token- PatternList
				 */
				if ( ! jreader.Read() )
					return false;	/* unexpect end*/
				if ( jreader.Value == null )
					return false;	/* unexec null token */
				if ( jreader.TokenType != JsonToken.PropertyName )
					return false;	/* here we expect Property name*/
				if ( string.Compare(jreader.Value.ToString(), "PatternList") != 0 )
					return false;	/* here we expect name in strExpectName '*/
				/*
				 * StartArray [
				 */
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartArray) != 0 )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetPatternList()- file corrupt, Expect start obejct");
				//Console.WriteLine("jsonParserGetPatternList() - 10 Found StartArray [");
				/* get StartObject {  
				 */
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartObject) != 0 )
					throw new ArgumentException("jsonParserGetPatternList::jsonParserGetObject()- file corrupt, Expect StartObject");
				//Console.WriteLine("jsonParserGetPatternList() - 20 Found StartObject [");
				/*
				 * Loop read phase array
				 */
				while ( jsonParserGetPhase(ref jreader, ref stsDestDB_Ref)==0 )
				{
					/// read then add "phase" to pattern array
					//Console.WriteLine("jsonParserGetPatternList() - In loop 100: Current token ={0}", jreader.TokenType);


					if ( ! jreader.Read() )
						return false;	/* unexpect end*/
					//Console.WriteLine("jsonParserGetPatternList() - In loop 110");
					//Console.WriteLine("jsonParserGetPatternList() - In loop 120: Current token ={0}", jreader.TokenType);
					if ( jreader.TokenType==JsonToken.EndArray )
/*				v<--*/	break;
				}
			}
			catch ( ArgumentException ex)
			{
				Console.WriteLine("SegmentationTrainSet::jsonParserGetPatternList() - "+ex.Message);
				return false;
			}
			return true;
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="jreader"></param>
		/// <param name="stsDestDB_Ref"></param>
		/// <returns>success 0, end of array +1, error -1</returns>
		private static int jsonParserGetPhase
								(	ref JsonTextReader	jreader,
									ref SegmentationTrainSet stsDestDB_Ref
								)
		{/* the Phase sample 
			{
				"phase":"ฮ่งหลี",
				"hash":20609,
				"syllables":
				[
					{"syllable":"ฮ่ง"},
					{"syllable":"หลี"}
				]
			}
		  */
			try 
			{
				/* get pair "phase":"ฮ่งหลี"
				 */
				string strReadPhase="";
				if ( ! JsonParser.GetPairString(ref jreader, "phase", ref strReadPhase) )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetPhase()- expect property name 'phase'");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- Found \"phase=\":\"{0}\"", strReadPhase);
				/* get pair "hash":20609,
				 */
				int iReadHash=0;
				if ( ! JsonParser.GetPairInteger(ref jreader, "hash", ref iReadHash) )
					throw new ArgumentException("expect property name 'hash'");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- Found \"hash=\":\"{0}\"", iReadHash);
				/* get name "syllables"
				 */
				if ( ! jreader.Read() )
					throw new ArgumentException("unexpect end");
				if ( jreader.Value == null )
					throw new ArgumentException("unexpect null token");
				if ( jreader.TokenType != JsonToken.PropertyName )
					throw new ArgumentException("expect property name, but not");
				if ( string.Compare(jreader.Value.ToString(), "syllables") != 0 )
					throw new ArgumentException("expect property name 'syllables', but not");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- Found 'syllables'");
				/* get StartArray object [
				 */
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartArray) != 0 )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetPhase()- file corrupt, Expect StartArray object");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 10");

				/* get StartObject {  
					*/
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartObject) != 0 )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetPhase()- file corrupt, Expect StartEbject");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 99");
				List<string> listSyllable= new List<string>();
				/*
				 * loop util found EndArray object ]
				 */
				do
				{
					//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 100 current token type = {0}", jreader.TokenType);
					/* get pair "syllable":"ฮ่ง"
					 */
					string strReadSyllable="";
					if ( ! JsonParser.GetPairString(ref jreader, "syllable", ref strReadSyllable) )
						throw new ArgumentException("SegmentationTrainSet::jsonParserGetPhase()- expect property name 'phase'");
					//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- Found \"syllable=\":\"{0}\"", strReadSyllable);
					//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 120");
					listSyllable.Add(strReadSyllable);
					//Console.WriteLine("After add '{0}', String count={1}", strReadSyllable, listSyllable.Count);
					/* get EndObject }
					 */
					if ( JsonParser.GetObject(ref jreader, JsonToken.EndObject) != 0 )
						throw new ArgumentException("SegmentationTrainSet::jsonParserGetPhase()- file corrupt, Expect EndEbject");
					//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 199");
				}
				/* Stop when found EndArray object ]
				*/
				while ( JsonParser.GetObject(ref jreader, JsonToken.EndArray)!=0 );
				/* get EndObject }
				*/
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 200");
				if ( JsonParser.GetObject(ref jreader, JsonToken.EndObject) != 0 )
					throw new ArgumentException("SegmentationTrainSet::jsonParserGetPhase()- file corrupt, Expect EndEbject");
				//Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase()- mark 210 Current token={0}", jreader.TokenType);
				/*
				 * Create BreakToken object , the append to the pattern's array
				 */
				BreakPattern bpPattern = new BreakPattern(listSyllable.ToArray());
				if ( stsDestDB_Ref.addPattern(bpPattern) != 0 )
					return -1;
			}
			catch ( ArgumentException ex)
			{
				Console.WriteLine("SegmentationTrainSet::jsonParserGetPhase() - "+ex.Message);
				return -1;
			}
			return 0;
		}
	}
}
