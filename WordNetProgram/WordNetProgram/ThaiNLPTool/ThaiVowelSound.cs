using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ThaiNLPTool
{
	/// <summary>
	/// รหัสเสียงสระไทย -There are the 32 vowel sounds in Thai, along with their names in both Thai and English:
	/// </summary>
	public class ThaiVOWELSOUND
	{
		public const UInt32 VOWELSOUND_NONE=0;
		/// <summary>
		/// อะ (a)
		/// </summary>
		public const UInt32 VOWELSOUND_A=1;
		/// <summary>
		/// อา (aa)
		/// </summary>
		public const UInt32 VOWELSOUND_AA=2;
		/// <summary>
		/// อิ (i)
		/// </summary>
		public const UInt32 VOWELSOUND_I=3;
		/// <summary>
		/// อี (ii)
		/// </summary>
		public const UInt32 VOWELSOUND_II=4;
		/// <summary>
		/// อึ (ue)
		/// </summary>
		public const UInt32 VOWELSOUND_Ue=5;
		/// <summary>
		/// อือ (uue)
		/// </summary>
		public const UInt32 VOWELSOUND_Uee=6;
		/// <summary>
		/// อุ (u)
		/// </summary>
		public const UInt32 VOWELSOUND_U=7;
		/// <summary>
		/// อู (uu)
		/// </summary>
		public const UInt32 VOWELSOUND_UU=8;

		/// <summary>
		/// เอะ (e)
		/// </summary>
		public const UInt32 VOWELSOUND_E=9;

		/// <summary>
		/// เอ (ee)
		/// </summary>
		public const UInt32 VOWELSOUND_EE=10;
		/// <summary>
		/// 	แอะ (ae)
		/// </summary>
		public const UInt32 VOWELSOUND_AE=11;
		/// <summary>
		/// แอ (aee)
		/// </summary>
		public const UInt32 VOWELSOUND_AEE=12;
		/// <summary>
		/// โอะ (o)
		/// </summary>
		public const UInt32 VOWELSOUND_O=13;
		/// <summary>
		/// โอ (oo)
		/// </summary>
		public const UInt32 VOWELSOUND_OO=14;
		/// <summary>
		/// เอาะ (aw)
		/// </summary>
		public const UInt32 VOWELSOUND_AW= 15;
		/// <summary>
		/// ออ (aw)
		/// </summary>
		public const UInt32 VOWELSOUND_AAW=16;
		/// <summary>
		/// เออะ (oe)
		/// </summary>
		public const UInt32 VOWELSOUND_OE=17;
		/// <summary>
		/// เออ (oee)
		/// </summary>
		public const UInt32 VOWELSOUND_OEE=18;
		/// <summary>
		/// เอียะ (ia)
		/// </summary>
		public const UInt32 VOWELSOUND_IA=19;
		/// <summary>
		/// เอีย (iaa)
		/// </summary>
		public const UInt32 VOWELSOUND_IAA=20;
		/// <summary>
		/// เอือะ (uea)
		/// </summary>
		public const UInt32 VOWELSOUND_UEA=21;
		/// <summary>
		/// เอือ (ueaa)
		/// </summary>
		public const UInt32 VOWELSOUND_UEAA=22;
		/// <summary>
		/// อัวะ (ua)
		/// </summary>
		public const UInt32 VOWELSOUND_UA=23;
		/// <summary>
		/// อัว (uaa)
		/// </summary>
		public const UInt32 VOWELSOUND_UAA=24;
		/// <summary>
		/// ฤ (ru)
		/// </summary>
		public const UInt32 VOWELSOUND_RU=25;
		/// <summary>
		/// ฤา (rue)
		/// </summary>
		public const UInt32 VOWELSOUND_RUE=26;
		/// <summary>
		/// ฦ (lu)
		/// </summary>
		public const UInt32 VOWELSOUND_LU=27;
		/// <summary>
		/// ฦา (lue)
		/// </summary>
		public const UInt32 VOWELSOUND_LUE=28;
		/// <summary>
		/// ไอ (ai)
		/// </summary>
		public const UInt32 VOWELSOUND_AI_MAI_MUAN=29;
		/// <summary>
		/// ใอ (ai)
		/// </summary>
		public const UInt32 VOWELSOUND_AI_MAI_MALAI=30;
		/// <summary>
		/// เอา (ao)
		/// </summary>
		public const UInt32 VOWELSOUND_AO=31;
		/// <summary>
		/// อำ (am)
		/// </summary>
		public const UInt32 VOWELSOUND_AM=32;
		/// <summary>
		/// ตารางแยกประเภท เสียงสระแบบ เสียงสัน=0, เสียงยาว=1
		/// </summary>
		private static int[] iShortLong_arr=
		{
			/*	0		1		2		3		4		5		6		7	*/
			/*	none		อะ		อา		อิ		อี		อึ		อื		อุ	*/
				-1,		0,		1,		0,		1,		0,		1,		0,

			/*	8		9		10		11		12		13		14		15	*/
			/*	อู		เอะ		เอ		แอะ		แอ		โอะ		โอ		เอาะ	*/
				1,		0,		1,		0,		1,		0,		1,		0,

			/*	16		17		18		19		20		21		22		23	*/
			/*	ออ		เออะ		เออ		เอียะ		เอีย		เอือะ		เอือ		อัวะ	*/
				1,		0,		1,		0,		1,		0,		1,		0,

			/*	24		25		26		27		28		29		30		31	*/
			/*	อัว		ฤ		ฤา		ฦ		ฦๅ		ไอ		ใอ		เอา	*/
				1,		0,		1,		1,		1,		1,		1,		1,

			/*	32	*/
			/*	อำ	*/
				1
		};
		/// <summary>
		/// แยกแยะว่า เป็นสระเสียงสั้นหรือเสียงยาวโดยใช้ตาราง iShortLong_arr
		/// </summary>
		/// <param name="ui32Code"></param>
		/// <returns>true for if short vowel, otherwise false. Also return false on error/returns>
		public static bool isShort(UInt32 ui32Code)
		{
			if (	(  ui32Code <=0 )
				||	( ui32Code>=iShortLong_arr.Length )
				)
				return false;
			if ( iShortLong_arr[ui32Code]==0 )
				return true;
			return false;
		}
		/// <summary>
		/// แยกแยะว่า เป็นสระเสียงสั้นหรือเสียงยาวโดยใช้ตาราง iShortLong_arr
		/// </summary>
		/// <param name="ui32Code"></param>
		/// <returns>true for if long vowel, otherwise false<. Also return false on error/returns>
		public static bool isLong(UInt32 ui32Code)
		{
			if (	(  ui32Code <=0 )
				||	( ui32Code>=iShortLong_arr.Length )
				)
				return false;
			if ( iShortLong_arr[ui32Code]==1 )
				return true;
			return false;
		}
	}
}
