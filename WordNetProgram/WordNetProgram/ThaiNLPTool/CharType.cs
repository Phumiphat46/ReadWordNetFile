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
	public class CharType
	{
		/* cccc cvvv vvtY ssss D2PT E000 0000 0000 
		   where
			ccccc - Consoant code
				10000	Thai High
				01000	Thai Middle
				00100	Thai Single
				00010	Thai Pair
				00001	EN and other consonant
			vvvvv - vowel code
				10000	Thai Leading vowel
				01000	Thai Following vowel
				00100	Thai LU/RU vowel
				00010	Thai o-ang
				00001	EN and other Vowel
			t - thai tonemark
			Y - Symbol and Punctuation
			D - digit
			ssss - thai spelling consonant code
			2 - could be 2nd spelling consonant
			P - Space
			T - Thai Character
			E - EN character
			U - User Define Bit(s)
			0 not use bit

			  12345678123456781234567812345678
			0b00000111111111111111111111111111
			0b11111111111111111111111111111111
			0b00000000000000000000000000000000
			0b00000000000011110000000000000000		spelling
			0b0000 0000 0000 0000 0000 0000 0000 0000
			 cccccvvvvvtYssssD2PTE0000000000UU	mask tool
		*/
		UInt32 ui32Raw=0;
		public UInt32 GetRaw()
		{
			return ui32Raw;
        }
		public void Reset()
		{
			ui32Raw = 0;
		}
		/// <summary>
		/// setConsonatn - set consonant flag, not allow more than 1 flag true
		/// </summary>
		/// <param name="bHigh"></param>
		/// <param name="bNormal"></param>
		/// <param name="bSingle"></param>
		/// <param name="bPair"></param>
		/// <param name="bEnConsonant"></param>
		/// <returns>0 on success, otherwise -1</returns>
        public int SetConsonant(bool bHigh, bool bNormal, bool bSingle, bool bPair, bool bEnConsonant)
        {
			ui32Raw		&= 0b00000111111111111111111111111111;
			if ( bHigh )
				ui32Raw |= 0b10000000000000000000000000000000;
			else if ( bNormal )
				ui32Raw |= 0b01000000000000000000000000000000;
			else if ( bSingle )
				ui32Raw |= 0b00100000000000000000000000000000;
			else if ( bPair )
				ui32Raw |= 0b00010000000000000000000000000000;
			else if ( bEnConsonant )
				ui32Raw |= 0b00001000000000000000000000000000;
			return 0;
        }
		public bool IsHighConsonant()
		{
			if ( ( ui32Raw & 0b10000000000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsMiddleConsonant()
		{
			if ( ( ui32Raw & 0b01000000000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsLowConsonant()
		{
			if (	IsSingleConsonant()
				||	IsPairConsonant()
				)
				return true;
			return false;
		}
		public bool IsSingleConsonant()
		{
			if ( ( ui32Raw & 0b00100000000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsPairConsonant()
		{
			if ( ( ui32Raw & 0b00010000000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsConsonant()
		{
			if (	IsHighConsonant() 
				||	IsMiddleConsonant() 
				||	IsSingleConsonant() 
				||	IsPairConsonant() 
				)
				return true;
			return false;
		}
		public bool IsEnConsonant()
		{
			if ( ( ui32Raw & 0b00001000000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsToneMark()
		{
            //0b0000 0000 0010 0000 0000 0000 0000 0000
            if ((ui32Raw & 0b00000000001000000000000000000000) != 0)
                return true;
            return false;
        }
        public int SetToneMark()
        {
            ui32Raw |= 0b00000000001000000000000000000000;
            return 0;
        }
        /// <summary>
        /// setVowe - setup Vowel flag, not allow more than 1 flag true
        /// </summary>
        /// <param name="bLeading"></param>
        /// <param name="bFollowing"></param>
        /// <param name="bRuLu"></param>
        /// <param name="bOang"></param>
        /// <param name="bEnVowel"></param>
        /// <returns>0 on success, otherwise -1</returns>
        public int SetVowel(bool bLeading, bool bFollowing, bool bRuLu, bool bOang, bool bEnVowel)
        {
			ui32Raw		&= 0b11111000001111111111111111111111;
			if ( bLeading )
				ui32Raw |= 0b00000100000000000000000000000000;
			else if ( bFollowing )
				ui32Raw |= 0b00000010000000000000000000000000;
			else if ( bRuLu )
				ui32Raw |= 0b00000001000000000000000000000000;
			else if ( bOang )
				ui32Raw |= 0b00000000100000000000000000000000;
			else if ( bEnVowel )
				ui32Raw |= 0b00000000010000000000000000000000;
			return 0;
        }
		/// <summary>
		/// test for ThaiVowel which include Leading Vowel, Following Vowel, RU/LU and O-ang
		/// </summary>
		/// <returns>true for vowel, otherwise false</returns>
		public bool IsVowel()
		{
			if ( ( ui32Raw & 0b00000111100000000000000000000000 ) != 0 )
				return true;
			return false;
		}

		public bool IsLeadingVowel()
		{
			if ( ( ui32Raw & 0b00000100000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool isFollowingVowel()
		{
			if ( ( ui32Raw & 0b00000010000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsRuLuVowel()
		{
			if ( ( ui32Raw & 0b00000001000000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsOangVowel()
		{
			if ( ( ui32Raw & 0b00000000100000000000000000000000 ) != 0 )
				return true;
			return false;
		}
		public bool IsEnVowel()
		{
			if ( ( ui32Raw & 0b00000000010000000000000000000000 ) != 0 )
				return true;
			return false;
		}

		/// <summary>
		/// SetSpellingConsonant - set thai spelling consonant type, see thaiClassConstant such as ui32ThSpellingCode_KOKA,ui32ThSpellingCode_KOK,...
		/// </summary>
		/// <param name="ui32ConsonantCode"></param>
		/// <returns>0 on success, otherwise -1</returns>
        public int SetSpellingConsonant(UInt32 ui32ConsonantCode)
		{
			ui32Raw &=       0b11111111111100001111111111111111;
			ui32Raw |=  ui32ConsonantCode;
			return 0;
		}
        public UInt32 GetSpellingConsonant()
		{
			UInt32 ui32Code=ui32Raw & 0b00000000000011110000000000000000;
			return ui32Code;
		}
		public bool IsSpellingConsonant()
		{
			if ( ( ui32Raw & 0b00000000000011110000000000000000 ) != 0 )
				return true;
			return false;
		}
		/// <summary>
		/// Check member of spelling consonant for dead syllable
		/// </summary>
		/// <returns>true of member of consonants for dead syllable, otherwise false</returns>
		public bool IsDeadSyllableConsonant()
		{
			UInt32 ui32SpellCode=GetSpellingConsonant();
			if (	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOK )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOB )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOD )
			   )
				return true;
			return false;
		}
		/// <summary>
		/// Check member of spelling consonant for live syllable
		/// </summary>
		/// <returns>true of member of consonants for live syllable, otherwise false</returns>
		public bool IsLiveSyllableConsonant()
		{
			UInt32 ui32SpellCode=GetSpellingConsonant();
			if (	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KONG )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KON )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOM )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOY )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOW )
			   ||	( ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOKA )
			   )
				return true;
			return false;
		}
		/// <summary>
		/// SetSymbol - set the symbol bit
		///		Bit pattern is:
		///			cccc cvvv vvtY ssss D2P0 0000 0000 00UU 
		///		where
		///			Y - Symbol and Punctuation
		///			D - digit
		///			ssss - thai spelling consonant code
		///			2 - could be 2nd spelling consonant
		///			P - Space
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int SetSymbol()
		{
			ui32Raw		|= 0b00000000000100000000000000000000;
			return 0;
		}
		/// <summary>
		/// test for Symbol 
		/// </summary>
		/// <returns>True for digit, otherwise false</returns>
		public bool IsSymbol()
		{
			if ( ( ui32Raw & 0b00000000000100000000000000000000 ) != 0 )
				return true;
			return false;
		}
		/// <summary>
		/// SetDigit - set the digit bit
		///		Bit pattern is:
		///			cccc cvvv vvtY ssss D2P0 0000 0000 0000 
		///		where
		///			Y - Symbol and Punctuation
		///			D - digit
		///			ssss - thai spelling consonant code
		///			2 - could be 2nd spelling consonant
		///			P - Space
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int SetDigit()
		{
			ui32Raw |= 0b00000000000000001000000000000000;
			return 0;
		}
		/// <summary>
		/// test for Digit which include both thai and en digit
		/// </summary>
		/// <returns>True for digit, otherwise false</returns>
		public bool IsDigit()
		{
			if ( ( ui32Raw & 0b00000000000000001000000000000000 ) != 0 )
				return true;
			return false;
		}

		/// <summary>
		/// SetThai - enable/disable thai flag based on bIsThai flag
		/// </summary>
		/// <param name="bIsThai"></param>
		/// <returns>0 success (always), otherwise -1</returns>
		public int SetThai(bool bIsThai)
		{			/* 0000 0000 0000 0000 0000 0000 0000 0000 */
					/* 0000 0000 0000 0000 0001 0000 0000 0000 */
					/* mask=0b00000000000000000001000000000000 */
			if ( bIsThai )
				ui32Raw |= 0b00000000000000000001000000000000;
			else
				ui32Raw &= 0b11111111111111111110111111111111;
			return 0;
		}
		/// <summary>
		/// test for Thai alphabet 
		/// </summary>
		/// <returns>True for Thai alphabet, otherwise false</returns>
		public bool IsThai()
		{
			if ( ( ui32Raw & 0b00000000000000000001000000000000 ) != 0 )
				return true;
			return false;
		}
		public int SetEn(bool bIsEn)
		{
			if ( bIsEn )
				ui32Raw |= 0b00000000000000000000100000000000;
			else
				ui32Raw &= 0b11111111111111111111011111111111;
			return 0;
		}

		public bool IsEn()
		{
			if ( ( ui32Raw & 0b00000000000000000000100000000000 ) != 0 )
				return true;
			return false;
		}
		/// <summary>
		/// SetSpace - set the space bit
		///		Bit pattern is:
		///			cccc cvvv vvtY ssss D2PT E000 0000 0000 
		///		where
		///			Y - Symbol and Punctuation
		///			D - digit
		///			ssss - thai spelling consonant code
		///			2 - could be 2nd spelling consonant
		///			P - Space
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int SetSpace(char c)
		{
			ui32Raw	&= 0b11111111111111111101111111111111;
			if ( EnClass.isEnCharacter(c) )
			{
				if ( char.IsWhiteSpace(c) )
					ui32Raw |= 0b00000000000000000010000000000000;
			}
			return 0;
		}
		public bool IsSpace()
		{
			if ( ( ui32Raw & 0b00000000000000000010000000000000 ) != 0 )
				return true;
			return false;
		}

		/// <summary>
		/// SetUser1 - set the User Define bit # 1 
		///		Bit pattern is:
		///			0000 0000 0000 0000 0000 0000 0000 00VU 
		///		where
		///			U - user define bit # 1
		///			V - user define bit # 2
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int SetUser1()
		{
			ui32Raw		|= 0b00000000000000000000000000000001;
			return 0;
		}
		/// <summary>
		/// IsUser1 - check the User Define bit # 1 
		///		Bit pattern is:
		///			0000 0000 0000 0000 0000 0000 0000 00VU 
		///		where
		///			U - user define bit # 1
		///			V - user define bit # 2
		/// </summary>
		/// <returns>true if User Define bit#1 is on, otherwise false</returns>
		public bool IsUser1()
		{
			if ( ( ui32Raw & 0b00000000000000000000000000000001 ) != 0 )
				return true;
			return false;
		}
		/// <summary>
		/// ResetUser1 - reset the User Define bit # 1 
		///		Bit pattern is:
		///			0000 0000 0000 0000 0000 0000 0000 00VU 
		///		where
		///			U - user define bit # 1
		///			V - user define bit # 2
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int ResetUser1()
		{
			ui32Raw		&= 0b11111111111111111111111111111110;
			return 0;
		}
		/// <summary>
		/// SetUser2 - set the User Define bit # 2 
		///		Bit pattern is:
		///			0000 0000 0000 0000 0000 0000 0000 00VU 
		///		where
		///			U - user define bit # 1
		///			V - user define bit # 2
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int SetUser2()
		{
			ui32Raw		|= 0b00000000000000000000000000000010;
			return 0;
		}
		/// <summary>
		/// IsUser2 - check the User Define bit # 2 
		///		Bit pattern is:
		///			0000 0000 0000 0000 0000 0000 0000 00VU 
		///		where
		///			U - user define bit # 1
		///			V - user define bit # 2
		/// </summary>
		/// <returns>true if User Define bit#1 is on, otherwise false</returns>
		public bool IsUser2()
		{
			if ( ( ui32Raw & 0b00000000000000000000000000000010 ) != 0 )
				return true;
			return false;
		}
		/// <summary>
		/// ResetUser2 - reset the User Define bit # 2 
		///		Bit pattern is:
		///			0000 0000 0000 0000 0000 0000 0000 00VU 
		///		where
		///			U - user define bit # 1
		///			V - user define bit # 2
		/// </summary>
		/// <returns>always return 0 (success)</returns>
		public int ResetUser2()
		{
			ui32Raw		&= 0b11111111111111111111111111111101;
			return 0;
		}
		/// <summary>
		/// ตรวจสอบคำเป็น-คำตาย
		/// </summary>
		/// <param name="ctConsonant"></param>
		/// <param name="ui32VowelSound">รหัสเสียงสระ, see ThaiVowelSound</param>
		/// <param name="CtSpellingConsonant"></param>
		/// <returns></returns>
		public static bool IsDeadSyllable
								(	CharType ctConsonant, 
									UInt32 ui32VowelSound, 
									CharType CtSpellingConsonant
								)
		{
			UInt32 ui32SpellCode = CtSpellingConsonant.GetSpellingConsonant();
			if ( ui32SpellCode == ThaiSpellingConsonantCode.ui32ThSpellingCode_KOKA )
			{ 
				if ( ThaiVOWELSOUND.isShort(ui32VowelSound) )
					return true;
				else
					return false;
			}
			else if (	(ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KONG )
					||	(ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOM )
					||	(ui32SpellCode==ThaiSpellingConsonantCode.ui32ThSpellingCode_KOD )
					)
			{
				return true;
			}
			return false;
		}
//		public CharType(char c)
//		{
//			SetAll(c);
//		}
		public CharType()
		{
			Reset();
		}
		/// <summary>
		/// Set all CharType values (except User Define bits)
		/// </summary>
		/// <param name="c"></param>
		/// <returns>0 upon successful, otherwise false</returns>
		public int SetAll(char c)
		{
			bool bConsonantHigh=false;
			bool bConsonantNormal=false;
			bool bConsonantSingle=false;
			bool bConsonantPair=false;
			bool bEnConsonant=false;
			bool bLeadingVowel=false;
			bool bFollowingVowel=false;
			bool bRuLuVowel=false;
			bool bOangVowel=false;
			bool bEnVowel=false;
			bool bToneMark = false;
			bool bSymbol=false;
            ui32Raw = 0;

			if ( EnClass.isEnCharacter(c) )
			{
				SetEn(true);
				if ( char.IsLetter(c) )
					bEnConsonant = true;
				if ( EnClass.isVowel(c) )
					bEnVowel = true;
				if (	Char.IsPunctuation(c) 
					||	Char.IsSymbol(c)
				   )
					bSymbol = true;
				if ( Char.IsDigit(c) )
					SetDigit();
				if ( Char.IsWhiteSpace(c) )
					SetSpace(c);
			}
			else if (ThaiClass.IsThaiCharacter(c) )
			{
				SetThai(true);
				if ( ThaiClass.IsConsonant(c))
				{
					if (ThaiClass.IsConsonantHigh(c) )
						bConsonantHigh = true;
					else if ( ThaiClass.IsConsonantNormal(c) )
						bConsonantNormal = true;
					else if ( ThaiClass.IsConsonantSingle(c) )
						bConsonantSingle = true;
					else
						bConsonantPair = true;
				}
				else if ( ThaiClass.IsLeadingVowel(c) )
				{
					bLeadingVowel = true;
				}
				else if ( ThaiClass.IsFollowingVowel(c) )
				{
					bFollowingVowel = true;
				}
				else if (	( c == ThaiClass.THAI_CHARACTER_RU )
						||	( c == ThaiClass.THAI_CHARACTER_LU )
						)
				{
					bRuLuVowel = true;
				}
				else if ( c == ThaiClass.THAI_CHARACTER_O_ANG )
				{
					bOangVowel = true;
				}
                else if (ThaiClass.IsTonemark(c))
                {
                    bToneMark = true;
                }
				else if ( ThaiClass.IsSymbol(c) )
                {
                    bSymbol = true;
                }
				else if ( ThaiClass.IsDigit(c) )
					SetDigit();
            }
		
			SetConsonant(	bConsonantHigh /* bHigh */, 
							bConsonantNormal /* bNormal */, 
							bConsonantSingle /* bSingle */, 
							bConsonantPair /* bPair */,
							bEnConsonant /*bEnConsonant */
						);
			SetVowel(	bLeadingVowel /*  bLeading*/,
						bFollowingVowel /* bFollowing */,
						bRuLuVowel /* bRuLu */,
						bOangVowel /* bOang */,
						bEnVowel /* bEnVowel */
					);
			if ( bToneMark ) SetToneMark();
			if ( bSymbol ) SetSymbol();
			UInt32 ui32Code	= ThaiSpellingConsonantCode.GetSpellingConsonantCode(c);
			SetSpellingConsonant(ui32Code);
			return 0;
		}
	}
}
