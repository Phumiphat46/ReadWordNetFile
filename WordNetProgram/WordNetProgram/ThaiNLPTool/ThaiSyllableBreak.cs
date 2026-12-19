using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;

/// <permission cref="https://wwww.cdti.ac.th">Chitralada Technology Institute
/// The person who associated a work with this deed has dedicated the work to the public
/// domain by waiving all of his or her rights to the work worldwide under copyright law,
/// including all related and neighboring rights, to the extent allowed by law.
/// You can copy, modify, distribute and perform the work, even for commercial purposes.
/// </permission>
/// <remarks>
/// 1 2024-05-01 Sarayut Chaisuriya Create on c#
/// </remarks>
/// 

namespace ThaiNLPTool
{
    class ThaiSyllableBreak
    {
        public string strResultMessage = "";
        public string strRuleCode = "";
        private CanMix canmix = new CanMix();
		public JsonConfiguration ycmConfig;
		private static string strHomePath="";
        private List<string> lstBreakBefore=new List<string>();
        private List<string> lstBreakAfter=new List<string>();
        private Dictionary<string, int> dicBreakBetween=new Dictionary<string, int>();
        private Dictionary<string, int> dicUnbreakBetween=new Dictionary<string, int>();
        public ThaiSyllableBreak()
        {
            try
            {
			    ycmConfig = new JsonConfiguration("ThaiNLPTool", "appsetting.json", "ThaiNLPTool", "Json Configuration");
			    strHomePath = ycmConfig.Get("HomePath");
                string strFilePath = Path.Combine(strHomePath, "dict", "tsbk.beforeDict.utf8.txt");
                loadBreakAssistantWordlist(ref lstBreakBefore, strFilePath);
                strFilePath = Path.Combine(strHomePath, "dict", "tsbk.afterDict.utf8.txt");
                loadBreakAssistantWordlist(ref lstBreakAfter, strFilePath);
                strFilePath = Path.Combine(strHomePath, "dict", "tsbk.betweenDict.utf8.txt");
                loadBreakAssistantDictionary(ref dicBreakBetween, strFilePath);
                strFilePath = Path.Combine(strHomePath, "dict", "tsbk.unbreak.betweenDict.utf8.txt");
                loadBreakAssistantDictionary(ref dicUnbreakBetween, strFilePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: ThaiSyllableBreak::constructor - " + ex.Message);
            }
        }
        private int loadBreakAssistantDictionary(ref Dictionary<string, int> dict, string strPath)
        {
            try
            {
                int iLineNo=1;

				foreach (string strLine in System.IO.File.ReadLines(strPath))
				{
                    if ( strLine[0] == '#' )
/*                 ^<--*/ continue;
                    string[] strWords = strLine.Split(',');
                    if ( strWords.Length != 2 )
                    {
                        Console.WriteLine("Dict format problem line:["+strLine+ "]");
                        continue;
                    }
                    if ( strWords[0].Length<=0 )
                    {
                        Console.WriteLine("Dict format problem line:["+strLine+ "], 1st part empty.");
                        continue;
                    }
                    if ( strWords[1].Length<=0 )
                    {
                        Console.WriteLine("Dict format problem line:["+strLine+ "], 2nd part empty.");
                        continue;
                    }
                    int iBreakPosition = strWords[0].Length - 1;
                    string strPattern=strWords[0]+strWords[1];
                    if ( dict.ContainsKey(strPattern) )
                    {
                        Console.WriteLine("Warning: skip dupplicate entry {0} at line {1} in {2}", strPattern, iLineNo, strPath);
                    }
                    else
                    {
                        dict.Add(strPattern, iBreakPosition);
//                        Console.WriteLine("Dict Entry text[{1}], position{0}", iBreakPosition, strWords[0]+strWords[1]);
                    }
                    iLineNo++;
				}
            }
			catch (System.IO.FileNotFoundException ex1)
			{
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantDictionary - File Not found:"+ex1.Message);
				return -1;
			}
			catch (System.IO.DirectoryNotFoundException ex2)
			{
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantDictionary- Directory Not found:"+ex2.Message);
				return -1;
			}
			catch (System.UnauthorizedAccessException ex3)
			{
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantDictionary - Unauthorized Access:"+ex3.Message);
				return -1;
			}
            catch (ArgumentException ex4)
            {
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantDictionary - "+ex4.Message);
				return -1;
            }
            return 0;
        }
        private int loadBreakAssistantWordlist(ref List<string> lstDict, string strPath)
        {
            try
            {

				foreach (string strLine in System.IO.File.ReadLines(strPath))
				{
                    if ( strLine[0] == '#' )
/*                 ^<--*/ continue;
//                    Console.WriteLine("Dict line:["+strLine+ "]");
					lstDict.Add(strLine.Trim());
				}
            }
			catch (System.IO.FileNotFoundException ex1)
			{
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantWordlist - File Not found:"+ex1.Message);
				return -1;
			}
			catch (System.IO.DirectoryNotFoundException ex2)
			{
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantWordlist- Directory Not found:"+ex2.Message);
				return -1;
			}
			catch (System.UnauthorizedAccessException ex3)
			{
				Console.WriteLine("ThaiSyllableBreak::loadBreakAssistantWordlist - Unauthorized Access:"+ex3.Message);
				return -1;
			}
            return 0;
        }
        public void ResetMessage()
        {
            strResultMessage = "";
            strRuleCode = "";
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        //                                                Break rules                                                   ///
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        public int BreakRule_Simple(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx == -1 )
               ||   ( iCurrIdx == iInputLen-1 )
               )
            {
                strResultMessage = "การตรวจสอบแบบง่าย";
                strRuleCode = "SIMPLE";
                return +1;
            }
            return 0;
        }
        /// <summary>
        /// break rule - Berween Dictionary
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_DictBetween(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            foreach ( KeyValuePair<string, int> dictEntry in dicBreakBetween )
            {
                int iCompareLen = dictEntry.Key.Length;
                int iBegPos = iCurrIdx - dictEntry.Value;
                int iEndPos = iBegPos + dictEntry.Key.Length - 1;
                if (    ( iBegPos > iPreBreak )
                   &&   ( iEndPos < iInputLen )
                   )
                {
                    if ( string.Compare(strInput, iBegPos, dictEntry.Key, 0, iCompareLen) == 0 )
                    {
                        strResultMessage = "พจนานุกรม-ห้ามตัด:" + dictEntry.Key;
                        strRuleCode = "DICT-BETWEEN";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// break rule - Fefore Dictionary
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_DictBefore(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            foreach ( string strWord in lstBreakBefore )
            {
                int iCompareLen = strWord.Length;
                if ( iCurrIdx+iCompareLen+1 <= iInputLen )
                {
                    if ( string.Compare(strInput, iCurrIdx+1, strWord, 0, iCompareLen) == 0 )
                    {
                        strResultMessage = "พจนานุกรม-ข้างหน้า:" + strWord;
                        strRuleCode = "DICT-BEFORE";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// break rule - After Dictionary
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_DictAfter(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            foreach ( string strWord in lstBreakAfter )
            {
                int iCompareLen = strWord.Length;
                if ( iPreBreak+iCompareLen <= iCurrIdx )
                {
                    if ( string.Compare(strInput, iCurrIdx-iCompareLen+1, strWord, 0, iCompareLen) == 0 )
                    {
                        strResultMessage = "พจนานุกรม-ข้างหลัง:" + strWord;
                        strRuleCode = "DICT-AFTER";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// break rule - Following vowel
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_FollowingVowel(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (   ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_A ) 
                || ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AM )
                )
            {  /* [...]ะ^[...] [...]ำ^[...] แต่ไม่รวม [เครา]ะห์ [บัณเฑา]ะห์
                  0 sara-a, sara-am อะ,อำ
                  กฎนี้รวมกรณี มีวรรณยุกต์ ซึ่งเขียนก่อนสระอำ 
                  */
                strResultMessage = "สระตาม 1: [...]ะ^[...] [...]ำ^[...] แต่ไม่รวม [เครา]ะห์ [บัณเฑา]ะห์";
                strRuleCode = "FV01";
                return +1;
            }
            if (    (iCurrIdx + 1 < iInputLen)
                &&  (iCurrIdx - 1 > iPreBreak)
               )
            {   /* Gaurd protection */
                if (    ( ctInput_arr[iCurrIdx - 1].IsConsonant() )
                    &&  ( ctInput_arr[iCurrIdx].isFollowingVowel() )
                    &&  ( ctInput_arr[iCurrIdx + 1].IsConsonant() )
                   )
                { /* 
            	     -1	Consonant
            	      0	Following Vowel
	                 +1	Consonant
                     */
                    if (  ! ctInput_arr[iCurrIdx+1].IsSpellingConsonant() )
                    { /*
		                 -1	Consonant
		                  0	Following Vowel
		                 +1	Consonant , not spelling consonant
                         */
                        strResultMessage = "สระตาม 2: กา^ฉ กิ^ห กำ^ฮ";
                        strRuleCode = "FV02";
                        return +1;
                    }
                }
                if (
                        (   ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_I )
                        ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_II )
                        ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_U )
                        ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_UU )
                        ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_UE )
                        )
                    &&  ( ctInput_arr[iCurrIdx].IsToneMark() )
                    &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                {  /*
	                 -1	Following Vowel: อิ อี อึ อุ อู
	                  0	tonemark
	                 +1	oang
                        ยังเข้ามาไม่ถึง โดน CCV02 แย่งไปก่อน
                     */
                    strResultMessage = "สระตาม 6.1: กี่^อ กิ่อ กึ่อ กุ่อ";
                    strRuleCode = "FV06.1";
                    return +1;
                }
                if ( 
                        ( ctInput_arr[iCurrIdx-1].IsToneMark() )
                    &&  (   ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_A )
                        ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AA )
                        ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AM )
                        )
                    &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                {  /*
	                 -1	tonemark
	                  0	Following Vowel: sara-am, sara-aa, sara-a
	                 +1	oang 
                     */
                    strResultMessage = "สระตาม 6.2: ก่ำ^อ ก่า^อ ก้ะอ";
                    strRuleCode = "FV06.2";
                    return +1;
                }
            }
            if (    (iCurrIdx + 1 < iInputLen)
                &&  (iCurrIdx - 2 == iPreBreak) /* at head of the phase */
                &&  ( ctInput_arr[iCurrIdx-1].IsConsonant() )
                &&  ( ctInput_arr[iCurrIdx].isFollowingVowel() )
                &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                &&  ( ! canmix.evaluate(strInput[iCurrIdx-1], strInput[iCurrIdx+1]) )
               )
            {  /*
 		         -2	PreBreak ^^^
		         -1	Consonant
		          0	Following Vowel
		         +1	Consonant , can't mix with -1
                */
                strResultMessage = "สระตาม 3: <<ขา^ข <<ขิ^ฒ";
                strRuleCode = "FV03";
                return +1;
            }
            if (    (iCurrIdx + 1 < iInputLen)
                &&  (iCurrIdx - 3 == iPreBreak) /* at head of the phase */
                &&  ( ctInput_arr[iCurrIdx-2].IsConsonant() )
                &&  ( ctInput_arr[iCurrIdx-1].IsConsonant() )
                &&  ( ctInput_arr[iCurrIdx].isFollowingVowel() )
                &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                &&  ( ThaiClass.canCombine(strInput[iCurrIdx-2], strInput[iCurrIdx-1], ctInput_arr[iCurrIdx-1] ))
                &&  ( ! canmix.evaluate(strInput[iCurrIdx-2], strInput[iCurrIdx+1]) )
                &&  ( ! canmix.evaluate(strInput[iCurrIdx-1], strInput[iCurrIdx+1]) )
               )
            {  /*
 		         -3	PreBreak ^^^
		         -2	Consonant can combine with -1
		         -1	Consonant
		          0	Following Vowel
		         +1	Consonant can't mix with -2 &-1
                */
                strResultMessage = "สระตาม 4: <<ขลา^ฒ <<บรา^ข";
                strRuleCode = "FV04";
                return +1;
            }
            if (    (iCurrIdx + 1 < iInputLen)
                &&  (iCurrIdx > iPreBreak)
               )
            {   /* Gaurd protection */
                if (    
                       ( ctInput_arr[iCurrIdx].isFollowingVowel() )
                    && ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_SARA_UEE )
                    && ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                {  /* กิอ  กาอ  กำอ กุอ แต่ต้องไม่ใช่ คือ 
	                  0	Following Vowel not sera-uee
	                 +1	oang
                      @warning create new 2024-05-22, remove the old FV05
                     */
                    strResultMessage = "สระตาม 5: xา^อ xะ^อ xำ^อ xิ^อ";
                    strRuleCode = "FV05";
                    return +1;
                }
            }
            if (    (iCurrIdx + 1 < iInputLen)
                &&  (iCurrIdx - 2 > iPreBreak)
               )
            {   /* Gaurd protection */
                if (
                        ( ctInput_arr[iCurrIdx-2].IsConsonant() )
                    &&  ( ctInput_arr[iCurrIdx-1].IsToneMark() )
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AA )
                    &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                    &&  (   ( ! canmix.evaluate(strInput[iCurrIdx-2], strInput[iCurrIdx+1]) )
                        ||  ( ! ctInput_arr[iCurrIdx+1].IsSpellingConsonant() )         /* canMix น่าจะ cover กรณี non-spelling consonant แล้ว แต่ใส่ไว้ก็ได้ */
                        )
                   )
                {  /* น่าจะเฉพาะกรณี สระอา ส่วน อำ อะ ไม่น่ามาถึงตรงนี้
	                 -2	Consonant
	                 -1	tonemark
	                  0	Following Vowel
	                 +1	Consonant can't mix with -2 or non-spelling consonant
                     */
                    strResultMessage = "สระตาม 7.1: ข่ำ^ข ช่า^ข ก่าฉ ก่าฮ";
                    strRuleCode = "FV07.1";
                    return +1;
                }
                if (
                        ( ctInput_arr[iCurrIdx-2].IsConsonant() )
                    &&  (   ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_I )
                        ||  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_II )
                        ||  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_U )
                        ||  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UU )
                        ||  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UE )
                        )
                    &&  ( ctInput_arr[iCurrIdx].IsToneMark() )
                    &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                    &&  ( ! canmix.evaluate(strInput[iCurrIdx-2], strInput[iCurrIdx+1]) )
                        )
                {  /*
	                 -2	Consonant
	                 -1	Following Vowel
	                  0	tonemark
	                 +1	Consonant can't mix with -2 
                     */
                    strResultMessage = "สระตาม 7.2: ขิ่^ข ชี่^ข กุ่ฉ กู่ฮ";
                    strRuleCode = "FV07.2";
                    return +1;
                }
            }
            /*
              * remove FV08 and FV09 Sarayut Chaisuriya, 2024-05-14 , to complicate & not work
              */
            return 0;
        }
        /// <summary>
        /// break rule - 2 Ro_RUA ร หัน
        /// @todo need test
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_2RoRua(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx-2 > iPreBreak )    
                &&  ( iCurrIdx+2 < iInputLen )
               )
            {   /* Gaurd protection */
                if (    ( ctInput_arr[iCurrIdx-2].IsConsonant() )
                    &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                    &&  ( strInput[iCurrIdx+2] != ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                    &&  ( ! canmix.evaluate(strInput[iCurrIdx-2], strInput[iCurrIdx+1]) )
                   )
                {   /* พรร^ฉา วรร^ขก
	                    -2	consonant
	                    -1	rorua
	                    0	rorua
	                    +1	consonant, can't mix with -2, not karan
                        */
                    strResultMessage = "ร หัน 1: กรร^ข พรร^ธ";
                    strRuleCode = "RR01";
                    return +1;                   
                }
            }
            if (    ( iCurrIdx-3 > iPreBreak )    
                &&  ( iCurrIdx < iInputLen )
               )
            {   /* Gaurd protection */
                if (
                        ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( ctInput_arr[iCurrIdx-1].IsConsonant() )
                    &&  ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                   )
                {  /*
	                 -3	rorua
	                 -2	rorua
	                 -1	consonant
	                  0	thanthakat
                     */
                    strResultMessage = "ร หัน 2: xรรก์^x xรรธ์^x";
                    strRuleCode = "RR02";
                    return +1;                   
                }
                if (
                        ( ctInput_arr[iCurrIdx-3].IsConsonant() )
                    &&  ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_NO_NEN )
                    )
                {  /*
	                 -3	consonant
	                 -2	rorua
	                 -1	rorua
	                  0	no-nen
                     */
                    strResultMessage = "ร หัน 4: กรรณ^ หรรณ^";
                    strRuleCode = "RR04";
                    return +1;                   
                }
            }
            if (    ( iCurrIdx > iPreBreak )    
                &&  ( iCurrIdx+4 < iInputLen )
               )
            {   /* Gaurd protection */
                if (
                        ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                    &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx+3] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx+4] != ThaiClass.THAI_CHARACTER_NO_NEN )
                    )
                {   /*
	                  0	all
	                 +1	consonant
	                 +2	rorua
	                 +3	rorua
	                 +4	no-nen
	                 */
                    strResultMessage = "ร หัน 3: x^กรรณ x^หรรณ";
                    strRuleCode = "RR03";
                    return +1;                   
                }
            }
            return 0;
        }
        /// <summary>
        /// break rule - leading vowel
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_LeadingVowel(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    (iCurrIdx + 1 < iInputLen)
                &&  (iCurrIdx > iPreBreak)
               )
            {
                /*
				 *  0	all
				 * +1	Leading Vowel or LU
				 *    เช่น กไก  กเน
				 */
                if (    (ctInput_arr[iCurrIdx + 1].IsLeadingVowel())
                   ||   (strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_LU)
                   )
                {
                    strResultMessage = "สระนำ#1 ก^เ ข^โ ง^ใ";
                    strRuleCode = "LV01";
                    return +1;
                }
            }
            if ((iCurrIdx + 1 < iInputLen)
                && (iCurrIdx - 1 > iPreBreak)
                )
            {   /*
				* -1	Leading Vowel
				*  0	consonant
				* +1	consonant(not SpellingConsonant )
				*/
                if (
                        (ctInput_arr[iCurrIdx - 1].IsLeadingVowel())
                    && (ctInput_arr[iCurrIdx].IsConsonant())
                    && (ctInput_arr[iCurrIdx + 1].IsConsonant())
                    && ((!ctInput_arr[iCurrIdx + 1].IsSpellingConsonant())
                        || (!canmix.evaluate(strInput[iCurrIdx], strInput[iCurrIdx + 1]))
                        )
                    )
                {
                    strResultMessage = "สระนำ#2: เก^ห ไก^ฮ";
                    strRuleCode = "LV02";
                    return +1;
                }
            }
            if ((iCurrIdx + 1 < iInputLen)
                && (iCurrIdx - 2 > iPreBreak)
            )
            {
                /*
                *		-2	Leading Vowel
                *		-1	consonant
                *		0	tonemark
                *		+1	consonant(not SpellingConsonant)
                *		or -1,+1 can't Use Leading Consonant
                */
                if (ctInput_arr[iCurrIdx - 2].IsLeadingVowel()
                && ctInput_arr[iCurrIdx - 1].IsConsonant()
                && ctInput_arr[iCurrIdx].IsToneMark()
                && ctInput_arr[iCurrIdx + 1].IsConsonant()
                && ((!ctInput_arr[iCurrIdx + 1].IsSpellingConsonant())
                    || (!canmix.evaluate(strInput[iCurrIdx - 1], strInput[iCurrIdx + 1]))
                    )
                )

                {
                    strResultMessage = "สระนำ#3: เท่^ฮก ไข่^ข";
                    strRuleCode = "LV03";
                    return +1;
                }
            }
            if ((iCurrIdx + 3 < iInputLen)
                && (iCurrIdx - 1 > iPreBreak)
            )
            {
                // REQUIRED PRACTICLE EXAMPLE LV04
                if (ctInput_arr[iCurrIdx - 1].IsLeadingVowel()
                   && ctInput_arr[iCurrIdx].IsConsonant()
                   && ctInput_arr[iCurrIdx + 1].IsConsonant()
                   && ctInput_arr[iCurrIdx + 2].IsConsonant()
                   && iInputLen - 1 == iCurrIdx + 3
                   && (!ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx + 1], ctInput_arr[iCurrIdx + 1]) )
                   && (!canmix.evaluate(strInput[iCurrIdx], strInput[iCurrIdx + 1]))
                   && (!ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx + 1]))
                   && (!ThaiClass.canCombine(strInput[iCurrIdx + 1], strInput[iCurrIdx + 2], ctInput_arr[iCurrIdx + 2]) )
                   && (!ThaiClass.CanBe2ndSpellingConsonant(strInput[iCurrIdx + 2]))
                    )
                // เขขก

                {
                    strResultMessage = "สระนำ#4: เข^ชงา";
                    strRuleCode = "LV04";
                    return +1;
                }
            }
            if (iCurrIdx - 1 > iPreBreak)
            {
                /* แปย	สระแอ ไม่มีแม่ เกย
                 * -1	sara-EA
                 * 0	consonant
                 * +1	yoyak
                 */
                if (strInput[iCurrIdx - 1] == ThaiClass.THAI_CHARACTER_SARA_AE
                    && ctInput_arr[iCurrIdx].IsConsonant()
                    && strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_YO_YAK)

                {
                    strResultMessage = "สระนำ#5: แป^ยอ";
                    strRuleCode = "LV05";
                    return +1;
                }
            }
            if ((iCurrIdx + 1 < iInputLen)
                 && (iCurrIdx - 2 > iPreBreak)
             )
            {
                /* แป้ย	สระแอ ไม่มีแม่ เกย
                 * -2	sara-EA
                 * -1	consonant
                 * 0	tonemark
                 * +1	yoyak
                 */
                if (strInput[iCurrIdx - 2] == ThaiClass.THAI_CHARACTER_SARA_AE
                    && ctInput_arr[iCurrIdx - 1].IsConsonant()
                    && ctInput_arr[iCurrIdx].IsToneMark()
                    && strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_YO_YAK)
                {
                    strResultMessage = "สระนำ#6: แป้^ยอ";
                    strRuleCode = "LV06";
                    return +1;
                }
            }
            if ((iCurrIdx + 1 < iInputLen)
              && (iCurrIdx - 1 > iPreBreak)
                 )
            {
                /* โกอ	สระโอ ตามด้วย อ ไม่ได้
                 * -1	sara-O
                 * 0	consonant
                 * +1	o-ang
                 */
                if (strInput[iCurrIdx - 1] == ThaiClass.THAI_CHARACTER_SARA_O
                    && ctInput_arr[iCurrIdx].IsConsonant()
                    && strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_O_ANG)
                {
                    strResultMessage = "สระนำ#7: โก^อ";
                    strRuleCode = "LV07";
                    return +1;
                }
            }
            if ((iCurrIdx + 1 < iInputLen)
         && (iCurrIdx - 2 > iPreBreak)
            )
            {
                /* โก้อ	สระโอ ตามด้วย อ ไม่ได้
                 * -1	sara-o
                 *  0	consonant
                 * +1	tonemark
                 * +2	o-ang
                 */
                if (strInput[iCurrIdx - 2] == ThaiClass.THAI_CHARACTER_SARA_O
                    && ctInput_arr[iCurrIdx - 1].IsConsonant()
                    && ctInput_arr[iCurrIdx].IsToneMark()
                    && strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_O_ANG)
                {
                    strResultMessage = "สระนำ#8: โก้^อ";
                    strRuleCode = "LV08";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// break rule for mix thai char and digit
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_Mix(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    (iCurrIdx + 1 < iInputLen)
               &&   (iCurrIdx > iPreBreak)
               )
            {	CharType ctCurrent=ctInput_arr[iCurrIdx];
				CharType ctNext=ctInput_arr[iCurrIdx+1];
                if (    (  ctCurrent.IsConsonant()
                        || ctCurrent.IsVowel()
                        || ctCurrent.IsToneMark()
                        )
                   &&   (   ctNext.IsDigit()
                        ||  ctNext.IsSymbol()
                        )
                   )
                {   /*
                      0  Thai consonant or thai vowel or thai tonemark
                     +1  Digit or symbol
                     */
                    strResultMessage = "อักขระผสม 1.1: มีพยัญชนะ/สระ/วรรณยุกต์ ปนกับ ตัวเลข/เครื่องหมายพิเศษ";
                    strRuleCode = "MIX1.1";
                    return +1;
                }
                if (    
                        (   ctCurrent.IsDigit()
                        ||  ctCurrent.IsSymbol()
                        ||  ctCurrent.IsSpace()
                        )
                    &&
                        (  ctNext.IsConsonant()
                        || ctNext.IsVowel()
                        || ctNext.IsToneMark()
                        )
                   )
                {   /*
                     0  Digit/symbol/space
                    +1  consonant/Vowel/Tonemark
                    */
                    strResultMessage = "อักขระผสม 1.2: มีพยัญชนะ/สระ/วรรณยุกต์ ปนกับ ตัวเลข/เครื่องหมายพิเศษ";
                    strRuleCode = "MIX1.2";
                    return +1;
                }
                if (   ctCurrent.IsThai()
                    &&  ctNext.IsEn()
                    )
                {   /*
                     0  Thai
                    +1  En
                    */
                    strResultMessage = "อักขระผสม 2.1: มีทั้งไทยและอังกฤษ";
                    strRuleCode = "MIX2.1";
                    return +1;
                }
                else if (   ctCurrent.IsEn()
                        &&  ctNext.IsThai()
                        )
                {   /*
                     0  En
                    +1  Thai
                    */
                    strResultMessage = "อักขระผสม 2.2: มีทั้งไทยและอังกฤษ";
                    strRuleCode = "MIX2.2";
                    return +1;
                }
            }
            return 0;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_CVCV(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (iCurrIdx + 2 < iInputLen)
            {
                /* BASE RULE level 1
	            * +1	consonant
	            * +2	FollowingVowel or ToneMark or Mai-TaiKhu
	            */
                if (ctInput_arr[iCurrIdx + 1].IsConsonant()
                    && (
                        ctInput_arr[iCurrIdx + 2].isFollowingVowel()
                        || ctInput_arr[iCurrIdx + 2].IsToneMark()
                        || strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU
                       )
                  )
                {
                    // prevent case "ธาตุ" "ธาติ"
                    if (strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_TO_TAO
                        && (strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_SARA_U
                        || strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_SARA_I
                        ))
                    {
                        return 0;
                    }
                    if (iCurrIdx - 1 > iPreBreak)
                    {
                        // prevent case "ภูมิ"
                        if (strInput[iCurrIdx - 1] == ThaiClass.THAI_CHARACTER_PHO_SAMPHAO
                            && strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_UU
                            && strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_MO_MA
                            && strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_SARA_I
                         )
                            return 0;
                        /* RULE 1 @ CHANGED
                        * -1	consonant
                        *  0	FollowingVowel, Not MaiHanakat
                        *
                        * +1	consonant
                        * +2	FollowingVowel or ToneMark or Mai-TaiKhu
                        */
                        if (    ctInput_arr[iCurrIdx - 1].IsConsonant()
                            &&  strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_MAI_HANAKAT
                            && ctInput_arr[iCurrIdx].isFollowingVowel()
                           )
                        {
                            strResultMessage = "กาขา#1: กาขา กาก็ กาก่";
                            strRuleCode = "CVCV01";
                            return +1;
                        }
                        /* RULE 3
                            * -1	consonant
                            *  0	oang
                            * +1	not yoyak
                            *
                            * +1	consonant
                            * +2	FollowingVowel or ToneMark or Mai-TaiKhu
                            */
                        if (ctInput_arr[iCurrIdx - 1].IsConsonant()
                            && strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG
                            && strInput[iCurrIdx + 1] != ThaiClass.THAI_CHARACTER_YO_YAK)
                        {
                            strResultMessage = "กาขา#3: กองอ คอกอ";
                            strRuleCode = "CVCV02";
                            return +1;
                        }
                    }
                    if ((iCurrIdx - 2 > iPreBreak))
                    {
                        /* RULE 2
                        * -2	consonant
                        * -1	Following Vowel | Tonemark
                        *  0	Tonemark | Following Vowel
                        *
                        * +1	consonant
                        * +2	FollowingVowel or ToneMark or Mai-TaiKhu
                        */
                        if (ctInput_arr[iCurrIdx - 2].IsConsonant()
                        && (ctInput_arr[iCurrIdx - 1].isFollowingVowel() || ctInput_arr[iCurrIdx - 1].IsToneMark())
                        && (ctInput_arr[iCurrIdx].isFollowingVowel() || ctInput_arr[iCurrIdx].IsToneMark()))
                        {
                            strResultMessage = "กาขา#2: ก่าขา ก่าก็ ก่าก่";
                            strRuleCode = "CVCV03";
                            return +1;
                        }
                    }
                }
            }
            return 0;

        }
        /// <summary>
        /// CFCC pattern    sample: ทังอง, ทังฮง
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_CFCC(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx - 2 > iPreBreak )
                &&  ( iCurrIdx + 1 < iInputLen )
                )
            {
                if (    ctInput_arr[iCurrIdx - 2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx - 1].isFollowingVowel()
                    &&  ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ctInput_arr[iCurrIdx + 1].IsConsonant()
                    )
                { /* Common criteria #1
	                -2	  consonant
	                -1	  following vowel
	                 0  consonant
	                +1  consonant
                    */
                    if (    ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                        &&  ( !ThaiClass.CanBe2ndSpellingConsonant(strInput[iCurrIdx+1]) )
                       )
                    { /* Ref old CFCC01 
	                     2	consonant ก
	                    -1	following vowel, mai-hanakat กา กั
	                     0	consonant ก
	                    +1	consonant, not canBe2ndSpellingCononant ก ช
                          verify sarayut 2024-05-13
                         */
                        strResultMessage = "กักก#1: กักก กักช";
                        strRuleCode = "CFCC01";
                        return +1;
                    }
                }
            }
            if (    ( iCurrIdx - 3 > iPreBreak )
                &&  ( iCurrIdx + 1 < iInputLen )
                )
            {
                if (    ctInput_arr[iCurrIdx - 3].IsConsonant()
                    &&  (   ctInput_arr[iCurrIdx-2].isFollowingVowel()
                        ||  ctInput_arr[iCurrIdx-2].IsToneMark()
                        )
                    &&  (   ctInput_arr[iCurrIdx-1].isFollowingVowel()
                        ||  ctInput_arr[iCurrIdx-1].IsToneMark()
                        )
                    &&  ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    )
                { /* Common criteria #2
	                -3	 consonant
	                -2	 following vowel | tonemark
	                -1	 tonemark | following vowel
	                 0 consonant
	                +1	 consonant
                   */
                    if ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                    { /* กั้กข ref old CFCC02
		                -3	 consonant
		                -2	 mai-hanakat
		                -1	 tonemark OR following vowel
		                 0 consonant
		                +1	 consonant
                          verify sarayut 2024-05-13
                         */
                        strResultMessage = "กักก#2: กั้ก^ข";
                        strRuleCode = "CFCC02";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// CFTC pattern
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_CFTC(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx - 2 > iPreBreak )
                &&  ( iCurrIdx + 1 < iInputLen )
                )
            {
                if (    ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-1].isFollowingVowel()
                    &&  ctInput_arr[iCurrIdx].IsToneMark()
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    )
                {
                    /* base condition
	                -2 consonant
	                -1	 following vowel
	                 0	 tonemark 
	                +1 consonant
                   */
                    if (    ctInput_arr[iCurrIdx-2].IsLowConsonant()
                        &&  ThaiClass.IsShortVowel(strInput[iCurrIdx-1]) 
                        &&  (   strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_MAI_EK )
                        &&  ThaiClass.IsDeadSyllableConsonant(strInput[iCurrIdx+1])
                       )
                    { /*  ทิ้งขว้าง - ไตรยางศ์: อักษรต่ำ คำตาย สระเสียงสั้น ผันได้ 2 เสียงอาทิ คะ(รูปสามัญ-เสียงตรี) ค่ะ(รูปเอก-เสียงโท), ref old CFCC03
                          งิ้กก ญิ้น มิ้ด
		                -2	 consonant                              base condition
                             อักษรต่ำ ง 
		                -1	 following vowel, short sound อั         base condition
		                 0	 tonemark                               base condition
                             mai tho, mai tri, mai chatawa
		                -1	 consonant กก กด กบ
                       */
                        strResultMessage = "มิ้ด#1: ทิ้^ด งิ๊^ด ญิ๋^บ มิ้ด";
                        strRuleCode = "CFTC01";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// CCV pattern
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_CCV(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx - 1 > iPreBreak )
                &&  ( iCurrIdx + 2 < iInputLen )
                )
            {
                /* Common criteria ref: old ccv01
                	 +2	FollowingVowel or tonemark or MaiTaiKhu
                  */
                if (    ( ctInput_arr[iCurrIdx + 2].isFollowingVowel() )
                    ||  ( ctInput_arr[iCurrIdx + 2].IsToneMark() )
                    ||  ( strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                   )
                {
                    if (    (    ( ctInput_arr[iCurrIdx - 1].isFollowingVowel() )
                            ||  ( ctInput_arr[iCurrIdx - 1].IsToneMark() )
                            ||  ( strInput[iCurrIdx - 1] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                            )
                        &&  ( ctInput_arr[iCurrIdx].IsConsonant() )
                        &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                        &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1])  )
                        &&  ( ! canmix.evaluate(strInput[iCurrIdx], strInput[iCurrIdx + 1]) )
                       )
                    {   /*  ากก
                		  -1	FollowingVowel or tonemark or MaiTaiKhu
		                   0	consonant
		                  +1	consonant (0 & +1 can't combine, can't mix)
		             
		                  +2	FollowingVowel or tonemark or MaiTaiKhu
		                 */
                        strResultMessage = "กสา#1: าก^สา ก่ก^สา ก็ก^สา าก^ส่อ ก่ก^ส่อ ก็ก^ส่อ าก^ก็ ก่ก^ก็ ก็ก^ก็";
                        strRuleCode = "CCV01";
                        return +1;
                    }
                }
            }
            if (    ( iCurrIdx > iPreBreak )
                &&  ( iCurrIdx + 2 < iInputLen )
                )
            {
                /* Common criteria
                	 +2	FollowingVowel or tonemark or MaiTaiKhu
                  */
                if (    ( ctInput_arr[iCurrIdx + 2].isFollowingVowel() )
                    ||  ( ctInput_arr[iCurrIdx + 2].IsToneMark() )
                    ||  ( strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                   )
                {
                    if (   (    ( ctInput_arr[iCurrIdx].IsConsonant() )
                            ||  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_RU )
                            )
                        &&  ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                        &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1] ) )
                        )
                    { /*
		                  0	consonant OR ru
		                 +1	consonant (0 & +1 can't combine)

		                 +2	FollowingVowel or tonemark or MaiTaiKhu
                         */
                        /*** gaurd protection for เกตุ เหตุ  **/
                        if (    ( iCurrIdx-1 > iPreBreak )
                            &&  ( strInput[iCurrIdx + 1] == ThaiClass.THAI_CHARACTER_TO_TAO )
                            &&  ( strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_SARA_U )
                            &&  ctInput_arr[iCurrIdx-1].IsLeadingVowel()
                           )    /* เกตุ */
                            return 0;
                        strResultMessage = "กสา#2: กสา ฤคา ฤท้า ฤก็";
                        strRuleCode = "CCV02";
                        return +1;
                    }
                }
            }
            if (    ( iCurrIdx - 1 >= iPreBreak )
                &&  ( iCurrIdx + 3 < iInputLen )
                )
            {  /*
	             -1   not leading vowel (new condition)
	              0	consonant, not o-ang,wowaen,yo-yak
	             +1	consonant, can't combine with 0 AND can't be leading consonant with 0 AND can't mix with 0
	             +2	consonant, can combine with +1
	             +3	FollowingVowel or tonemark
	             sample: มกรา
                 */
                if (    ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_O_ANG )
                    &&  ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_WO_WAEN )
                    &&  ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_YO_YAK )
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+2].IsConsonant()
                    &&  (   ctInput_arr[iCurrIdx+3].isFollowingVowel()
                        ||  ctInput_arr[iCurrIdx+3].IsToneMark()
                        )
                    &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1] ) )
                    &&  ( ! ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx+1]) )
                    &&  ( ! canmix.evaluate(strInput[iCurrIdx], strInput[iCurrIdx + 1]) )
                    &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx+1], strInput[iCurrIdx+2], ctInput_arr[iCurrIdx+2] ) )
                   )
                {   if (    ( iCurrIdx - 1 == iPreBreak )
                       ||   (   ( iCurrIdx - 1 > iPreBreak )
                            &&  ( ctInput_arr[iCurrIdx-1].IsLeadingVowel() )
                            )
                       )
                    {
                        strResultMessage = "กสา#3: ม^กรา";
                        strRuleCode = "CCV03";
                        return +1;
                    }
                }
            }
            if (    ( iCurrIdx > iPreBreak )
                &&  ( iCurrIdx + 3 < iInputLen )
                )
            {
                if (    (   ctInput_arr[iCurrIdx].IsConsonant()
                        ||  ctInput_arr[iCurrIdx].isFollowingVowel()
                        )
                    &&  ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    &&  ( strInput[iCurrIdx+1] != ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_RO_RUA )
                    &&  ( strInput[iCurrIdx+3] == ThaiClass.THAI_CHARACTER_RO_RUA )
                   )
                {  /*
                       0	consonant or following vowel(not mai-hanakat)
		             +1	consonant not rorua
                      +2	ro-rua
	                 +3	ro-rua
                     */
                    strResultMessage = "กสา#4: ม^กรร า^กรร";
                    strRuleCode = "CCV04";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_ToneMark(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            /*
            * -2	Leading vowel
            * -1	Consonant
            *  0	tonemark
            */

            if (    ( iCurrIdx - 2 > iPreBreak )
               &&   ( iCurrIdx + 2 < iInputLen )
               )
            {
                if (ctInput_arr[iCurrIdx - 2].IsLeadingVowel()
                    && ctInput_arr[iCurrIdx - 1].IsConsonant()
                    && ctInput_arr[iCurrIdx].IsToneMark()
                    && ctInput_arr[iCurrIdx + 1].IsConsonant()
                    && (ctInput_arr[iCurrIdx + 2].isFollowingVowel()
                    || ctInput_arr[iCurrIdx + 2].IsToneMark()
                    || strInput[iCurrIdx + 2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU
                    ))
                {
                    strResultMessage = "วรรณยุกต์#1: เท่ย์ เล้กา เฟ้ห้า เฟ้ก็";
                    strRuleCode = "TM01";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// ไม้ไต่คู้
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_MaiTaikhu(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            /*
	        *	RULE 1 - ก็
	        *  -2  not sara-E/EA
	        *	-1	kokai
	        *	 0	mai-taikhu
	        */
            if (iCurrIdx - 2 > iPreBreak)
            {
                if (    ( strInput[iCurrIdx - 2] != ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ( strInput[iCurrIdx - 2] != ThaiClass.THAI_CHARACTER_SARA_AE )
                    &&  ( strInput[iCurrIdx - 1] == ThaiClass.THAI_CHARACTER_KO_KAI )
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                    )
                {
                    strResultMessage = "ไม้ไต่คู้#1: ก็";
                    strRuleCode = "MTK01";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// ไม้หันอากาศ
        /// </summary>
        /// <remarks>
        ///  -2	                 Mai-hanakat
        ///  -1	Mai-Hanakat      tonemark
        ///   0	consonant	        consonant
        ///  +1	consonant		    consonant
        ///  +2	followingvowel   followingvowel
        /// </remarks>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_MaiHanakat(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if ( iCurrIdx + 2 < iInputLen )
            {
                if (    ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    &&  (   ctInput_arr[iCurrIdx+2].isFollowingVowel()
                        ||  ctInput_arr[iCurrIdx+2].IsToneMark()
                        ||  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                        )
                   )
                {   /* guard conditions */
                    /*
                       0	consonant
	                  +1	consonant
	                  +2	following vowel OR tonemark OR mai-taikhu
	                  */
                    if (    ( iCurrIdx-1 > iPreBreak )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                       )
                    { /*
		                 -1	mai-hanakat
                          */
                        strResultMessage = "ไม้หันอากาศ#1: อัก^กั อั^กก่ อัก^ก็";
                        strRuleCode = "MHAK01";
                        return +1;
                    }
                    else if (   ( iCurrIdx-2 > iPreBreak )
                            &&  ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                            &&  ctInput_arr[iCurrIdx-1].IsToneMark()
                            )
                    { /*
		                 -2	mai-hanakat
		                 -1	tonemark
                         */
                        strResultMessage = "ไม้หันอากาศ#2: อั่ก^กั อั่^กก่ อั่ก^ก็";
                        strRuleCode = "MHAK02";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// การันต์
        /// </summary>
        /// <remarks>
        /// RULE 0,1
        /// -1	Sara I
        ///  0	Thantakhat	Thantakhat
        /// +1				consonant
        /// +2				FollowingVowel OR Tonemark OR MaiTaiKhu
        ///
        /// RULE 2
        ///  0	Thantakhat
        /// +1,2	combine consonant
        ///  3	following vowel OR tonemark OR MaiTaiKhu
        ///
        /// RULE 3
        ///  0	Thantakhat
        /// +1	o-ang, RU or LU, KhoKai, PhoPong
        ///
        /// RULE 4
        /// -1	following vowel
        ///  0	consonant
        /// +1	consonant, can't combine with 0, not o-ang,  wo-waen
        /// +2	consonant, canMix with 1
        /// +3	consonant
        /// +4	Thantakhat
        /// </remarks>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_Thanthakhat(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {

        	if ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
            {  /* Base condition
                 0  Thanthakhat 
                 */
                if (    ( iCurrIdx-1 > iPreBreak )
                    &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_I )
                    )
                {   /*
                        -1	sara I

                         0	Thantakhat      Base condition
	                   */
                    strResultMessage = "การันต์#1: ติ์^x ธิ์^x";
                    strRuleCode = "TK01";
                    return +1;
                }
                else if (   ( iCurrIdx+2 < iInputLen )
                        &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                        &&  (   ctInput_arr[iCurrIdx+2].isFollowingVowel()
                            ||  ctInput_arr[iCurrIdx+2].IsToneMark()
                            ||  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                            )
                        )
                {   /*
                        0  Thantakhat   Base condition

                       +1  consonant   
                       +2  FollowingVowel OR Tonemark OR MaiTaiKhu
	                   */
                    strResultMessage = "การันต์#2: ห์^ก่า ก์^ก่ ก์^ก็";
                    strRuleCode = "TK02";
                    return +1;
                }
                else if (   ( iCurrIdx+4 < iInputLen )
                        &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                        &&  ctInput_arr[iCurrIdx+2].IsConsonant()
                        &&  ctInput_arr[iCurrIdx+3].IsConsonant()
                        &&  ( strInput[iCurrIdx+4] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                        )
                {  /*
                       0  Thantakhat   Base condition

                       +1  consonant   
                       +2  consonant   
                       +3  consonant   
                       +4  thanthakhat
                     */
                    strResultMessage = "การันต์#3: ห์^กกก์ ห์^กรณ์ ท์นนท์ ";
                    strRuleCode = "TK03";
                    return +1;
                }
            }
            else if (   ( iCurrIdx-1 > iPreBreak )
                    &&  ( iCurrIdx+4 < iInputLen )
                    &&  ctInput_arr[iCurrIdx-1].isFollowingVowel()
                    &&  ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    &&  ( strInput[iCurrIdx+1] != ThaiClass.THAI_CHARACTER_O_ANG )
                    &&  ( strInput[iCurrIdx+1] != ThaiClass.THAI_CHARACTER_WO_WAEN )
                    &&  ctInput_arr[iCurrIdx+2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+3].IsConsonant()
                    &&  ( strInput[iCurrIdx+4] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                    &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1])  )
                    &&  ( ! ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx+1]) )
                    &&  ( canmix.evaluate(strInput[iCurrIdx+1], strInput[iCurrIdx + 2]) )

                    )
            {  /*
                    -1  Following vowel
                     0  consonant
                    +1  consonant, can't combine with 0, not o-ang, not wo-waen   
                    +2  consonant, can mix with 1
                    +3  consonant   
                    +4  thanthakhat
                    */
                strResultMessage = "การันต์#4: าข^ขลก์ าก^กรท์ าก^หมท์";
                strRuleCode = "TK04";
                return +1;
            }
            return 0;
        }
        /// <summary>
        /// พยัญชนะคู่
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_CC(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx - 1 == iPreBreak)
                &&  ( iCurrIdx + 1 < iInputLen )
               )
            {
                char cCurrent=strInput[iCurrIdx];
                char cNext=strInput[iCurrIdx+1];
                if (    ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant() 
                    )
                {   /* base condition
	                -1	preBreak
	                 0	Consonant
	                +1	Consonant
                        0,+1 can't combine AND can't mix
                    */
                    bool bCombineCurrAndNext=ThaiClass.canCombine(cCurrent, cNext, ctInput_arr[iCurrIdx+1]);
                    bool bCanMixCurrAndNext=canmix.evaluate(cCurrent, cNext);
                    if (    ( cNext != ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ( ! bCombineCurrAndNext  )
                        &&  ( ! bCanMixCurrAndNext )
                       ) 
                    {  /*
	                     -1	preBreak                            base condition
	                      0	Consonant                           base condition
	                     +1	Consonant                           base condition
                            not o-ang
	                        +0,+1 can't combine AND can't mix   base condition
	                    */
                        strResultMessage = "พยัญชนะ 2 ตัวติดกัน#1 ควบกล้ำไม่ได้ และผสมกันไม่ได้ ตัวหลังไม่ใช่ อ";
                        strRuleCode = "CC#01";
                        return +1;
                    }
                    if (    ( cCurrent != ThaiClass.THAI_CHARACTER_HO_HIP )
                        &&  ctInput_arr[iCurrIdx].IsHighConsonant()
                        &&  ctInput_arr[iCurrIdx+1].IsSingleConsonant()
                       )
                    {  /*  อักษรนำ (อักษรสูง+อักษรเดี่ยว) เช่น สวา สง่า ถนำ ฉลอง
	                     -1	preBreak                        base condition
	                      0	Consonant                       base condition
                            อักษรสูง, not ho-hip
	                     +1	Consonant                       base condition
                            อักษรเดี่ยว
	                     +0,+1 can't combine AND can't mix  base condition
	                    */
                        strResultMessage = "พยัญชนะ 2 ตัวติดกัน#1 ควบกล้ำไม่ได้ และผสมกันไม่ได้ อยู่ในรูปอักษรนำ อาทิ สง่า ถนำ ฉลอง";
                        strRuleCode = "CC#02";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ สระ Ai
        /// </summary>
        /// <remarks
        /// -1	sara-AI-maimalai
        ///  0	consonant
        /// +1	consonant, not yoyak, can't combine with 0
        /// </remark>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_SaraAi(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx - 1 > iPreBreak)
                &&  ( iCurrIdx + 1 < iInputLen )
                &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_AI_MAIMALAI )
                &&  ctInput_arr[iCurrIdx].IsConsonant()
                &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                &&  ( strInput[iCurrIdx+1] != ThaiClass.THAI_CHARACTER_YO_YAK )
                &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1])  )
                &&  ( ! ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx + 1]) )
               )
            {  /*
                -1   sara-AI-maimalai
                 0	   consonant
                +1	   consonant, not yoyak, can't combine with 0
                 */
                strResultMessage = "สระไอ#1 ไก^ก ไข^ข";
                strRuleCode = "AI01";
                return +1;
            }
            else if (   ( iCurrIdx - 2 > iPreBreak)
                    &&  (   ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_AI_MAIMALAI )
                         || ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_AI_MAIMUAN )
                        )
                    &&  ctInput_arr[iCurrIdx-1].IsConsonant()
                    &&  ctInput_arr[iCurrIdx].IsToneMark()
                   )
                {  /*
                    -2   sara-AI-maimalai or nau0naunyab
                    -1	   consonant
                     0	   tonemark
                     */
                    strResultMessage = "สระไอ#2 ไก่^ก ใช้^ก";
                    strRuleCode = "AI02";
                    return +1;
                }
            return 0;
        }
        /// <summary>
        /// use in FCCCF only, @todo ต้องการการอ้างอิง
        /// </summary>
        private static string strFCCCF="กขคฉชตทบพปสศ";
        /// <summary>
        /// รูปแบบ FCCCF, should be use after CCV
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_FCCCF(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx - 1 > iPreBreak)
                &&  ( iCurrIdx + 3 < iInputLen )
                &&  ctInput_arr[iCurrIdx-1].isFollowingVowel()
                &&  ctInput_arr[iCurrIdx].IsConsonant()
                &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                &&  ctInput_arr[iCurrIdx+2].IsConsonant()
                &&  ctInput_arr[iCurrIdx+3].isFollowingVowel()
               )
            {  /* Base rule#1
                 -1   Following vowel
                  0   consonant
                 +1   consonant
                 +2   consonant
                 +3   Following vowel
                 */
                if (    ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                    &&  ( ! ThaiClass.CanBe2ndSpellingConsonant(strInput[iCurrIdx+1]) )
                   )
                {  /* จรัลสนิท
                     -1   Following vowel    mai han akat
                      0   consonant
                     +1   consonant          can't be 2nd spellingConsonant    
                     +2   consonant
                     +3   Following vowel
                     */
                    strResultMessage = "รูปแบบ FCCCF#1 จรัล^ภรา";
                    strRuleCode = "FCCC1F";
                    return +1;
                }
            }
            if (    ( iCurrIdx - 2 > iPreBreak)
                &&  ( iCurrIdx + 2 < iInputLen )
                &&  ctInput_arr[iCurrIdx-2].isFollowingVowel()
                &&  ctInput_arr[iCurrIdx-1].IsConsonant()
                &&  ctInput_arr[iCurrIdx].IsConsonant()
                &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                &&  ctInput_arr[iCurrIdx+2].isFollowingVowel()
               )
            {  /* base rule#2
                 -2   Following vowel
                 -1   consonant
                  0   consonant
                 +1   consonant
                 +2   Following vowel
                 */
                if (    
                        (   
                            (   ( strFCCCF.Contains(strInput[iCurrIdx-1]) )
                            &&  ( strInput[iCurrIdx]==ThaiClass.THAI_CHARACTER_RO_RUA )
                            )
                       ||
                            (   ( strInput[iCurrIdx-1]==ThaiClass.THAI_CHARACTER_TO_THAHAN )
                            &&  ( strInput[iCurrIdx]==ThaiClass.THAI_CHARACTER_YO_YAK )
                            )
                        )
                    &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1])  )
                    &&  ( ! ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx + 1]) )
                    )
                {  /*                       ตัวอย่าง 1        ตัวอย่าง 2    ข้อกำหนดเพิ่ม
                     -2   Following vowel    อา อำ อิ อี         ท
                     -1   consonant         [กขคฉชตทบพปสศ]    ย 
                      0   consonant         ร                   
                     +1   consonant         ก                           can't combine with 0, can't use as leading consonant
                     +2   Following vowel   า
                     */
                    strResultMessage = "รูปแบบ FCCCF#2 วัชร^พา อัคร^มา วิทย^กา";
                    strRuleCode = "FCCCF2";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ สระ Ea
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_SaraEa(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            string strCheck_SaraEa="ญยอ";
            if ( iCurrIdx - 3 > iPreBreak)
            {
                if (
                        ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_II )
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_YO_YAK )
                   )
                {   /* Rule 1: เกีย^* ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
                        -3	sara-E
                        -2	consonant
                        -1  sara-II
                         0	yoyak
                        */
                    if ( iCurrIdx + 1 < iInputLen )
                    {
                        if (    ctInput_arr[iCurrIdx+1].IsConsonant()
                           &&   (   (! ctInput_arr[iCurrIdx+1].IsSpellingConsonant() )
                                ||  ( strCheck_SaraEa.Contains(strInput[iCurrIdx+1]) )
                                ||  ( ! canmix.evaluate(strInput[iCurrIdx-2], strInput[iCurrIdx + 1]) )
                                )
                           )
                        { /* rule 1.1: เกีย^ห เขีย^ข เกีย^ย เกีย^ญ เกีย^อ
                                testcase:   เกียหเขียขเกียยเกียญเกียอ
                             -3 sara-E
                             -2	consonant
                             -1  sara-II
                              0	yoyak

                             +1 consonant +
                                 >can't be spelling consonant OR
	                            >can't mix with -2, OR
	                            >yo-yak OR yo-ying OR o-ang
                            */
                            strResultMessage = "รูปแบบ สระเอีย: เกีย^ห เขีย^ข เกีย^ย เกีย^ญ เกีย^อ";
                            strRuleCode = "SARA_EA01";
                            return +1;
                        }
                    }
                }   // Base rule 1: เกีย^ vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv
                if ( iCurrIdx + 2 < iInputLen )
                {
                    if (
                            ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ctInput_arr[iCurrIdx-2].IsConsonant()
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_II )
                        &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_YO_YAK )
                        &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                       )
                    {  /* Base rule 2: เกีย^ก*  ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
                         -3 sara-E
                         -2 consonant
                         -1 sara-II
                          0 yoyak
                         +1 consonant
                         */
                        if (    ctInput_arr[iCurrIdx+2].isFollowingVowel()
                            ||  ctInput_arr[iCurrIdx+2].IsToneMark()
                            ||  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                           )
                        { /* Rule 2.1: เกีย^กา เกีย^ก่
                               same concepts with CFCF
                                testcase:   เกียกาเขียน่เอียก็ก
                              -3	sara-E
                              -2	consonant
                              -1  sara-II
                               0	yoyak
                              +1	consonant

                              +2	following vowel OR tonemark or Mai-TaiKhu
                             */
                            strResultMessage = "รูปแบบ สระเอีย: เกีย^กา เขีย^ก็ เอีย^บ่";
                            strRuleCode = "SARA_EA02";
                            return +1;
                        }
                    }   // rule 2: เกีย^ก* vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv
                }
            } 
            if ( iCurrIdx - 4 > iPreBreak)
            {
                if (
                        ( strInput[iCurrIdx-4] == ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ctInput_arr[iCurrIdx-3].IsConsonant()
                    &&  ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_II )
                    &&  ctInput_arr[iCurrIdx-1].IsToneMark()
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_YO_YAK )
                   )
                {   /* Rule 3: เกี้ย^  ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
                        -4	sara-E
                        -3	consonant
                        -2 sara-II
                        -1 tonemark
                         0 yoyak
                        */
                    if ( iCurrIdx + 1 < iInputLen )
                    {
                        if (    ctInput_arr[iCurrIdx+1].IsConsonant()
                           &&   (   (! ctInput_arr[iCurrIdx+1].IsSpellingConsonant() ) 
                                ||  ( strCheck_SaraEa.Contains(strInput[iCurrIdx+1]) )
                                ||  ( ! canmix.evaluate(strInput[iCurrIdx-3], strInput[iCurrIdx + 1]) ) 
                                )
                           )
                        { /* Rule 3.1: เกี่ย^ห เขี้ย^ข เกี่ย^ย เกี้ย^ญ เกี่ย^อ
                                testcase: เกี่ยหกเขี้ยขกเกี่ยยกเกี้ยญเกี่ยอก
                            -4	sara-E
                            -3	consonant
                            -2 sara-II
                            -1 tonemark
                             0 yoyak

                             +1 consonant
                                   can't be spelling consonant or
	                              can't mix with -2, or
	                              yo-yak or yo-ying or o-ang
                            */
                            strResultMessage = "รูปแบบ สระเอีย: เกี่ย^ห เขี้ย^ข เกี่ย^ย เกี้ย^ญ เกี่ย^อ";
                            strRuleCode = "SARA_EA03";
                            return +1;
                        }
                    }
                    if ( iCurrIdx + 2 < iInputLen )
                    {
                        if (    ctInput_arr[iCurrIdx+1].IsConsonant()
                            &&   ( ctInput_arr[iCurrIdx+2].isFollowingVowel()
                                ||  ctInput_arr[iCurrIdx+2].IsToneMark()
                                ||  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                                )
                            )
                        { /* Rule 3.2: เกี่ย^กา เขี้ย^ก้ก เกี่ย^ กะ เกี้ย^ก้ก เกี่ย^กา
                                 testcase: เกี่ยกาเขี้ยก้กเกี่ยกะเกี้ยก้กเกี่ยกา
                                -4	sara-E
                                -3	consonant
                                -2 sara-II
                                -1 tonemark
                                0 yoyak

                                +1 consonant
                                +2 Following vowel or tonemark or mai-taikhu
                                */
                            strResultMessage = "รูปแบบ สระเอีย: เกี่ย^หา เขี้ย^ข้ เกี่ย^ยะ เกี้ย^ญั เกี่ย^อา";
                            strRuleCode = "SARA_EA04";
                            return +1;
                        }
                    }
                } // Rule 3: เกี้ย^  vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ สระ Ao
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_SaraAo(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {  /* เกา
            -2	sara-E
            -1	consonant
             0	sara-AA
             */
            if ( iCurrIdx - 2 > iPreBreak)
            {
                if (    ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ctInput_arr[iCurrIdx-1].IsConsonant()
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AA )
                    )
                {
                    strResultMessage = "รูปแบบ สระเอา เกา^x เขา^x";
                    strRuleCode = "SARA_AO01";
                    return +1;
                }
            }
            if ( iCurrIdx -3 > iPreBreak)
            { /* เกรา^กก เทรา^กก
                 -3		sara-E
                 -2        consonant, can combine with -2
                 -1	    consonant, can combine with -1
                  0		sara-AA
                 */
                if (    ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-1].IsConsonant()
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AA )
                    &&  ( ThaiClass.canCombine(strInput[iCurrIdx-2], strInput[iCurrIdx-1], ctInput_arr[iCurrIdx-1])  )
                    )
                {
                    strResultMessage = "รูปแบบ สระเอา เกลา^x เขลา^x";
                    strRuleCode = "SARA_AO02";
                    return +1;
                }
                if (    ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-1].IsToneMark()
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AA )
                    )
                {   /*
                      -3	sara-E
                      -2	consonant
                      -1	tonemark
                       0	sara-AA
                     */
                    strResultMessage = "รูปแบบ สระเอา เก่า^x เข้า^x";
                    strRuleCode = "SARA_AO03";
                    return +1;
                }
            }
            if ( iCurrIdx -4 > iPreBreak)
            {
                if (    ( strInput[iCurrIdx-4] == ThaiClass.THAI_CHARACTER_SARA_E )
                    &&  ctInput_arr[iCurrIdx-3].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-1].IsToneMark()
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_AA )
                    &&  ( ThaiClass.canCombine(strInput[iCurrIdx-3], strInput[iCurrIdx-2], ctInput_arr[iCurrIdx-2])  )
                    )
                {   /*
                      -4	sara-E
                      -3	consonant
                      -2	consonant canCombine with -3
                      -1	tonemark
                       0	sara-AA
                     */
                    strResultMessage = "รูปแบบ สระเอา เคล้า^x เหร่า^x";
                    strRuleCode = "SARA_AO04";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ สระโอะ
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_SaraOo(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            ///<remarks>
            /// กรณี SARA_A05 เดิม ถูกตัดทิ้ง เพราะ ซึ่งกับกรณี Following Vowel
            ///</remarks>
            if ( iCurrIdx-2 > iPreBreak )
            {  
                if (    ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-1].IsToneMark()
                    &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG )
                    )
                { /* base rule ก้อ^xxx
                     -2	consonant
                     -1	tonemark
                      0	oang
                     */
                    if ( iCurrIdx + 2 < iInputLen )
                    {
                        if (
                                ctInput_arr[iCurrIdx+1].IsConsonant()
                            &&  (   ctInput_arr[iCurrIdx+2].IsToneMark()        // ก่อ^ก่
                                ||  ctInput_arr[iCurrIdx+2].isFollowingVowel()  // ก่อ^กา
                                ||  ( ! canmix.evaluate(strInput[iCurrIdx-2], strInput[iCurrIdx + 1]) ) // ข่อ^ข
                                )
                           )
                        { /*    sample: ก่อ^กา ก่อ^หา ก่อ^อา 
                             -2	consonant
                             -1	tonemark
                              0	oang
                       
                             +1	consonant, can't mix with -2 or non-spelling-consonant
                             +2	tonemark or following-vowel                       	    
                             */
                            strResultMessage = "รูปแบบ สระออ ก่อ^กา ก่อ^หา ก่อ^อา";
                            strRuleCode = "SARA_OO01";
                            return +1;
                        }
                    }
                }
                if ( iCurrIdx-3 > iPreBreak )
                {
                    if (    ctInput_arr[iCurrIdx-3].IsConsonant()
                        &&  ctInput_arr[iCurrIdx-2].IsToneMark()
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ctInput_arr[iCurrIdx].IsConsonant()
                       )
                    { /* Base rule ก่อก^x
                         * -3	consonant
                         * -2	tonemark
                         * -1	oang
                         *  0	consonant
                        */
                        if ( iCurrIdx + 2 < iInputLen )
                        {
                            if (
                                ctInput_arr[iCurrIdx+1].IsConsonant()
                                &&  (   ctInput_arr[iCurrIdx+2].IsToneMark()        // ก่อ^ก่
                                    ||  ctInput_arr[iCurrIdx+2].isFollowingVowel()  // ก่อ^กา
                                    )
                                &&  ( ! canmix.evaluate(strInput[iCurrIdx], strInput[iCurrIdx + 1]) ) // ข่อ^ข
                                &&  ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1])  )
                                &&  ( ! ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx + 1]) )
                               )
                            {   /* ก้อก^หา ก้อก^ห่
                                    * -3	consonant
                                    * -2	tonemark
                                    * -1	oang
                                    *  0	consonant
                                    *  
                                    * +1	consonant, can't Combine with 0
                                    * +2	followingVowel or tonemark
                                    */
                                strResultMessage = "รูปแบบ สระออ ก้อก^หา ก้อก^ห่";
                                strRuleCode = "SARA_OO02";
                                return +1;
                            }
                        }
                    }
                }
            }
            if ( iCurrIdx+4 < iInputLen )
            {
                if (
                        (   ctInput_arr[iCurrIdx].IsToneMark()        // ก่อ^ก่
                        ||  ctInput_arr[iCurrIdx].isFollowingVowel()  // ก่อ^กา
                        )
                        &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ctInput_arr[iCurrIdx+3].IsConsonant()
                        &&  ( strInput[iCurrIdx+4] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                    )
                { /*
                     * ก่^กอก์   กา^กอก์
                     *  0	tonemark or Following vowel
                     * +1	consonant
                     * +2	o-ang
                     * +3	consonant
                     * +4	thanthakhat
                     */
                    strResultMessage = "รูปแบบ สระออ ก่^กอก์   กา^กอก์";
                    strRuleCode = "SARA_OO03";
                    return +1;
                }
            }
            if ( iCurrIdx+5 < iInputLen )
            {
                string strCheck="งนอ";
                if (    ctInput_arr[iCurrIdx+1].IsConsonant()
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ctInput_arr[iCurrIdx+3].IsConsonant()
                        &&  ( ! strCheck.Contains(strInput[iCurrIdx+3]) )
                        &&  ctInput_arr[iCurrIdx+4].IsConsonant()
                        &&  ( strInput[iCurrIdx+5] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                   )
                {
                    /*
                       * x^กอกก์  x^กอกก์ x^กอนก์
                       *  0	 any
                       * +1	 consonant
                       * +2	 o-ang
                       * +3	 consonant, not o-ang, ngo-ngu, no-nu
                       * +4	 consonant
                       * +5	 thanthakhat
                       */
                    strResultMessage = "รูปแบบ สระออ x^กอกก์  x^กอกก์ x^กอนก์";
                    strRuleCode = "SARA_OO04";
                    return +1;
                }
            }
            if (    ( iCurrIdx-2 == iPreBreak )
                &&   ( iCurrIdx+1 < iInputLen )
                )
            {
                if ( 
                        ctInput_arr[iCurrIdx-1].IsConsonant()
                    &&   ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG )
                    &&   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_WO_WAEN )
                    )
                {
	                /* กอว from REF2 sara ออ can't use with ว, and อ + ว also invalid
	                    -2	pre-break
	                    -1	consonant
	                    0	o-ang
	                    +1	wo-waen
	                    */
                    strResultMessage = "รูปแบบ สระออ: กอ^ว";
                    strRuleCode = "SARA_OO05";
                    return +1;
                }
            }
            if (    ( iCurrIdx-3 == iPreBreak )
                &&   ( iCurrIdx+1 < iInputLen )
                )
            {
                ///<remarks>
                /// Add 2024-05-31 Sarayut
                ///</remarks>
                if ( 
                        ctInput_arr[iCurrIdx-2].IsConsonant()
                    &&  ctInput_arr[iCurrIdx-1].IsToneMark()
                    &&   ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG )
                    &&   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_WO_WAEN )
                    )
                {
	                /* ก่อว from REF2 sara ออ can't use with ว, and อ + ว also invalid
	                    -3	pre-break
	                    -2	consonant
	                    -1	tonemark
	                     0	o-ang
	                    +1	wo-waen
	                    */
                    strResultMessage = "รูปแบบ สระออ: ก่อ^ว";
                    strRuleCode = "SARA_OO06";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ สระอือ
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_SaraUee(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    ( iCurrIdx-1 > iPreBreak )
               &&   ( iCurrIdx+2 < iInputLen )
               )
            {
                if ( 
                        ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG )
                    &&    ctInput_arr[iCurrIdx+1].IsConsonant()
                    &&  (   ctInput_arr[iCurrIdx+2].isFollowingVowel() 
                        ||  ctInput_arr[iCurrIdx+2].IsToneMark() 
                        ||  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                        )
                   )
                {  /* Rule 1: อ^กา อ^ก่ อ^ก็
                       0 oang
                      +1 consonant
                      +2 following vowel OR tonemark OR mai-taikhu
                      */
                    if ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UEE )
                    { /* Rule 1.1: กือ^กา คือ^ก่ อือ^ก็
                           testcase: กือกาคือก่อือก็
                          -1 Sara_Uee

                           0 oang
                          +1 consonant
                          +2 following vowel OR tonemark OR mai-taikhu
                         */
                        strResultMessage = "รูปแบบ สระอือ: กือ^กา คือ^ก่ อือ^ก็";
                        strRuleCode = "SARA_UEE01";
                        return +1;
                    }
                }
            }
            if (    ( iCurrIdx-2 > iPreBreak )
               &&   ( iCurrIdx+2 < iInputLen )
               )
            {
                if ( 
                        ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG )
                    &&    ctInput_arr[iCurrIdx+1].IsConsonant()
                    &&  (   ctInput_arr[iCurrIdx+2].isFollowingVowel() 
                        ||  ctInput_arr[iCurrIdx+2].IsToneMark() 
                        ||  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                        )
                   )
                {  /* Rule 2: อ^กา อ^ก่ อ^ก็
                       0 oang
                      +1 consonant
                      +2 following vowel OR tonemark OR mai-taikhu
                      */
                    if (    ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_UEE )
                        &&  ctInput_arr[iCurrIdx-1].IsToneMark() 
                       )
                    { /* Rule 2.1: กื่อ^กา คื้อ^ก่ อื้อ^ก็
                           testcase: กื่อกาคื้อก่อื้อก็
                          -2 Sara_Uee
                          -1 Tonemark

                           0 oang
                          +1 consonant
                          +2 following vowel OR tonemark OR mai-taikhu
                         */
                        strResultMessage = "รูปแบบ สระอือ: กื้อ^กา มื้อ^ก่ อื่อ^ก็";
                        strRuleCode = "SARA_UEE02";
                        return +1;
                    }
                }
            }
            if (    ( iCurrIdx-1 > iPreBreak )
               &&   ( iCurrIdx+1 < iInputLen )
               )
            {
                if (    ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UEE )
                   &&   ctInput_arr[iCurrIdx].IsConsonant()
                   &&   ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                { /* กืก^ก
                     testcase: กืกกนขืนนก
                    -1 sara_uee
                     0 consonant, not oang
                    +1 (any char)
                    */
                    strResultMessage = "รูปแบบ สระอือ: กืก^ก ขืน^น";
                    strRuleCode = "SARA_UEE03";
                    return +1;
                }
            }
            if ( iCurrIdx-3 == iPreBreak )
            {
                if (
                        ctInput_arr[iCurrIdx-2].IsConsonant()
                   &&   ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UEE )
                   &&   ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                { /* ^^กือ^  ^^คือ^
                     testcase: กือกก  คือกก
                    -3 prebreak
                    -2 consonant
                    -1 sara_uee
                     0 o-ang
                    */
                    strResultMessage = "รูปแบบ สระอือ: ^กือ^ ^คือ^";
                    strRuleCode = "SARA_UEE04";
                    return +1;
                }
            }
            if ( iCurrIdx-4 == iPreBreak )
            {
                if (
                        ctInput_arr[iCurrIdx-3].IsConsonant()
                   &&   ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_UEE )
                   &&   ctInput_arr[iCurrIdx-1].IsToneMark()
                   &&   ( strInput[iCurrIdx] != ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                { /* ^กื้ก^ ^ซื้ก^
                   testcase: กื้กก ซื้กก
                    -4 prebreak
                    -3 consonant
                    -2 sara_uee
                    -1 tonemark
                     0 o-ang
                    */
                    strResultMessage = "รูปแบบ สระอือ: ^กื้อ^ ^ซื้อ^";
                    strRuleCode = "SARA_UEE05";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ LCCT
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_LCCT(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            /// <remarks>
            /// แยกมาจาก LCCV เดิม 2024-06-01 sarayut
            /// </remarks>
            if (    ( iCurrIdx-1 > iPreBreak )
               &&   ( iCurrIdx+2 < iInputLen )
               )
            {  
                if (    
                        ctInput_arr[iCurrIdx-1].IsLeadingVowel()
                   &&   ctInput_arr[iCurrIdx].IsConsonant()
                   &&   ctInput_arr[iCurrIdx+1].IsConsonant()
                   &&   ctInput_arr[iCurrIdx+2].IsToneMark()
                   &&   ( ! ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1]) )
                   &&   ( ! ThaiClass.CanUseLeadingConsonant(strInput[iCurrIdx], strInput[iCurrIdx+1]) )
                   )
                { /* Rule 1: เกก่
                     testcase: เกก่โกน้ก  >> เก^ก่โก^น้ก  LCCT01
                     -1 LeadingVowel
                      0 consonant
                     +1 consonant, can't combine with 0
                     +2 tonemark
                    */
                    strResultMessage = "รูปแบบ LCCT: เก^ก่ โก^น้";
                    strRuleCode = "LCCT01";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// รูปแบบ LCCF
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int BreakRule_LCCF(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            /// <remarks>
            /// แยกมาจาก LCCV เดิม 2024-06-01 sarayut
            /// </remarks>
            if (    ( iCurrIdx-1 > iPreBreak )
               &&   ( iCurrIdx+2 < iInputLen )
               )
            {  
                if (    
                        ctInput_arr[iCurrIdx-1].IsLeadingVowel()
                    &&  ctInput_arr[iCurrIdx].IsConsonant()
                    &&  ctInput_arr[iCurrIdx+1].IsConsonant()
                    )
                { /* Rule 1: เกก
                    -1 LeadingVowel
                     0 consonant
                    +1 consonant
                    */
                    if (
                            ctInput_arr[iCurrIdx+2].isFollowingVowel()
                       &&   (
                                ( !ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1]) )
                            ||  ( !ThaiClass.CanCombineVowel(strInput[iCurrIdx-1], strInput[iCurrIdx+2]) )
                            )
                       )
                    { /* เกกา
                           testcase: เกกาโกนะเกนีย  >> เก^กาโก^นะเก^นีย  LCCF01
                        -1 LeadingVowel
                         0 consonant
                        +1 consonant        can't canCombine with 0

                        +2 FollowingVowel, can't combine to combo-vowel with -1

                        not include xxตุ xxติ eg. ธาตุ ชาติ นัติ มัติ
                        */
                        bool bBreak=true;
                        if (   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_TO_TAO )
                           &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_U )
                           )
                           bBreak = false;

                        else if (   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_TO_TAO )
                                &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_I )
                                )
                           bBreak = false;
                        if ( bBreak )
                        {
                            strResultMessage = "รูปแบบ LCCF: เก^กา โก^นะ";
                            strRuleCode = "LCCF01";
                            return +1;
                        }
                    }
                }
            }
            return 0;
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        //                                                nobreak rules                                                   ///
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
        /// <summary>
        /// กฎแห่งการไม่ตัด กรณีพิจารณาเพียงอักขระเดียว
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int NoBreakRule_OneChar(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            char cCurrent = strInput[iCurrIdx];
            if (ctInput_arr[iCurrIdx].IsLeadingVowel())
            {
                strResultMessage = "ไม่ตัด 1 ตัวอักษร#1: เอ แอ ใอ ไอ โอ";
                strRuleCode = "NBOne01";
                return +1;
            }
            if ( ThaiClass.IsSpellingConsonantRequired(cCurrent) )
            {
                strResultMessage = "ไม่ตัด 1 ตัวอักษร#2: ไม้หันอากาศ, สระอือ";
                strRuleCode = "NBOne02";
                return +1;
            }
            return 0;
        }
        /// <summary>
        /// กฎแห่งการไม่ตัด -+ กรณี การันต์
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int NoBreakRule_Thanthakhat(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if ( iCurrIdx + 1 < iInputLen )
            {   /*
	              * RULE TK01
	              *  0  	Consonant
	              * +1	    thanthakhat
	              */
                if (    ( ctInput_arr[iCurrIdx].IsConsonant() )
                    &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                    )
                {
                    strResultMessage = "ไม่ตัดการันต์#1: ก์";
                    strRuleCode = "NBTK01";
                    return +1;
                }
            }
            if (iCurrIdx + 2 < iInputLen)
            {   /*
	                RULE TK02
	                 0  	 all
                     +1     Consonant
	                 +2	 thanthakhat
	              */
                if (    ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                    &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                    )
                {
                    strResultMessage = "ไม่ตัดการันต์#2: กก์";
                    strRuleCode = "NBTK02";
                    return +1;
                }
            }
            if ( iCurrIdx + 3 < iInputLen )
            { 	/*
	              RULE TK03
	              0	all
	             +1	Consonant
	             +2	Consonant
	             +3	thanthakhat
	             */
                if (    ( ctInput_arr[iCurrIdx+1].IsConsonant() )
                    &&  ( ctInput_arr[iCurrIdx+2].IsConsonant() )
                    &&  ( strInput[iCurrIdx+3] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                    )
                {
                    strResultMessage = "ไม่ตัดการันต์#3: นนท์";
                    strRuleCode = "NBTK03";
                    return +1;
                }
                else if ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
                {   /* base rule
                       +2 thanthakhat
                       */
                    if (    ( ctInput_arr[iCurrIdx+1].IsConsonant() ) 
                        &&  ( strInput[iCurrIdx+3] == ThaiClass.THAI_CHARACTER_SARA_I )
                        )
                    {   /*
		                   RULE TK04
		                     0	all
		                    +1	tho-thong
		                    +2	sara-u OR sara-i
		                    +3	thanthakhat
		                    */
                        strResultMessage = "ไม่ตัดการันต์#4: xทิ์ xนท์";
                        strRuleCode = "NBTK04";
                        return +1;
                    }
                    else if (   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_THO_THONG )
                            &&  (   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_SARA_U )
                                ||  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_SARA_I )
                                )
                            )
                    {   /* RULE NBTK05 xธุ์ xธิ์
	                     0	all
		                +1	Consonant
		                +2	sara-i OR consonant
		                +3	thanthakhat
		                */
                        strResultMessage = "ไม่ตัดการันต์#5: ";
                        strRuleCode = "NBTK05";
                        return +1;
                    }
                }
            }
            return 0;
        }
        /// <summary>
        /// กฎแห่งการไม่ตัด -+ กรณี สระตาม 
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int NoBreakRule_FollowingVowel(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (iCurrIdx + 1 < iInputLen)
            {   /*
	              RULE FV01
	               0	all
	              +1	following vowel OR tonemark OR mai-taikhu
	             */
                if (    ( ctInput_arr[iCurrIdx+1].isFollowingVowel() ) 
                    ||  ( ctInput_arr[iCurrIdx+1].IsToneMark() )
                    ||  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
                   )
                {
                    strResultMessage = "ไม่ตัดสระตาม#1: กา ก้ง ก็";
                    strRuleCode = "NBFV01";
                    return +1;
                }
                else if ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT )
                {
                    strResultMessage = "ไม่ตัดสระตาม#2: หลังไม้หันอากาศ";
                    strRuleCode = "NBFV02";
                    return +1;
                }
            }
            return 0;
        }
        /// <summary>
        /// สระผสม
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int NoBreakRule_MixVowel(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            if (    (iCurrIdx - 1 > iPreBreak ) 
                &&  (iCurrIdx + 2 < iInputLen) 
                )
            {
                /*
	              RULE NBMIX01
	             */
                if (    ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_E )
                   &&   ( ctInput_arr[iCurrIdx].IsConsonant()  )
                   &&   ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                   &&   ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A )
                   )
                {   /* Old rule 01 เออะ 
                      -1	sara-E
	                  0	consonant
	                 +1	o-ang
	                 +2	sara-A
                      */
                    strResultMessage = "ไม่ตัดผสมสระ#1.1: เออะ";
                    strRuleCode = "NBFV1.1";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_AI_MAIMALAI )
                        &&  ( ctInput_arr[iCurrIdx].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx+1].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx+2].IsConsonant()  )
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1] )  )
                        )
                {  /* Old rule 10 ไคร้ 
	                 -1	sara-Ai maimailai
	                  0	consonant
	                 +1	consonant
	                 +2	tonemark
	                 */
                    strResultMessage = "ไม่ตัดผสมสระ#1.2: ไคร้";
                    strRuleCode = "NBFV1.2";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx+1].IsConsonant()  )
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_AA )
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1] )  )
                        )
                { /* Old rule 11 เทรา 
	                 -1	sara-E
	                  0	consonant
	                 +1	consonant, can combine with 0
	                 +2	sara-AA
	                 */
                    strResultMessage = "ไม่ตัดผสมสระ#1.3: เทรา";
                    strRuleCode = "NBFV1.3";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_AE )
                        &&  ( ctInput_arr[iCurrIdx].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx+1].IsConsonant()  )
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A )
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx], strInput[iCurrIdx+1], ctInput_arr[iCurrIdx+1] )  )
                        )
                {  /* Old rule 14 แคระ 
	                 -1	sara-Ae
	                  0	consonant
	                 +1	consonant
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#1.4: แคระ";
                    strRuleCode = "NBFV1.4";
                    return +1;
                }
            }
            if (    (iCurrIdx - 2 > iPreBreak ) 
                &&  (iCurrIdx + 2 < iInputLen) 
                )
            {
                if (    ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-1].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A )
                   )
                {  /* Old rule 02 เอ่อะ 
 	                 -2	sara-E
	                 -1	consonant
	                  0	tonemark
	                 +1	o-ang
	                 +2	sara-A
                    */
                    strResultMessage = "ไม่ตัดผสมสระ#2.1: เอ่อะ";
                    strRuleCode = "NBFV2.1";
                    return +1;
                }
                else if (    ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-1].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx].IsConsonant()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A )
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx-1], strInput[iCurrIdx], ctInput_arr[iCurrIdx] ) )
                        )
                {  /* Old rule 03 เกรอะ 
	                 -2	sara-E
	                 -1	consonant
	                  0	consonant, can combine with 0
	                 +1	o-ang
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#2.2: เกรอะ";
                    strRuleCode = "NBFV2.2";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-1].IsConsonant()  )
                        &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_II)
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_YO_YAK )
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A )
                        )
                {  /* Old rule 06 เปียะ 
	                 -2	sara-E
	                 -1	consonant
	                  0	sara-II
	                 +1	yo-yak
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#2.3: เปียะ";
                    strRuleCode = "NBFV2.3";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-2] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-1].IsConsonant()  )
                        &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_UEE)
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A )
                        )
                {  /* Old rule 12 เกือะ 
	                 -2	sara-E
	                 -1	consonant
	                  0	sara-UEE
	                 +1	O-ang
	                 +2	sara-A 
	                 */
                    strResultMessage = "ไม่ตัดผสมสระ#2.4: เกือะ";
                    strRuleCode = "NBFV2.4";
                    return +1;
                }
                else if (   ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT)
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_WO_WAEN)
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A)
                        )
                {  /* Old rule 15 กั่วะ 
	                 -2	consonant
	                 -1	mai han akat
	                  0	tonemark
	                 +1	wo waen
	                 +2	sara A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#2.5: กั่วะ";
                    strRuleCode = "NBFV2.5";
                    return +1;
                }
            }
            if (    (iCurrIdx - 3 > iPreBreak ) 
                &&  (iCurrIdx + 2 < iInputLen) 
                )
            {
                if (   ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UEE)
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG )
                   )
                {  /* Old rule 04 เอื้อ 
	                 -3	sara-E
	                 -2	consonant
	                 -1	sara-UEE
	                  0	tonemark
	                 +1	o-ang
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#3.1: เอื้อ ";
                    strRuleCode = "NBFV3.1";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_II)
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_YO_YAK)
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A)
                        )
                {  /* Old rule 07 เปี้ยะ
	                 -3	sara-E
	                 -2	consonant
	                 -1	sara-II
	                  0	tonemark
	                 +1	yo-yak
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#3.2: เปี้ยะ";
                    strRuleCode = "NBFV3.2";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx-1].IsConsonant()  )
                        &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_II)
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_YO_YAK)
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A)
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx-2], strInput[iCurrIdx-1], ctInput_arr[iCurrIdx-1] ) )
                        )
                {  /* Old rule 08 เปรียะ 
	                 -3	sara-E
	                 -2	consonant
	                 -1	consonant
	                  0	sara-II
	                 +1	yo-yak
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#3.3: เปรียะ";
                    strRuleCode = "NBFV3.3";
                    return +1;
                }
                else if (   ( strInput[iCurrIdx-3] == ThaiClass.THAI_CHARACTER_SARA_E )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx-1].IsConsonant()  )
                        &&  ( strInput[iCurrIdx] == ThaiClass.THAI_CHARACTER_SARA_UEE)
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG)
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A)
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx-2], strInput[iCurrIdx-1], ctInput_arr[iCurrIdx-1] ) )
                        )
                {   /* Old rule 13 เกรือะ 
	                 -3	sara-E
	                 -2	consonant
	                 -1	consonant
	                  0	sara-UEE
	                 +1	O-ang
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#3.4: เกรือะ";
                    strRuleCode = "NBFV3.4";
                    return +1;
                }
                else if (   ( ctInput_arr[iCurrIdx-3].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_MAI_HANAKAT)
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_WO_WAEN)
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A)
                        )
                {  /* Old rule 16 กั่วะ 
	                 -3	consonant
	                 -2	consonant
	                 -1	mai han akat
	                  0	tonemark
	                 +1	wo waen
	                 +2	sara A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#3.5: กั่วะ";
                    strRuleCode = "NBFV3.5";
                    return +1;
                }
            }
            if (    (iCurrIdx - 4 > iPreBreak ) 
                &&  (iCurrIdx + 1 < iInputLen) 
                )
            {
                if (   ( strInput[iCurrIdx-4] == ThaiClass.THAI_CHARACTER_SARA_E)
                        &&  ( ctInput_arr[iCurrIdx-3].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_UEE)
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_O_ANG)
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx-3], strInput[iCurrIdx-2], ctInput_arr[iCurrIdx-2] ) )
                   )
                {  /* Old rule 05 เอื้อ 
	                 -4	sara-E
	                 -3	consonant
	                 -2	consonant
	                 -1	sara-uee
	                  0	tonemark
	                 +1	o-ang
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#4.1: เอื้อ";
                    strRuleCode = "NBFV4.1";
                    return +1;
                }
            }
            if (    (iCurrIdx - 4 > iPreBreak ) 
                &&  (iCurrIdx + 2 < iInputLen) 
                )
            {
                if (   ( strInput[iCurrIdx-4] == ThaiClass.THAI_CHARACTER_SARA_E)
                        &&  ( ctInput_arr[iCurrIdx-3].IsConsonant()  )
                        &&  ( ctInput_arr[iCurrIdx-2].IsConsonant()  )
                        &&  ( strInput[iCurrIdx-1] == ThaiClass.THAI_CHARACTER_SARA_II)
                        &&  ( ctInput_arr[iCurrIdx].IsToneMark()  )
                        &&  ( strInput[iCurrIdx+1] == ThaiClass.THAI_CHARACTER_YO_YAK)
                        &&  ( strInput[iCurrIdx+2] == ThaiClass.THAI_CHARACTER_SARA_A)
                        &&  ( ThaiClass.canCombine(strInput[iCurrIdx-3], strInput[iCurrIdx-2], ctInput_arr[iCurrIdx-2] ) )
                   )
                {  /* Old rule 09 เปรี้ยะ
	                 -4	sara-E
	                 -3	consonant
	                 -2	consonant
	                 -1	sara-II
	                  0	tonemark
	                 +1	yo-yak
	                 +2	sara-A
                     */
                    strResultMessage = "ไม่ตัดผสมสระ#4.1: เปรี้ยะ";
                    strRuleCode = "NBFV5.1";
                    return +1;
                }
            }
            return 0;
        }

        /// <summary>
        /// break rule - Berween Dictionary
        /// </summary>
        /// <param name="strInput"></param>
        /// <param name="ctInput_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iInputLen"></param>
        /// <returns>rule code(positive integer) on success break, otherwise 0 can't break, -1 is error</returns>
        public int NoBreakRule_DictBetween(ref string strInput, ref CharType[] ctInput_arr, int iCurrIdx, int iInputLen, int iPreBreak)
        {
            foreach ( KeyValuePair<string, int> dictEntry in dicUnbreakBetween )
            {
                int iCompareLen = dictEntry.Key.Length;
                int iBegPos = iCurrIdx - dictEntry.Value;
                int iEndPos = iBegPos + dictEntry.Key.Length - 1;
                if (    ( iBegPos > iPreBreak )
                   &&   ( iEndPos < iInputLen )
                   )
                {
                    if ( string.Compare(strInput, iBegPos, dictEntry.Key, 0, iCompareLen) == 0 )
                    {
                        strResultMessage = "พจนานุกรม-กลาง:" + dictEntry.Key;
                        strRuleCode = "UB-DICT-BETWEEN";
                        return +1;
                    }
                }
            }
            return 0;
        }

        /// <summary>
        /// evaluate the possibilit to break the input string(strBaseInput) at the given position(iCurrIdx)
        /// </summary>
        /// <param name="strBaseInput"></param>
        /// <param name="ctBase_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns></returns>
        public bool isProbablyBreak
                        (   ref string strBaseInput,
                            ref CharType[] ctBase_arr, 
                            int iCurrIdx, 
                            int iLen, 
                            int iPreBreak
                        )
        {
            if ( iCurrIdx+1 >= iLen )
            {
                strResultMessage = "อักขระสุดท้ายของวลี";
                strRuleCode = "EOI";
                return true;
            }
            if ( isUnBreak(ref strBaseInput, ref ctBase_arr) )
                return false;
            /*
             warning - sequence of these function has big impact to final result, handle with care
             */
            if ( BreakRule_Simple(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0 ) 
                return true;
            else if ( BreakRule_Mix(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0 ) 
                return true;
            else if ( BreakRule_LeadingVowel(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0) 
                return true;
            else if ( BreakRule_ToneMark(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_CC(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_FollowingVowel(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_CVCV(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_2RoRua(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_CFCC(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_Thanthakhat(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_MaiHanakat(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_SaraUee(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_SaraOo(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_SaraAo(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_CFTC(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_MaiTaikhu(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_SaraEa(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_SaraAi(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_LCCF(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_LCCT(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_CCV(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_FCCCF(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_DictBefore(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_DictAfter(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            else if ( BreakRule_DictBetween(ref strBaseInput, ref ctBase_arr, iCurrIdx, iLen, iPreBreak) > 0)
                return true;
            return false;
            /*
             Unbreak check - fast unbreak conditions, use to simplify the break checker
             */
            bool isUnBreak(ref string strInput, ref CharType[] ctInput_arr)
            {
                if (  NoBreakRule_OneChar(ref strInput, ref ctInput_arr, iCurrIdx, iLen, iPreBreak) > 0 ) 
                    return (true);
                else if ( NoBreakRule_Thanthakhat(ref strInput, ref ctInput_arr, iCurrIdx, iLen, iPreBreak) > 0 ) 
                    return (true);
                else if ( NoBreakRule_FollowingVowel(ref strInput, ref ctInput_arr, iCurrIdx, iLen, iPreBreak) > 0 ) 
                    return (true);
                else if ( NoBreakRule_DictBetween(ref strInput, ref ctInput_arr, iCurrIdx, iLen, iPreBreak) > 0 )  
                    return (true);
                else if ( NoBreakRule_MixVowel(ref strInput, ref ctInput_arr, iCurrIdx, iLen, iPreBreak) > 0 )  
                    return (true);
                return false;
            }
        }
        /// <summary>
        /// evaluate the possibility to break the input string(strBaseInput) at the given position(iCheckIdx)
        /// this function use only simple check algoritm
        /// </summary>
        /// <param name="strBaseInput"></param>
        /// <param name="ctBase_arr"></param>
        /// <param name="iCurrIdx"></param>
        /// <param name="iLen"></param>
        /// <param name="iPreBreak"></param>
        /// <returns></returns>
   //     public bool isProbablyBreak4GrammarCheck
   //                     (   ref string strBaseInput,
   //                         ref CharType[] ctBase_arr, 
   //                         int iCheckIdx, 
   //                         int iLen 
   //                     )
   //     {
   //         /*
   //         Validation
   //         */
   //         if ( iCheckIdx < 0 )
   //             return false;
   //         if ( strBaseInput == null )
   //             return false;
   //         if ( ctBase_arr == null )
   //             return false;
   //         /* at EOI */
			//if ( iCheckIdx+1 == iLen )
			//	return true;
   //         /* 
   //         basic flow 
   //         */
   //         char cCurrent = strBaseInput[iCheckIdx];
   //         if ( ThaiClass.IsSpellingConsonantRequired(cCurrent) )
   //         {   /* NO BREAK - one char
   //                 0  mai-hanakat, sara-uee
   //             */
   //             return false;
   //         }
 		//	if ( iCheckIdx < iLen )
			//{
			//    if ( ctBase_arr[iCheckIdx + 1].IsLeadingVowel() )
   //             {   /* Break lv
   //                     0  Leading vowel
   //                 */
   //                 return true;
   //             }
   //             if ( ctBase_arr[iCheckIdx+1].IsSpace() )
   //                 return true;
   //             if ( ! ctBase_arr[iCheckIdx+1].IsThai() )
   //                 return false;
   //             if ( iCheckIdx + 1 < iLen )
   //             {
   //                 char cNext = strBaseInput[iCheckIdx+1];
   //                 if ( cNext == ThaiClass.THAI_CHARACTER_THANTHAKHAT )
   //                 {   /* NO BREAK - KARAN
   //                      0  any
   //                     +1  Thanthakhat, 
   //                     */
   //                     return false;
   //                 }
   //             }
   //         }
			//if ( iCheckIdx > 1 )
   //         {
   //             char cPrev = strBaseInput[iCheckIdx-1];
   //             if ( ctBase_arr[iCheckIdx-1].IsLeadingVowel() )
   //             {   /*  NO BREAK
   //                  0  LV
   //                 */
   //                 return false;
   //             }
			//	if (    ctBase_arr[iCheckIdx-1].IsConsonant()
   //                 &&  ThaiClass.IsProhibitsSpellingConsonant(cPrev)
   //                )
   //             {   /* กำ^ กะ^
   //                 -1  consonant
   //                  0  FV which NOT allow spelling consonant
   //                 */
			//		return true;
   //             }
			//    if ( iCheckIdx >= 2 )
   //             {
   //                 char cPrev2 = strBaseInput[iCheckIdx-2];
   //                 if (    ctBase_arr[iCheckIdx-2].IsConsonant()
   //                     &&  ThaiClass.IsAllowsSpellingConsonant(cPrev)
   //                     )
   //                 {   /* base condition 1
   //                     -2  consonant
   //                     -1  FV which allow spelling consonant
   //                     */
			//	        if ( ! ThaiClass.IsSpellingConsonantRequired(cPrev)
   // 			            &&  (   ( ! ctBase_arr[iCheckIdx].IsSpellingConsonant() )
   //                             ||  ( ! canmix.evaluate(cPrev2, cCurrent) )
   //                             )
   //                         )
   //                     {
   //                         /* กาห ขิฉ
   //                         -2  consonant                                   based condition 1
   //                         -1  FV which allow spelling consonant           based condition 1
   //                             NOT FV which Require Spelling Consonant  ไม่เอา อั- อื-
   //                          0  non spelling consonant or cannot mix with -2
   //                         */
			//		        return true;
   //                     }
   //                 }
   //                 if ( iCheckIdx+1 < iLen )
   //                 {
   //                     char cNext = strBaseInput[iCheckIdx+1];
			//            if (    ( ctBase_arr[iCheckIdx-2].IsToneMark()
   //                             ||  ctBase_arr[iCheckIdx-2].IsFollowingVowel()
   //                             ||  ( cPrev2 == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
   //                             )
			//                &&	ctBase_arr[iCheckIdx-1].IsConsonant()
			//                &&	ctBase_arr[iCheckIdx].IsConsonant()
			//                &&	(   ctBase_arr[iCheckIdx+1].IsToneMark()
   //                             ||  ctBase_arr[iCheckIdx+1].IsFollowingVowel()
   //                             ||  ( cNext == ThaiClass.THAI_CHARACTER_MAI_TAIKHU )
   //                             )
   //                         &&   ( ! ThaiClass.canCombine(cCurrent, cNext, ctBase_arr[iCheckIdx+1]) )
   //                         &&   ( ! canmix.evaluate(cCurrent, cNext) )
   //                         )
   //                     {   /*  าชขา
   //             		    -2	FollowingVowel or tonemark or MaiTaiKhu
		 //                   -1	consonant
		 //                    0	consonant (0 & +1 can't combine, can't mix)
		 //                   +1	FollowingVowel or tonemark or MaiTaiKhu
		 //                   */
   // 					    return true;
   //                     }
   //                 }
	  //  		    if ( iCheckIdx >= 3 )
   //                 {
   //                     char cPrev3 = strBaseInput[iCheckIdx-3];
   //                     if (    ctBase_arr[iCheckIdx-3].IsConsonant()
   //                         &&  ThaiClass.IsAllowsSpellingConsonant(cPrev2)
			//                &&	ctBase_arr[iCheckIdx-1].IsToneMark()
			//                &&	ctBase_arr[iCheckIdx].IsConsonant()
			//                &&	(   ( ! ctBase_arr[iCheckIdx].IsSpellingConsonant() )
   //                             ||  ( ! canmix.evaluate(cPrev3, cCurrent) )
   //                             )
   //                         )
   //                     {   /* based condition 2
   //                         -3  consonant
   //                         -2  FV which allow spelling consonant
   //                         -1  Tonemark
   //                          0  non spelling consonant
   //                         */
			//		        return true;
   //                     }
   //                     if (    ctBase_arr[iCheckIdx-3].IsConsonant()
			//                &&	ctBase_arr[iCheckIdx-2].IsToneMark()
   //                         &&  ThaiClass.IsAllowsSpellingConsonant(cPrev)
			//                &&	ctBase_arr[iCheckIdx].IsConsonant()
			//                &&	(   ( ! ctBase_arr[iCheckIdx].IsSpellingConsonant() )
   //                             ||  ( ! canmix.evaluate(cPrev3, cCurrent) )
   //                             )
   //                         )
   //                     {   /* based condition 3
   //                         -3  consonant
   //                         -2  Tonemark
   //                         -1  FV which allow spelling consonant
   //                          0  non spelling consonant
   //                         */
			//		        return true;
   //                     }
   //                 }
   //             }   /* iCheckidx > 2 */
	  //      }   /* iCheckidx > 1 */
   //         return false;
   //     }
    }
}
// tobe verify 2024-05-20 sarayut
// LV โก้ออโกออแป้ยอแปยอไข่ขอไกฮองงไงเขชงา
// cvcv กาขาของอ
//เมื่ออายุขึ้นเลข หลายคนก็จะเริ่มไม่อยากนับอายุของตัวเองกันแล้ว เพราะยิ่งนับก็ยิ่งรู้สึกว่าตัวเองยิ่งแก่ลงเรื่อยๆ  Test Case BUG | CVCV01