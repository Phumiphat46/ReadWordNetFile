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
	class ThaiSpellingConsonantCode
	{
		private const UInt32 ui32MaskZero			= 0b11111111111100001111111111111111;
		private const UInt32 ui32MaskOne			= 0b00000000000011110000000000000000;

		public const UInt32 ui32ThSpellingCode_KOKA = 0b00000000000010010000000000000000;	/* แม่ ก กา */
		public const UInt32 ui32ThSpellingCode_KOK  = 0b00000000000000010000000000000000;	/* แม่ กก */
		public const UInt32 ui32ThSpellingCode_KOD  = 0b00000000000000100000000000000000;	/* แม่ กด */
		public const UInt32 ui32ThSpellingCode_KOB  = 0b00000000000000110000000000000000;	/* แม่ กบ */
		public const UInt32 ui32ThSpellingCode_KONG = 0b00000000000001000000000000000000;	/* แม่ กง */
		public const UInt32 ui32ThSpellingCode_KOM  = 0b00000000000001010000000000000000;	/* แม่ กม */
		public const UInt32 ui32ThSpellingCode_KOY  = 0b00000000000001100000000000000000;	/* แม่ เกย */
		public const UInt32 ui32ThSpellingCode_KOW  = 0b00000000000001110000000000000000;	/* แม่ เกอว */
		public const UInt32 ui32ThSpellingCode_KON  = 0b00000000000010000000000000000000;	/* แม่ กน */
		public const UInt32 ui32ThSpellingCode_NONE = 0b00000000000000000000000000000000;	/* unknown code */
		public static string ToString(UInt32 ui32Code)
		{
			ui32Code &= ui32MaskOne;
			if ( ui32Code == ui32ThSpellingCode_KOKA )
				return "ก กา";
			else if ( ui32Code == ui32ThSpellingCode_KOK )
				return "กก";
			else if ( ui32Code == ui32ThSpellingCode_KOD )
				return "กด";
			else if ( ui32Code == ui32ThSpellingCode_KOB )
				return "กบ";
			else if ( ui32Code == ui32ThSpellingCode_KONG )
				return "กง";
			else if ( ui32Code == ui32ThSpellingCode_KOM )
				return "กม";
			else if ( ui32Code == ui32ThSpellingCode_KON )
				return "กน";
			else if ( ui32Code == ui32ThSpellingCode_KOY )
				return "เกย";
			else if ( ui32Code == ui32ThSpellingCode_KOW )
				return "เกอว";
			return "";
		}
        /// <summary>
        /// List of Thai Spelling consonant code, 
        /// </summary>
   	    static UInt32[] ui32SpellingConsonantCodeList_arr=
        { 
			/* 0E01 */
			ui32ThSpellingCode_KOK,		/* 0E01 KO_KAI */
			ui32ThSpellingCode_KOK,		/* 0E02 KHO_KAI */
			ui32ThSpellingCode_KOK,		/* KHO_KHUAT */
			ui32ThSpellingCode_KOK,		/* KHO_KWAI */
			ui32ThSpellingCode_KOK,		/* KHO_KHON */
			ui32ThSpellingCode_KOK,		/* KHO_RAKHANG */
			ui32ThSpellingCode_KONG,	/* NGO_NGU */
			ui32ThSpellingCode_KOD,		/* CHO_CHAN */
			ui32ThSpellingCode_NONE,	/* CHO_CHING */
			ui32ThSpellingCode_KOD,		/* CHO_CHANG */
			ui32ThSpellingCode_KOD,		/* SO_SO */
			ui32ThSpellingCode_KOD,		/* CHO_CHOE */
			ui32ThSpellingCode_KON,		/* YO_YING */
			ui32ThSpellingCode_KOD,		/* DO_CHADA */
			ui32ThSpellingCode_KOD,		/* 0E0F TO_PATAK */
			/* 0E10 */
			ui32ThSpellingCode_KOD,		/* 0E10 THO_THAN */
			ui32ThSpellingCode_KOD,		/* 0E11 THO_NANGMONTHO */
			ui32ThSpellingCode_KOD,		/* 0E12 THO_PHUTHAO */
			ui32ThSpellingCode_KON,		/* NO_NEN */
			ui32ThSpellingCode_KOD,		/* DO_DEK */
			ui32ThSpellingCode_KOD,		/* TO_TAO */
			ui32ThSpellingCode_KOD,		/* THO_THUNG */
			ui32ThSpellingCode_KOD,		/* TO_THAHAN */
			ui32ThSpellingCode_KOD,		/* THO_THONG */
			ui32ThSpellingCode_KON,		/* NO_NU */
			ui32ThSpellingCode_KOB,		/* BO_BAIMAI */
			ui32ThSpellingCode_KOB,		/* PO_PLA */
			ui32ThSpellingCode_NONE,	/* PHO_PHUNG */
			ui32ThSpellingCode_NONE,	/* FO_FA */
			ui32ThSpellingCode_KOB,		/* PHO_PHAN */
			ui32ThSpellingCode_KOB,		/* 0E1F FO_FAN */
			/* 0E20 */
			ui32ThSpellingCode_KOB,		/* 0E20 PHO_SAMPHAO */
			ui32ThSpellingCode_KOM,		/* 0E21 MO_MA */
			ui32ThSpellingCode_KOY,		/* 0E22 YO_YAK */
			ui32ThSpellingCode_KON,		/* RO_RUA */
			ui32ThSpellingCode_NONE,	/* RU */
			ui32ThSpellingCode_KON,		/* LO_LING */
			ui32ThSpellingCode_NONE,	/* LU */
			ui32ThSpellingCode_KOW,		/* WO_WAEN */
			ui32ThSpellingCode_KOD,		/* SO_SALA */
			ui32ThSpellingCode_KOD,		/* SO_RUSI */
			ui32ThSpellingCode_KOD,		/* SO_SUA */
			ui32ThSpellingCode_NONE,	/* HO_HIP */
			ui32ThSpellingCode_KON,		/* LO_CHULA */
			ui32ThSpellingCode_NONE,	/* O_ANG */
			ui32ThSpellingCode_NONE		/* OE2E HO_NOKHUK */
        };
		/// <summary>
		/// GetSpellingCosonantCode - calculate consonant code from char
		/// </summary>
		/// <param name="c">return spelling consonant code on success, otherwise 0 for error/unknown</param>
		public static UInt32 GetSpellingConsonantCode(char c)
		{
			UInt16 ui16c;
            ui16c = (UInt16 )c;
			if (	( ui16c >= 0x0E01 /*KO_KAI*/ )
				&&	( ui16c <= 0x0E2E /* HO_NOKHUK */ )
			   )
			{
				return ui32SpellingConsonantCodeList_arr[ui16c - 0x0E01];
			}
			/*
			 * Error, unknown code
			 */
			return 0;
		}
	}
}
