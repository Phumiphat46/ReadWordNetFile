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
/// <summary>CanMix - class ConMix</summary>
/// <remarks>
/// 1 2025-05-01 Sarayut Chaisuriya Create on c#
/// </remarks>
/// 

namespace ThaiNLPTool
{
	class ConsonantOptionArray
	{
		public static int iLength=48;
		public char	cControlConsonant;
		bool[] bOptions_arr=new bool[iLength];
		/// <summary>
		/// ConsonantOptionArray - Constructor, all map value will be false
		/// </summary>
		/// <param name="cControlConsonant">must be Thai Consonant</param>
		public ConsonantOptionArray(char cConsonant)
		{
			cControlConsonant = cConsonant;
			int i;
			for ( i=0; i<iLength; i++ )
				bOptions_arr[i] = false;
		}
		/// <summary>
		/// setCharOption - Set option to true based on char code
		/// </summary>
		/// <param name="c"></param>
		/// <returns>0 for success, otherwise -1</returns>
		public int setCharOption(char c)
		{
			if (	( c<ThaiClass.THAI_CHARACTER_KO_KAI )
				||	( c>ThaiClass.THAI_CHARACTER_HO_NOKHUK )
				)	/* out of thai consonant range */
				goto labError;

			UInt16 uiMap=(UInt16 )c;
			uiMap = (UInt16 )(uiMap - (UInt16 )0x0E00);
			bOptions_arr[uiMap] = true;
			return 0;
		labError:
			return -1;
		}
		/// <summary>
		/// setCharOption - Set option to true based on char code
		/// </summary>
		/// <param name="c"></param>
		/// <returns>0 for success, otherwise -1</returns>
		public int setCharOption(int iIndex)
		{
			if ( iIndex>=iLength )	/* out of thai consonant range */
				goto labError;

			bOptions_arr[iIndex] = true;
			return 0;
		labError:
			return -1;
		}
		/// <summary>
		/// getCharOption - get option value (true or false) based on the given char 
		/// </summary>
		/// <param name="c"></param>
		/// <returns>option value, true or false, for all out of range will get false return</returns>
		public bool getCharOption(char c)
		{
			if (	( c<ThaiClass.THAI_CHARACTER_KO_KAI )
				||	( c>ThaiClass.THAI_CHARACTER_HO_NOKHUK )
				)	/* out of thai consonant range */
				return false;

			UInt16 uiMap=(UInt16 )c;
			uiMap = (UInt16 )(uiMap - (UInt16 )0x0E00);

			return bOptions_arr[uiMap];
		}
		/// <summary>
		/// getCharOption - get option value (true or false) based on the given index (0-47)
		/// </summary>
		/// <param name="iIndex"></param>
		/// <returns>option value, true or false, for all out of range will get false return</returns>
		public bool getCharOption(UInt16 iIndex)
		{
			if ( iIndex>=iLength )	/* out of thai consonant range */
				return false;

			return bOptions_arr[iIndex];
		}
	}
}
