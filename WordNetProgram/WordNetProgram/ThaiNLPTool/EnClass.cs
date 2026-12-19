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
	class EnClass
	{
		public const char LATIN_CAPITAL_LETTER_A=(char )0x0041;
		public const char LATIN_CAPITAL_LETTER_B=(char )0x0042;
		public const char LATIN_CAPITAL_LETTER_C=(char )0x0043;
		public const char LATIN_CAPITAL_LETTER_D=(char )0x0044;
		public const char LATIN_CAPITAL_LETTER_E=(char )0x0045;
		public const char LATIN_CAPITAL_LETTER_F=(char )0x0046;
		public const char LATIN_CAPITAL_LETTER_G=(char )0x0047;
		public const char LATIN_CAPITAL_LETTER_H=(char )0x0048;
		public const char LATIN_CAPITAL_LETTER_I=(char )0x0049;
		public const char LATIN_CAPITAL_LETTER_J=(char )0x004A;
		public const char LATIN_CAPITAL_LETTER_K=(char )0x004B;
		public const char LATIN_CAPITAL_LETTER_L=(char )0x004C;
		public const char LATIN_CAPITAL_LETTER_M=(char )0x004D;
		public const char LATIN_CAPITAL_LETTER_N=(char )0x004E;
		public const char LATIN_CAPITAL_LETTER_O=(char )0x004F;
		public const char LATIN_CAPITAL_LETTER_P=(char )0x0050;
		public const char LATIN_CAPITAL_LETTER_Q=(char )0x0051;
		public const char LATIN_CAPITAL_LETTER_R=(char )0x0052;
		public const char LATIN_CAPITAL_LETTER_S=(char )0x0053;
		public const char LATIN_CAPITAL_LETTER_T=(char )0x0054;
		public const char LATIN_CAPITAL_LETTER_U=(char )0x0055;
		public const char LATIN_CAPITAL_LETTER_V=(char )0x0056;
		public const char LATIN_CAPITAL_LETTER_W=(char )0x0057;
		public const char LATIN_CAPITAL_LETTER_X=(char )0x0058;
		public const char LATIN_CAPITAL_LETTER_Y=(char )0x0059;
		public const char LATIN_CAPITAL_LETTER_Z=(char )0x005A;

		public const char LATIN_SMALL_LETTER_A=(char )0x0061;
		public const char LATIN_SMALL_LETTER_B=(char )0x0062;
		public const char LATIN_SMALL_LETTER_C=(char )0x0063;
		public const char LATIN_SMALL_LETTER_D=(char )0x0064;
		public const char LATIN_SMALL_LETTER_E=(char )0x0065;
		public const char LATIN_SMALL_LETTER_F=(char )0x0066;
		public const char LATIN_SMALL_LETTER_G=(char )0x0067;
		public const char LATIN_SMALL_LETTER_H=(char )0x0068;
		public const char LATIN_SMALL_LETTER_I=(char )0x0069;
		public const char LATIN_SMALL_LETTER_J=(char )0x006A;
		public const char LATIN_SMALL_LETTER_K=(char )0x006B;
		public const char LATIN_SMALL_LETTER_L=(char )0x006C;
		public const char LATIN_SMALL_LETTER_M=(char )0x006D;
		public const char LATIN_SMALL_LETTER_N=(char )0x006E;
		public const char LATIN_SMALL_LETTER_O=(char )0x006F;
		public const char LATIN_SMALL_LETTER_P=(char )0x0070;
		public const char LATIN_SMALL_LETTER_Q=(char )0x0071;
		public const char LATIN_SMALL_LETTER_R=(char )0x0072;
		public const char LATIN_SMALL_LETTER_S=(char )0x0073;
		public const char LATIN_SMALL_LETTER_T=(char )0x0074;
		public const char LATIN_SMALL_LETTER_U=(char )0x0075;
		public const char LATIN_SMALL_LETTER_V=(char )0x0076;
		public const char LATIN_SMALL_LETTER_W=(char )0x0077;
		public const char LATIN_SMALL_LETTER_X=(char )0x0078;
		public const char LATIN_SMALL_LETTER_Y=(char )0x0079;
		public const char LATIN_SMALL_LETTER_Z=(char )0x007A;

        /// Character clasification: is English (EN) Character
        /// 
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true for en char, else false</returns>
        public static bool isEnCharacter(char c)
        {
            UInt16 ui16Block;
            ui16Block   =  (UInt16 )(0x0FF80 & (UInt16 )c);
            if ( ui16Block == 0x0000 )
                return true;
            else
                return false;
        }
		/// <summary>
		/// Character clasification: is English (EN) string
		/// </summary>
		/// <param name="strInput"></param>
        /// <returns>true if all are en char, else false</returns>
        public static bool isEnPhase(string strInput)
        {
            foreach (char cCurr in strInput)
            {
                if ( ! isEnCharacter(cCurr) )
                    return false;
            }
            return true;
        }

        public static bool isConsonant(char c)
        {
            int iCode;
            iCode = strVowelList.IndexOf(Char.ToUpper(c));
            if ( iCode >= 0 )
                return true;
            return false;
        }
		/// <summary>
		/// 
		/// </summary>
        static string strVowelList="AEIOUY";
		/// <summary>
		/// Character clasification: is English (EN) Vowel(A E I O U including 'Y')
		/// </summary>
		/// <param name="c"></param>
        /// <returns>true if it is a en Vowel, else false</returns>
        public static bool isVowel(char c)
        {
            int iCode;
            iCode = strVowelList.IndexOf(Char.ToUpper(c));
            if ( iCode >= 0 )
                return true;
            return false;
        }
	}
}
