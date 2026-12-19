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
    class ThaiClass
    {
        public const char THAI_CHARACTER_KO_KAI = (char)0x0E01;
        public const char THAI_CHARACTER_KHO_KAI = (char)0x0E02;
        public const char THAI_CHARACTER_KHO_KHUAT = (char)0x0E03;
        public const char THAI_CHARACTER_KHO_KWAI = (char)0x0E04;
        public const char THAI_CHARACTER_KHO_KHON = (char)0x0E05;
        public const char THAI_CHARACTER_KHO_RAKHANG = (char)0x0E06;
        public const char THAI_CHARACTER_NGO_NGU = (char)0x0E07;
        public const char THAI_CHARACTER_CHO_CHAN = (char)0x0E08;
        public const char THAI_CHARACTER_CHO_CHING = (char)0x0E09;
        public const char THAI_CHARACTER_CHO_CHANG = (char)0x0E0A;
        public const char THAI_CHARACTER_SO_SO = (char)0x0E0B;
        public const char THAI_CHARACTER_CHO_CHOE = (char)0x0E0C;
        public const char THAI_CHARACTER_YO_YING = (char)0x0E0D;
        public const char THAI_CHARACTER_DO_CHADA = (char)0x0E0E;
        public const char THAI_CHARACTER_TO_PATAK = (char)0x0E0F;
        public const char THAI_CHARACTER_THO_THAN = (char)0x0E10;
        public const char THAI_CHARACTER_THO_NANGMONTHO = (char)0x0E11;
        public const char THAI_CHARACTER_THO_PHUTHAO = (char)0x0E12;
        public const char THAI_CHARACTER_NO_NEN = (char)0x0E13;
        public const char THAI_CHARACTER_DO_DEK = (char)0x0E14;
        public const char THAI_CHARACTER_TO_TAO = (char)0x0E15;
        public const char THAI_CHARACTER_THO_THUNG = (char)0x0E16;
        public const char THAI_CHARACTER_TO_THAHAN = (char)0x0E17;
        public const char THAI_CHARACTER_THO_THONG = (char)0x0E18;
        public const char THAI_CHARACTER_NO_NU = (char)0x0E19;
        public const char THAI_CHARACTER_BO_BAIMAI = (char)0x0E1A;
        public const char THAI_CHARACTER_PO_PLA = (char)0x0E1B;
        public const char THAI_CHARACTER_PHO_PHUNG = (char)0x0E1C;
        public const char THAI_CHARACTER_FO_FA = (char)0x0E1D;
        public const char THAI_CHARACTER_PHO_PHAN = (char)0x0E1E;
        public const char THAI_CHARACTER_FO_FAN = (char)0x0E1F;
        public const char THAI_CHARACTER_PHO_SAMPHAO = (char)0x0E20;
        public const char THAI_CHARACTER_MO_MA = (char)0x0E21;
        public const char THAI_CHARACTER_YO_YAK = (char)0x0E22;
        public const char THAI_CHARACTER_RO_RUA = (char)0x0E23;
        public const char THAI_CHARACTER_RU = (char)0x0E24;
        public const char THAI_CHARACTER_LO_LING = (char)0x0E25;
        public const char THAI_CHARACTER_LU = (char)0x0E26;
        public const char THAI_CHARACTER_WO_WAEN = (char)0x0E27;
        public const char THAI_CHARACTER_SO_SALA = (char)0x0E28;
        public const char THAI_CHARACTER_SO_RUSI = (char)0x0E29;
        public const char THAI_CHARACTER_SO_SUA = (char)0x0E2A;
        public const char THAI_CHARACTER_HO_HIP = (char)0x0E2B;
        public const char THAI_CHARACTER_LO_CHULA = (char)0x0E2C;
        public const char THAI_CHARACTER_O_ANG = (char)0x0E2D;
        public const char THAI_CHARACTER_HO_NOKHUK = (char)0x0E2E;
        public const char THAI_CHARACTER_PAIYANNOI = (char)0x0E2F;

        public const char THAI_CHARACTER_SARA_A = (char)0x0E30;         // อะ
        public const char THAI_CHARACTER_MAI_HANAKAT = (char)0x0E31;    // อั ไม้หันอากาศ
        public const char THAI_CHARACTER_SARA_AA = (char)0x0E32;        // อา
        public const char THAI_CHARACTER_SARA_AM = (char)0x0E33;        // อำ
        public const char THAI_CHARACTER_SARA_I = (char)0x0E34;         // อิ
        public const char THAI_CHARACTER_SARA_II = (char)0x0E35;        // อี
        public const char THAI_CHARACTER_SARA_UE = (char)0x0E36;        // อึ
        public const char THAI_CHARACTER_SARA_UEE = (char)0x0E37;       // อื
        public const char THAI_CHARACTER_SARA_U = (char)0x0E38;         // อุ
        public const char THAI_CHARACTER_SARA_UU = (char)0x0E39;        // อู
        public const char THAI_CHARACTER_PHINTHU = (char)0x0E3A;        // อฺ
        public const char THAI_CHARACTER_SYMBOL_BAHT = (char)0x0E3F;    // ฿

        public const char THAI_CHARACTER_SARA_E = (char)0x0E40;             // เอ
        public const char THAI_CHARACTER_SARA_AE = (char)0x0E41;            // แอ
        public const char THAI_CHARACTER_SARA_O = (char)0x0E42;             // โ
        public const char THAI_CHARACTER_SARA_AI_MAIMUAN = (char)0x0E43;    // ใอ
        public const char THAI_CHARACTER_SARA_AI_MAIMALAI = (char)0x0E44;   // ไอ
        public const char THAI_CHARACTER_LAKKHANGYAO = (char)0x0E45;        // ๅ
        public const char THAI_CHARACTER_MAIYAMOK = (char)0x0E46;           // q
        public const char THAI_CHARACTER_MAI_TAIKHU = (char)0x0E47;         // ็
        public const char THAI_CHARACTER_MAI_EK = (char)0x0E48;             // อ่ เอก
        public const char THAI_CHARACTER_MAI_THO = (char)0x0E49;            // อ้ โท
        public const char THAI_CHARACTER_MAI_TRI = (char)0x0E4A;            // อ๊ ตรี
        public const char THAI_CHARACTER_MAI_CHATTAWA = (char)0x0E4B;       // อ๋ จัตวา
        public const char THAI_CHARACTER_THANTHAKHAT = (char)0x0E4C;        // อ์ ทัณฑฆาต 
        public const char THAI_CHARACTER_NIKHAHIT = (char)0x0E4D;
        public const char THAI_CHARACTER_YAMAKKAN = (char)0x0E4E;           // ฯ
        public const char THAI_CHARACTER_FONGMAN = (char)0x0E4F;

        public const char THAI_DIGIT_ZERO = (char)0x0E50;
        public const char THAI_DIGIT_ONE = (char)0x0E51;
        public const char THAI_DIGIT_TWO = (char)0x0E52;
        public const char THAI_DIGIT_THREE = (char)0x0E53;
        public const char THAI_DIGIT_FOUR = (char)0x0E54;
        public const char THAI_DIGIT_FIVE = (char)0x0E55;
        public const char THAI_DIGIT_SIX = (char)0x0E56;
        public const char THAI_DIGIT_SEVEN = (char)0x0E57;
        public const char THAI_DIGIT_EIGHT = (char)0x0E58;
        public const char THAI_DIGIT_NINE = (char)0x0E59;
        public const char THAI_CHARACTER_ANGKHANKHU = (char)0x0E5A;
        public const char THAI_CHARACTER_KHOMUT = (char)0x0E5B;
        /* รหัสเเสียงตัวสะกดไทย */
        public const ushort THAI_SPELLING_CONSONANTCODE_NONE = 0;
        public const ushort THAI_SPELLING_CONSONANTCODE_KOKA = 1;   // ก กา
        public const ushort THAI_SPELLING_CONSONANTCODE_KOK = 2;    // กก 
        public const ushort THAI_SPELLING_CONSONANTCODE_KONG = 3;   // กง
        public const ushort THAI_SPELLING_CONSONANTCODE_KOD = 4;    // กด
        public const ushort THAI_SPELLING_CONSONANTCODE_KOB = 5;    // กบ
        public const ushort THAI_SPELLING_CONSONANTCODE_KON = 6;    // กน
        public const ushort THAI_SPELLING_CONSONANTCODE_KOM = 7;    // กม
        public const ushort THAI_SPELLING_CONSONANTCODE_KOY = 8;    // เกย
        public const ushort THAI_SPELLING_CONSONANTCODE_KOW = 9;    // เกอว
        /// <summary>
        /// Thai Chinease mode
        /// </summary>
        private static bool bThaiChinease=false;
        /**
        @brief ui8ArrThai/2ndSpellCons_Thcs[] - Decision table, align with TIS-620
	        0 for all non-thai consonant
	        1-for Thai consonants which CANNOT use as 2nd spelling consonant
	        2 for Thai consonants which can use as 2nd spelling consonant
        @version
 	        1 2016-04-10 Sarayut Chaisuriya Create\n
        @image html ref_tis620.jpg "TIS-620 Code Chart"
        */
        static UInt32[] ui8ArrThai2ndSpellCons_Thcs = new UInt32[48]
        {
        /*       00   01     02    03    04   05    06   07    08    09    0A     0B    0C   0D    0E    0F */
        /* 00 */ 0,   2,    2,    1,    2,   2,    1,    2,    2,    1,    2,    2,    1,   1,    1,  1, /* 00 */
		/* 00    -     ก      ข      ฃ     ค     ฅ     ฆ      ง      จ      ฉ     ช      ซ     ฌ    ญ     ฎ     ฏ     00 */
        /* 01 */ 1,    2,    1,    1,   2,   2,    2,    2,    2,    2,    2,    2,    1,   1,    2,  2, /* 01 */
		/* 01    ฐ      ฑ     ฒ      ณ    ด     ต     ถ      ท      ธ     น      บ      ป      ผ     ฝ     พ    ฟ     01 */
        /* 02 */ 1,    2,    2,    2,   1,   2,    1,    2,    1,    1,    2,    1,    1,   1,    1,   0 /* 02 */
		/* 02    ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -     02 */
            /*  00   01     02    03    04   05    06   07    08    09    0A     0B    0C   0D    0E    0F */
        };
        public static bool CanBe2ndSpellingConsonant(char c)
        {
            UInt32 offset = (UInt32)(c) - 0x0e00;
            if ( offset < 0x0030 )
            {
                switch (ui8ArrThai2ndSpellCons_Thcs[offset])
                {
                    case 2: return true;
                    default: return false;
                }
            }
            return false;
        }
        /// Character clasification: is Thai Character
        /// 
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true for thai, else false</returns>
        public static bool IsThaiCharacter(char c)
        {
            UInt16 ui16Block;
            ui16Block = (UInt16)(0x0FF80 & (UInt16)c);
            if (ui16Block == 0x0E00)
                return true;
            else
                return false;
        }
        /// <summary>
        /// IsThaiPhase - test the input string is all Thai Character
        /// </summary>
        /// <param name="strInput"></param>
        /// <returns>true for thai, else false</returns>
        public static bool IsThaiPhase([System.Diagnostics.CodeAnalysis.NotNull] string strInput)
        {
            foreach (char cCurr in strInput)
            {
                if (!IsThaiCharacter(cCurr))
                    return false;
            }
            return true;
        }
        /// <summary>
        /// List of ThaiDigits
        /// </summary>
   	    static char[] cThaiDigitList_arr =
        {
            THAI_DIGIT_ZERO,    /* ๐ */
            THAI_DIGIT_ONE,     /* ๑ */
            THAI_DIGIT_TWO,     /* ๒ */
            THAI_DIGIT_THREE,   /* ๓ */
            THAI_DIGIT_FOUR,    /* ๔ */
            THAI_DIGIT_FIVE,    /* ๕ */
            THAI_DIGIT_SIX,     /* ๖ */
            THAI_DIGIT_SEVEN,   /* ๗ */
            THAI_DIGIT_EIGHT,   /* ๘ */
            THAI_DIGIT_NINE     /* ๙ */
        };
        /// <summary>
        /// isthaiDigit - classification : thai digit check เลยไทย
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if thai digit, otherwise false</returns>
        public static bool IsDigit(char c)
        {
            foreach (char cCheck in cThaiDigitList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of ThaiSymbol
        /// </summary>
   	    static char[] cThaiSymbolList_arr =
        {
            THAI_CHARACTER_PAIYANNOI,
            THAI_CHARACTER_SYMBOL_BAHT,
            THAI_CHARACTER_YAMAKKAN,
            THAI_CHARACTER_FONGMAN,
            THAI_CHARACTER_ANGKHANKHU,
            THAI_CHARACTER_KHOMUT
        };
        /// <summary>
        /// IsSymbol - classification : thai symbol
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if thai symbol, otherwise false</returns>
        public static bool IsSymbol(char c)
        {
            foreach (char cCheck in cThaiSymbolList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of Thai Single consonant, อักษรเดี่ยว
        ///    งูใหญ่นอนอยู่ ณ ริมวัดโมฬีโลก
        /// </summary>
   	    static char[] cConsonantSingleList_arr =
        {
            THAI_CHARACTER_NGO_NGU,     /* ง THAI_CHARACTER_NGO_NGU */
            THAI_CHARACTER_YO_YING,     /* ญ THAI_CHARACTER_YO_YING */
            THAI_CHARACTER_NO_NEN,      /* ณ THAI_CHARACTER_NO_NEN */
            THAI_CHARACTER_NO_NU,       /* น THAI_CHARACTER_NO_NU */
            THAI_CHARACTER_MO_MA,       /* ม THAI_CHARACTER_MO_MA */
            THAI_CHARACTER_YO_YAK,      /* ย THAI_CHARACTER_YO_YAK */
            THAI_CHARACTER_RO_RUA,      /* ร THAI_CHARACTER_RO_RUA */
            THAI_CHARACTER_LO_LING,     /* ล THAI_CHARACTER_LO_LING */
            THAI_CHARACTER_WO_WAEN,     /* ว THAI_CHARACTER_WO_WAEN */
            THAI_CHARACTER_LO_CHULA     /* ฬ THAI_CHARACTER_LO_CHULA */
        };
        /// <summary>
        /// isconsonantSingle - classification : thai consonant, low - single class อักษรเดี่ยว
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if thai consonant-single, otherwise false</returns>
        public static bool IsConsonantSingle(char c)
        {
            foreach (char cCheck in cConsonantSingleList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of ThaiSingle consonant, อักษรเคู่
        /// </summary>
   	    static char[] cConsonantHasPairList_arr =
        {
            THAI_CHARACTER_KHO_KWAI,        /* ค */
            THAI_CHARACTER_KHO_KHON,        /* ฅ */
            THAI_CHARACTER_KHO_RAKHANG,     /* ฆ */
            THAI_CHARACTER_CHO_CHANG,       /* ช */
            THAI_CHARACTER_SO_SO,           /* ซ */
            THAI_CHARACTER_CHO_CHOE,        /* ฌ */
            THAI_CHARACTER_THO_NANGMONTHO,  /* ฑ */
            THAI_CHARACTER_THO_PHUTHAO,     /* ฒ */
            THAI_CHARACTER_TO_THAHAN,       /* ท */
            THAI_CHARACTER_THO_THONG,       /* ธ */
            THAI_CHARACTER_PHO_PHAN,        /* พ */
            THAI_CHARACTER_FO_FAN,          /* ฟ */
            THAI_CHARACTER_PHO_SAMPHAO,     /* ภ */
            THAI_CHARACTER_HO_NOKHUK        /* ฮ */
        };
        /// <summary>
        /// IsConsonantHasPair - classification : thai consonant, low + has pair class อักษรคู่
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if thai consonant-has pair, otherwise false</returns>
        public static bool IsConsonantHasPair(char c)
        {
            foreach (char cCheck in cConsonantHasPairList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of Thai Normal Consonant, อักษรกลาง
        /// </summary>
   	    static char[] cConsonantNormalList_arr =
        {
            THAI_CHARACTER_KO_KAI,      /* ก */
            THAI_CHARACTER_CHO_CHAN,    /* จ */
            THAI_CHARACTER_DO_CHADA,    /* ฎ */
            THAI_CHARACTER_TO_PATAK,    /* ฏ */
            THAI_CHARACTER_DO_DEK,      /* ด */
            THAI_CHARACTER_TO_TAO,      /* ต */
            THAI_CHARACTER_BO_BAIMAI,   /* บ */
            THAI_CHARACTER_PO_PLA,      /* ป */
            THAI_CHARACTER_O_ANG        /* อ */
        };
        /// <summary>
        /// IsConsonantNormal - classification : thai consonant, normal class, อักษรกลาง
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if thai consonant - normal, otherwise false</returns>
        public static bool IsConsonantNormal(char c)
        {
            foreach (char cCheck in cConsonantNormalList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of Thai High Consonant, อักษรสูง
        ///     ฃวดของฉันใส่ถุงผ้าฝากให้เศรษฐี
        /// </summary>
        static char[] cConsonantHighList_arr =
        {
            THAI_CHARACTER_KHO_KAI,     /* ข  */
            THAI_CHARACTER_KHO_KHUAT,   /* ฃ  */
            THAI_CHARACTER_CHO_CHING,   /* ฉ  */
            THAI_CHARACTER_THO_THAN,    /* ฐ  */
            THAI_CHARACTER_THO_THUNG,   /* ถ  */
            THAI_CHARACTER_PHO_PHUNG,   /* ผ  */
            THAI_CHARACTER_FO_FA,       /* ฝ  */
            THAI_CHARACTER_SO_SALA,     /* ศ  */
            THAI_CHARACTER_SO_RUSI,     /* ษ  */
            THAI_CHARACTER_SO_SUA,      /* ส  */
            THAI_CHARACTER_HO_HIP       /* ห  */
        };
        /// <summary>
        /// IsConsonantHigh - classification : thai consonant, high classs อักษรสูง
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if thai consonant-high, otherwise false</returns>
        public static bool IsConsonantHigh(char c)
        {
            foreach (char cCheck in cConsonantHighList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of Thai Leading Vowel, สระนำ
        /// </summary>
   	    static char[] cLeadingVowelList_arr =
        {
            THAI_CHARACTER_SARA_E,              /* สระเอ */
            THAI_CHARACTER_SARA_AE,             /* สระแอ */
            THAI_CHARACTER_SARA_O,              /* สระโอ */
            THAI_CHARACTER_SARA_AI_MAIMUAN,     /* สระใอ */
            THAI_CHARACTER_SARA_AI_MAIMALAI     /* สระไอ */
        };
        /// <summary>
        /// IsLeadingVowel - classification : thai vowel,leading class สระนำ
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if leading vowel, otherwise false</returns>
        public static bool IsLeadingVowel(char c)
        {
            foreach (char cCheck in cLeadingVowelList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// เป็นตัวอักษาที่ใช้เป็นควบกล้ำได้ ได้แก่ ร ล ว
        /// </summary>
        /// <param name="cCheck">อักษรที่ต้องการตรวจ</param>
        /// <returns>true อาจใช้เป็นควบกล้ำได้, false ใช้ไม่ได้</returns>
        public static bool IsConsonantCluster(char cCheck)
        {
            if ( "รวล".Contains(cCheck) )
                return true;
            return false;
        }
        /// <summary>
        /// รวมกันเป็นสระผสมได้หรือไม่
        /// </summary>
        /// <param name="c1"></param>
        /// <param name="c2"></param>
        /// <returns>TRUE รวมได้, false รวมไม่ได้</returns>
        public static bool CanCombineVowel(char c1, char c2)
        {
            if ( c1==THAI_CHARACTER_SARA_O )
            {
                if ( c2==THAI_CHARACTER_SARA_A )
                    return true;
            }
            else if ( c1==THAI_CHARACTER_SARA_E )
            {
                if (    ( c2==THAI_CHARACTER_SARA_UEE )
                    ||  ( c2==THAI_CHARACTER_SARA_I )
                    ||  ( c2==THAI_CHARACTER_SARA_II )
                    ||  ( c2==THAI_CHARACTER_SARA_A )
                    ||  ( c2==THAI_CHARACTER_SARA_AA )
                    ||  ( c2==THAI_CHARACTER_MAI_TAIKHU )
                   )
                    return true;
            }
            return false;
        }
        /// <summary>
        /// ใช้รูปอักษรนำ เช่น สปา กษา สังขยา
        /// </summary>
        /// <param name="c1"></param>
        /// <param name="c2"></param>
        /// <returns>TRUE ใช้ได้, false ใช้ไม่ได้</returns>
        public static bool CanUseLeadingConsonant(char c1, char c2)
        {
            if (c1 == THAI_CHARACTER_KO_KAI)
            {
                if ((c2 == THAI_CHARACTER_SO_SUA)
                    || (c2 == THAI_CHARACTER_SO_RUSI)
                    || (c2 == THAI_CHARACTER_SO_SALA)
                   )
                    return true;
            }
            else if (c1 == THAI_CHARACTER_KHO_KAI)
            {
                if (    (c2 == THAI_CHARACTER_CHO_CHAN)
                   ||   (c2 == THAI_CHARACTER_NO_NU)
                   ||   (c2 == THAI_CHARACTER_MO_MA)
                   ||   (c2 == THAI_CHARACTER_YO_YAK)
                   ||   (c2 == THAI_CHARACTER_SO_SUA)
                   ||   (c2 == THAI_CHARACTER_SO_RUSI)
                   ||   (c2 == THAI_CHARACTER_SO_SALA)
                   )
                    return true;
            }
            else if (c1 == THAI_CHARACTER_CHO_CHING)
            {
                if (    (c2 == THAI_CHARACTER_NO_NU)
                   ||   (c2 == THAI_CHARACTER_PHO_PHAN)
                   )
                    return true;
            }
            else if (c1 == THAI_CHARACTER_CHO_CHANG)
            {
                if ((c2 == THAI_CHARACTER_NO_NU)
                    || (c2 == THAI_CHARACTER_YO_YAK)
                   )
                    return true;
            }
            else if (c1 == THAI_CHARACTER_TO_TAO)
            {
                if (
                     (c2 == THAI_CHARACTER_NO_NU)
                   )
                    return true;
            }
            // only few cases in dict, can ignore */
            else if (c1 == THAI_CHARACTER_PO_PLA)
            {
                if ((c2 == THAI_CHARACTER_SO_SUA)
                    || (c2 == THAI_CHARACTER_SO_RUSI)
                    || (c2 == THAI_CHARACTER_SO_SALA)
                   )
                    return true;
            }
            ///////////////////////////////////////////
            else if (c1 == THAI_CHARACTER_PHO_PHUNG)
            {
                if ((c2 == THAI_CHARACTER_CHO_CHANG)
                    || (c2 == THAI_CHARACTER_DO_DEK)
                    || (c2 == THAI_CHARACTER_NO_NU)
                    || (c2 == THAI_CHARACTER_YO_YAK)
                    || (c2 == THAI_CHARACTER_SO_SUA)
                    || (c2 == THAI_CHARACTER_SO_RUSI)
                    || (c2 == THAI_CHARACTER_SO_SALA)
                    || (c2 == THAI_CHARACTER_O_ANG)
                   )
                    return true;
            }
            else if (c1 == THAI_CHARACTER_PHO_PHAN)
            {
                if ((c2 == THAI_CHARACTER_CHO_CHANG)
                    || (c2 == THAI_CHARACTER_DO_DEK)
                    || (c2 == THAI_CHARACTER_NO_NU)
                    || (c2 == THAI_CHARACTER_YO_YAK)
                   )
                    return true;
            }
            else if (c1 == THAI_CHARACTER_SO_SUA)
            {
                if ((c2 == THAI_CHARACTER_NGO_NGU)
                    || (c2 == THAI_CHARACTER_THO_THUNG)
                    || (c2 == THAI_CHARACTER_DO_DEK)
                    || (c2 == THAI_CHARACTER_TO_TAO)
                    || (c2 == THAI_CHARACTER_NO_NU)
                    || (c2 == THAI_CHARACTER_BO_BAIMAI)
                    || (c2 == THAI_CHARACTER_PO_PLA)
                    || (c2 == THAI_CHARACTER_PHO_PHAN)
                    || (c2 == THAI_CHARACTER_MO_MA)
                    || (c2 == THAI_CHARACTER_YO_YAK)
                   )
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of Thai Short Vowel, สระเสียงสั้น
        /// </summary>
   	    static char[] cShortVowelList_arr =
        {
            THAI_CHARACTER_SARA_A,          /* สระอะ */
            THAI_CHARACTER_MAI_HANAKAT,     /* ไม้หันอากาศ */
            THAI_CHARACTER_SARA_AM,         /* สระอำ */
            THAI_CHARACTER_SARA_I,          /* สระอิ */
            THAI_CHARACTER_SARA_UE,         /* สระอึ */
            THAI_CHARACTER_SARA_U,          /* สระอุ */
            THAI_CHARACTER_SARA_AI_MAIMUAN, /* สระใอ */
            THAI_CHARACTER_SARA_AI_MAIMALAI /* สระไอ */
        };
        /// <summary>
        /// IsShortVowel - classification : thai vowel,Short class
        /// ใช้เฉพาะ กับ สระแบบ อักขระเดียว ที่อยุ่ในตาราง uncode
        /// to be expire soon
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if Short vowel, otherwise false</returns>
        public static bool IsShortVowel(char c)
        {
            foreach (char cCheck in cShortVowelList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// List of Thai Following Vowel, สระตาม
        /// </summary>
   	    static char[] cFollowingVowels_arr =
        {
            THAI_CHARACTER_SARA_A,      /* สระอะ */
            THAI_CHARACTER_MAI_HANAKAT, /* ไม้หันอากาศ */
            THAI_CHARACTER_SARA_AA,     /* สระอา */
            THAI_CHARACTER_SARA_AM,     /* สระอำ */
            THAI_CHARACTER_SARA_I,      /* สระอิ */
            THAI_CHARACTER_SARA_II,     /* สระอี */
            THAI_CHARACTER_SARA_UE,     /* สระอึ */
            THAI_CHARACTER_SARA_UEE,    /* สระอื */
            THAI_CHARACTER_SARA_U,      /* สระอุ */
            THAI_CHARACTER_SARA_UU,     /* สระอู */
            THAI_CHARACTER_PHINTHU,     /* พินธุ */
            THAI_CHARACTER_LAKKHANGYAO, /* ลากข้างยาว */
            THAI_CHARACTER_NIKHAHIT     /* นิคหิต */
        };
        /// <summary>
        /// IsShortVowel - classification : thai vowel,Following class
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if Following vowel, otherwise false</returns>
        public static bool IsFollowingVowel(char c)
        {
            foreach (char cCheck in cFollowingVowels_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
   	    static char[] cFollowingVowelsBeforeTonemark_arr =
        {
            THAI_CHARACTER_MAI_HANAKAT, /* ไม้หันอากาศ */
            THAI_CHARACTER_SARA_I,      /* สระอิ */
            THAI_CHARACTER_SARA_II,     /* สระอี */
            THAI_CHARACTER_SARA_UE,     /* สระอึ */
            THAI_CHARACTER_SARA_UEE,    /* สระอื */
            THAI_CHARACTER_SARA_U,      /* สระอุ */
            THAI_CHARACTER_SARA_UU     /* สระอู */
        };
        /// <summary>
        /// classification - thai vowel which is following vowel and must use before tonemark
        /// </summary>
        /// <param name="cFollowingVowel"></param>
        /// <returns>true if Following vowel before tonemark, otherwise false</returns>
        public static bool IsBeforeTonemark(char cFollowingVowel)
        {
            foreach (char cCheck in cFollowingVowelsBeforeTonemark_arr)
            {
                if (cFollowingVowel == cCheck)
                    return true;
            }
            return false;
        }
   	    static char[] cFollowingVowelsAfterTonemark_arr =
        {
            THAI_CHARACTER_SARA_A,      /* สระอะ */
            THAI_CHARACTER_MAI_HANAKAT, /* ไม้หันอากาศ */
            THAI_CHARACTER_SARA_AA,     /* สระอา */
            THAI_CHARACTER_SARA_AM     /* สระอำ */
        };
        /// <summary>
        /// classification - thai vowel which is following vowel and must use after tonemark
        /// </summary>
        /// <param name="cFollowingVowel"></param>
        /// <returns>true if Following vowel after tonemark, otherwise false</returns>
        public static bool IsAfterTonemark(char cFollowingVowel)
        {
            foreach (char cCheck in cFollowingVowelsAfterTonemark_arr)
            {
                if (cFollowingVowel == cCheck)
                    return true;
            }
            return false;
        }
        static char[] cFollowingVowelsAllowSpellingConsonant_arr =
        {
            THAI_CHARACTER_MAI_HANAKAT, /* ไม้หันอากาศ */
            THAI_CHARACTER_SARA_AA,     /* สระอา */
            THAI_CHARACTER_SARA_I,      /* สระอิ */
            THAI_CHARACTER_SARA_II,     /* สระอี */
            THAI_CHARACTER_SARA_UE,     /* สระอึ */
            THAI_CHARACTER_SARA_UEE,    /* สระอื */
            THAI_CHARACTER_SARA_U,      /* สระอุ */
            THAI_CHARACTER_SARA_UU      /* สระอู */
        };
        /// <summary>
        /// classification - thai following vowel which allow spelling consonant
        /// such as อิ- กิน นิง, อา-กาง ขาน
        /// </summary>
        /// <param name="cFollowingVowel">Following Vowel to be checked</param>
        /// <returns>true if Following vowel which allow following consonant, otherwise false</returns>
        public static bool IsAllowsSpellingConsonant(char cFollowingVowel)
        {
            foreach (char cCheck in cFollowingVowelsAllowSpellingConsonant_arr)
            {
                if (cFollowingVowel == cCheck)
                    return true;
            }
            return false;
        }
        static char[] cFollowingVowelsDisAllowSpellingConsonant_arr =
        {
            THAI_CHARACTER_SARA_A,      /* สระอะ */
            THAI_CHARACTER_SARA_AM      /* สระอำ */
        };
        /// <summary>
        /// classification - thai following vowel which NOT allow spelling consonant
        /// </summary>
        /// <param name="cFollowingVowel">Following Vowel to be checked</param>
        /// <returns>true if Following vowel which NOT allow following consonant, otherwise false</returns>
        public static bool IsProhibitsSpellingConsonant(char cFollowingVowel)
        {
            foreach (char cCheck in cFollowingVowelsDisAllowSpellingConsonant_arr)
            {
                if (cFollowingVowel == cCheck)
                    return true;
            }
            return false;
        }
        static char[] cFollowingVowelsRequireSpellingConsonant_arr =
        {
            THAI_CHARACTER_MAI_HANAKAT, /* ไม้หันอากาศ */
            THAI_CHARACTER_SARA_UEE     /* สระอื */
        };
       /// <summary>
        /// classification - thai following vowel which Require spelling consonant
        /// </summary>
        /// <param name="cFollowingVowel">Following Vowel to be checked</param>
        /// <returns>true if Following vowel which require following consonant, otherwise false</returns>
        public static bool IsSpellingConsonantRequired(char cFollowingVowel)
        {
            foreach (char cCheck in cFollowingVowelsRequireSpellingConsonant_arr)
            {
                if (cFollowingVowel == cCheck)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// List of Thai Tonemark, วรรณยุกต์
        /// </summary>
   	    static char[] cTonemarkList_arr =
        {
            THAI_CHARACTER_MAI_EK,      /* ไม้เอก */
            THAI_CHARACTER_MAI_THO,     /* ไม้โท */
            THAI_CHARACTER_MAI_TRI,     /* ไม้ตรี */
            THAI_CHARACTER_MAI_CHATTAWA /* ไม้จัตวา */
        };
        /// <summary>
        /// IsTonemark - classification : thai tonemark class วรรณยุกต์
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if Tonemark, otherwise false</returns>
        public static bool IsTonemark(char c)
        {
            foreach (char cCheck in cTonemarkList_arr)
            {
                if (c == cCheck)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// IsTonemarkPlus - classification : thai tonemark class plus maitaikhu, วรรณยุกต์ รวม ไม้ไต่คู้
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if tonemark or maitaikhu, otherwise false</returns>
        public static bool IsTonemarkPlus(char c)
        {
            if (IsTonemark(c))
                return true;
            else if (c == THAI_CHARACTER_MAI_TAIKHU /* ไม้ไต่คู้ */ )
                return true;
            return false;
        }
        /// <summary>
        /// IsConsonant - classification : thai conconant class, พยัญชนะไทย (รวม ฤ ฦ )
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if consonant, otherwise false</returns>
        public static bool IsConsonant(char c)
        {
            if ((c >= THAI_CHARACTER_KO_KAI /* ก */ )
                && (c <= THAI_CHARACTER_HO_NOKHUK /* ฮ */ )
               )
                return true;
            return false;
        }
        /// <summary>
        /// รหัสเสียงตัวสะกดไทย 
        /// 0 ไม่ใช้ตัวสะกด
        ///	1 ก กา
	    /// 2 กก
        ///	3 กง
        ///	4 กด
        ///	5 กบ
        ///	6 กน
        ///	7 กม
        ///	8 เกย
        ///	9 เกิว
        /// </summary>
        static ushort[] usSpellingConsonantCode_arr = 
        {
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F  */
		/*00    -     ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ  */
		/*00*/  0,    2,    2,    2,    2,   2,   2,    3,    4,    0,    4,    4,    4,   6,    4,    4,
		/*01    ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  */
		/*01*/  4,    4,    4,    6,    4,   4,   4,    4,    4,    6,    5,    5,    0,   0,    5,    5, 
		/* 02   ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   */
		/*02*/  5,    7,    8,    6,    0,   6,   0,    9,    4,    4,    4,    0,    6,   0,    0,    0 

        /*       00   01  02    03    04   05    06   07    08    09    0A     0B    0C   0D    0E    0F */
        };
        /// <summary>
        /// get spelling consonant code
        /// </summary>
        /// <param name="c"></param>
        /// <returns>0 = not has spelling code</returns>
        public static ushort GetSpellingConsonantCode(char c)
        {
            ushort usCode = (ushort )c;
            if (    ( usCode < 0x0E00 )
                ||  ( usCode > 0x0E2F )
                )   /* unicode thai consonant range */
                return 0;
            usCode -= 0x0E00;
            return usSpellingConsonantCode_arr[usCode];
        }
        /// <summary>
        /// ตัวสะกดที่ ทำให้เเป็นคำตาย ซึี่งได้แก่ แม่ กก กด กบ
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if dead word spelling consonant, otherwise false</returns>
        public static bool IsDeadSyllableConsonant(char c)
        {
            ushort usCode=GetSpellingConsonantCode(c);
            if (    ( usCode==THAI_SPELLING_CONSONANTCODE_KOK )
                ||  ( usCode==THAI_SPELLING_CONSONANTCODE_KOD )
                ||  ( usCode==THAI_SPELLING_CONSONANTCODE_KOB )
                )
                return true;
            return false;
        }
        /// <summary>
        /// ตัวสะกดที่ ทำให้เเป็นคำเป็น ซึี่งได้แก่ แม่ กกา กน กง กม เกย เกิว
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if live word spelling consonant, otherwise false</returns>
        public static bool IsLiveSyllableConsonant(char c)
        {
            ushort usCode=GetSpellingConsonantCode(c);
            if (
                    ( usCode==THAI_SPELLING_CONSONANTCODE_KONG )
                ||  ( usCode==THAI_SPELLING_CONSONANTCODE_KON )
                ||  ( usCode==THAI_SPELLING_CONSONANTCODE_KOM )
                ||  ( usCode==THAI_SPELLING_CONSONANTCODE_KOY )
                ||  ( usCode==THAI_SPELLING_CONSONANTCODE_KOW )
                )
                return true;
            return false;
        }
        /// <summary>
        /// IsSpellingConsonant - classification : thai spelling consonant class พยัญชนะไทย ที่ใช้เป็นตัวสะกดได้
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if Thai Spelling Consonant, otherwise false</returns>
        public static bool IsSpellingConsonant(char c)
        {
            ushort usCode=GetSpellingConsonantCode(c);
            if (    ( usCode==0 )
               ||   ( usCode==1 )   /* o-ang */
               )
                return false;
            return true;
        }
        /// <summary>
        /// IsNotSpellingConsonant - classification : thai spelling consonant class พยัญชนะไทย ที่ใช้เป็นตัวสะกดได้
        /// </summary>
        /// <param name="c"></param>
        /// <returns>true if NOT Thai Spelling Consonant-including non thai characters, otherwise false</returns>
        public static bool IsNotSpellingConsonant(char c)
        {
            ushort usCode=GetSpellingConsonantCode(c);
            if (    ( usCode==0 )
               ||   ( usCode==1 )   /* o-ang */
               )
                return true;
            return false;
        }
        /// <summary>
        /// List of Thai consonant that could combine with THAI_CHARACTER_RO_RUA, พยัญชนะที่สามารถควบกับ ร ได้
        /// </summary>
        static char[] cCanCombineWith_RO_RUA_arr =
        {
            /*** ควบแท้ ***/
		    THAI_CHARACTER_KO_KAI,		/* ก กราบ โกรธ กรอง ไกร */
			THAI_CHARACTER_KHO_KAI,     /* ข ขรัว ขรุขระ */
			THAI_CHARACTER_KHO_KWAI,	/* ค ครอบครัว ครึ่ง ครู ครอง ใคร ครบ */
			THAI_CHARACTER_PO_PLA,		/* ป ปราบ ปรับปรุง ประปราย ปรบ ปรกติ เปรียบ en: สเปรย์ (spray)*/
			THAI_CHARACTER_PHO_PHAN,	/* พ พร้อม พรม พริก พรวด พรุ่งนี้ พราย พราน พราก en: พรินต์ (print)*/
			THAI_CHARACTER_TO_TAO,		/* ต ตรา ตรี ตรวจ ตรึง ตรอก ตรง en: สตรอว์เบอร์รี หรือ สตรอว์เบร์รี (strawberry), อัลตราซาวนด์ (ultrasound) */
            /*** ควบไม่แท้ที่ไม่ออกเสียง ร มี จ ซ ศ ส อาทิ จริง ไซร้ เศร้า และสร้าง  ***/
			THAI_CHARACTER_CHO_CHAN,	/* จ จริง */
			THAI_CHARACTER_SO_SO,		/* ซ ไซร้ */
			THAI_CHARACTER_SO_SALA,     /* ศ ศรี เศร้า ศรัทธา */
			THAI_CHARACTER_SO_SUA,		/* ส เสริม สร้าง สระ */
            /*** ควบไม่แท้ที่ออกเสียง ซ อาทิ ทรัพย์ ทราย ทราบ ทรง ทรุดโทรม ฉะเชิงเทรา ***/
			THAI_CHARACTER_TO_THAHAN,	/* ท ทราบ ทราย ทรง ทรุดโทรม ไทร แทรก ทรัพย์ ฉะเชิงเทรา en: แทรกเตอร์ ทราโวเจน โปรแทรกเตอร์ (protractor), ทรานซิสเตอร์ (transistor) */
            /*** นอกหลักภาษาไทย ***/
            //THAI_CHARACTER_CHO_CHING,	/* ฉ อักษรนำ อัจฉรา */
            //THAI_CHARACTER_PHO_PHUNG,	/* ผ หาไม่เจอ */
			THAI_CHARACTER_DO_DEK,		/* ด en: ดราก้อน ดรัมเมเยอร์ ดราฟ ไฮโดรเจน(hydrogen) กราฟต์(draft) */
			THAI_CHARACTER_BO_BAIMAI,	/* บ en: บราโว บรั่นดี บราวนี(brownie), เบรก(brake) */
			THAI_CHARACTER_FO_FAN		/* ฟ en: ฟรี ฟรักโตส เฟรนซ์ฟรายส์ ฟรุตเค้ก(fruit cake) */
        };
        /// <summary>
        /// List of Thai consonant that could combine with THAI_CHARACTER_LO_LING, พยัญชนะที่สามารถควบกับ ล ได้
        /// http://www.digitalschool.club/digitalschool/thai2_4_1/thai1_2/page6.php
        /// ภาษาไทย มีเพียง ก ข ค ป พ และ ผ เท่านั้น
        /// </summary>
        static char[] cCanCombineWith_LO_LING_arr =
        {
            THAI_CHARACTER_KO_KAI,		/* ก กลาง กลม กล่อง กล้อง กลุ่ม กลุ้ม กลมเกลียว กลัว กล้วย */
			THAI_CHARACTER_KHO_KAI,	    /* ข ขลาด เขลา ขลัง โขลง โขลก */
			THAI_CHARACTER_KHO_KWAI,	/* ค คลาดเคลื่อน คลอเคลีย คลำ คล้าย คล้าย */
			THAI_CHARACTER_PO_PLA,	    /* ป ปลา แปลก ปลอด ปลอก ปล่อย ปลื้ม */
			THAI_CHARACTER_PHO_PHUNG,	/* ผ เผลอ ผลาญ โผล่ ผลีผลาม มีการใช้แบบอักษรนำด้วย อาที ผลิต */
			THAI_CHARACTER_PHO_PHAN,	/* พ พลั้ง พลอย พลาด พลิกแพลง */
            /*** นอกหลักภาษาไทย ***/
//			THAI_CHARACTER_CHO_CHING,	    /* ฉ - อักษรนำ ฉลาด เฉลิม */
			THAI_CHARACTER_BO_BAIMAI,	/* บ en: บล็อก บลูยีน บลูเบอร์รี บลูเบร์รี(blueberry), บล็อก(blog หรือ block) */
			THAI_CHARACTER_FO_FAN		/* ฟ en: ฟลาวเวอร์(flower) ฟลูออร์ลีนส์ ฟลูออไรต์ (fluorite), แฟลต (flat) */
        };
        /// <summary>
        /// List of Thai consonant that could combine with THAI_CHARACTER_WO_WAEN, พยัญชนะที่สามารถควบกับ ว ได้
        /// http://www.digitalschool.club/digitalschool/thai2_4_1/thai1_2/page6.php
        /// ภาษาไทย มีเพียง ก ข และ ค เท่านั้น
        /// </summary>
        static char[] cCanCombineWith_WO_WAEN_arr =
        {
            THAI_CHARACTER_KO_KAI,		/* ก แตงกวา กวาด กวาง กวัดแกว่ง */
			THAI_CHARACTER_KHO_KAI,	    /* ข ขลาด ขวาน ขวา ขวักไขว่ */
			THAI_CHARACTER_KHO_KWAI,	/* ค คลาดเคลื่อน ควัน ความ ควาย คว่่ำ */
            /*** นอกหลักภาษาไทย ***/
//			THAI_CHARACTER_CHO_CHING,	    /* ฉ - อักษรนำ ฉลาด เฉลิม ฉวะ ฉมวก ฉงน ฉนวน */
//			THAI_CHARACTER_BO_BAIMAI,	/* บ  ? */
//			THAI_CHARACTER_PHO_PHAN,	/* พ ไทยไม่มี */
//			THAI_CHARACTER_PHO_PHUNG,	/* ผ ไทยไม่มี แต่ก็มีกรณีอักษรนำอาทิ ผวา */
//			THAI_CHARACTER_PO_PLA,	    /* ป ไทยไม่มี */
			THAI_CHARACTER_FO_FAN		/* ฟ en: ฟลาวเวอร์ แฟลต ฟลูออร์ลีนส์ */
        };
        /// <summary>
        /// List of Thai consonant that could combine with THAI_CHARACTER_RU, พยัญชนะที่สามารถควบกับ ฤ ได้
        /// https://th.wikipedia.org/wiki/%E0%B8%A4
        /// </summary>
        static char[] cCanCombineWith_RU_arr =
        {
            THAI_CHARACTER_KO_KAI,			/* ก กฤช */
			THAI_CHARACTER_TO_THAHAN,		/* ท ทฤษฏี */
			THAI_CHARACTER_TO_TAO,			/* ต ตฤณ */
			THAI_CHARACTER_NO_NU,			/* น นฤพาน */
			THAI_CHARACTER_PO_PLA,			/* ป ปฤฏางค์ */
			THAI_CHARACTER_SO_SUA,			/* ส รังสฤษฎิ์ */
            /*** นอกหลักภาษาไทย ***/
//			THAI_CHARACTER_BO_BAIMAI,	         /* บ REVIEW บริษัท บฤมาส ไม่อยู่ในกรณีที่ใช้ได้ */
//			THAI_CHARACTER_SO_SALA,			/* ศ - อักษรนำ ศฤงคาร */
			THAI_CHARACTER_PHO_SAMPHAO	    /* ภ REVIEW ไม่อยู่ในการกรณีที่ใช้ได้ แต่พบการใช้ใน ภฤงคาร ฤาษีภฤคุ ภฤดี */
        };
        public static bool canCombine(char c1, char c2, CharType ct2)
        {
            if ( bThaiChinease )
            {
                return CanCombineThaiChinease(c1,c2,ct2);
            }
            else
                return CanCombineThai(c1,c2,ct2);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="c1"></param>
        /// <param name="c2"></param>
        /// <param name="ct2"></param>
        /// <returns></returns>
        public static bool CanCombineThaiChinease(char c1, char c2, CharType ct2)
        {
            if (c1 == THAI_CHARACTER_HO_HIP)
            {
                if (ct2.IsSingleConsonant())
                    return true;
            }
            else if (c2 == THAI_CHARACTER_RO_RUA)
            {
                foreach (char cCheckin in cCanCombineWith_RO_RUA_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
                /* case thai-chinease, add here */
            }
            else if (c2 == THAI_CHARACTER_LO_LING)
            {
                foreach (char cCheckin in cCanCombineWith_LO_LING_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
            }
            else if (c2 == THAI_CHARACTER_WO_WAEN)
            {
                foreach (char cCheckin in cCanCombineWith_WO_WAEN_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
                /* Thai Chinease extension */
                if (    ( c1 == THAI_CHARACTER_HO_NOKHUK )
                    ||  ( c1 == THAI_CHARACTER_SO_SO )
                   )
                    return true;
            }
            else if (c2 == THAI_CHARACTER_RU)
            {
                foreach (char cCheckin in cCanCombineWith_RU_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
            }
            else if ((c1 == THAI_CHARACTER_O_ANG)
                    && (c2 == THAI_CHARACTER_YO_YAK)
                    )
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// canCombine - ตรวจสอบความเป็นไปได้ในการควบกล้ำระหว่าง c1 และ c2
        ///         กรณีควบแท้ และ ควลไม่แท้ รวมถึง การให้ ห + อักษณเดี่ยว
        /// </summary>
        /// <param name="c1"></param>
        /// <param name="c2"></param>
        /// <param name="ct2"></param>
        /// <returns>true is สามารถควบคล้ำได้, false ไม่ได้</returns>
        public static bool CanCombineThai(char c1, char c2, CharType ct2)
        {
            if (c1 == THAI_CHARACTER_HO_HIP)
            {
                if (ct2.IsSingleConsonant())
                    return true;
            }
            else if (c2 == THAI_CHARACTER_RO_RUA)
            {
                foreach (char cCheckin in cCanCombineWith_RO_RUA_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
                /* case thai-chinease, add here */
            }
            else if (c2 == THAI_CHARACTER_LO_LING)
            {
                foreach (char cCheckin in cCanCombineWith_LO_LING_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
            }
            else if (c2 == THAI_CHARACTER_WO_WAEN)
            {
                foreach (char cCheckin in cCanCombineWith_WO_WAEN_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
            }
            else if (c2 == THAI_CHARACTER_RU)
            {
                foreach (char cCheckin in cCanCombineWith_RU_arr)
                {
                    if (c1 == cCheckin)
                        return true;
                }
            }
            else if ((c1 == THAI_CHARACTER_O_ANG)
                    && (c2 == THAI_CHARACTER_YO_YAK)
                    )
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// Set Thai Chinease mode, default is false
        /// </summary>
        /// <param name="bEnable"></param>
        public static void SetThaiChinease(bool bEnable)
        {
            if ( bEnable )
                bThaiChinease = true;
            else
                bThaiChinease=false;
        }
        /// <summary>
        /// get current Thai-Chinease mode
        /// </summary>
        /// <returns>true or false </returns>
        public static bool GetThaiChinease()
        {
            return bThaiChinease;
        }
        /// <summary>
        /// list of mix vowel
        /// </summary>
        static private char[] cMixVowelWithSaraE_arr =
                                { 
                                    THAI_CHARACTER_SARA_UEE,    // สระ เอืx
                                    THAI_CHARACTER_SARA_I,      // สระ เอิx
                                    THAI_CHARACTER_SARA_A,      // สระ เอะ
                                    THAI_CHARACTER_SARA_AA,     // สระ เอา
                                    THAI_CHARACTER_MAI_TAIKHU,  // สระ เอ็x  >> เอ็ง เอ็ด
                                    THAI_CHARACTER_SARA_II      // สระ เอีx  >> เอีย 
                                };
        /// <summary>
        /// check possibiility to mix the 2 given vowel
        /// </summary>
        /// <param name="cLeadingVowel"></param>
        /// <param name="cFollowingVowel"></param>
        /// <returns></returns>
        public static bool CanBeMixVowel(char cLeadingVowel, char cFollowingVowel)
        {
            if ( cLeadingVowel == THAI_CHARACTER_SARA_O )
            {
                if ( cFollowingVowel == THAI_CHARACTER_SARA_A )     // สระ โอะ
                    return true;
            }
            if ( cLeadingVowel == THAI_CHARACTER_SARA_E )
            {
                if ( Array.IndexOf(cMixVowelWithSaraE_arr, cFollowingVowel) >= 0 )
                    return true;
            }
            return false;
        }
        /// <summary>
        /// also mix vowel but with 3 character
        /// </summary>
        /// <param name="cLeadingVowel"></param>
        /// <param name="cFollowingVowel"></param>
        /// <param name="cPaddingConsonant"></param>
        /// <returns></returns>
        public static bool CanBeMixVowel(char cLeadingVowel, char cFollowingVowel, char cPaddingConsonant)
        {
            if ( cLeadingVowel == THAI_CHARACTER_SARA_E )
            {
                if ( cFollowingVowel == THAI_CHARACTER_SARA_II )        // สระ เอีx
                {
                    if ( cPaddingConsonant == THAI_CHARACTER_YO_YAK )     // สระ เอีย
                        return true;
                }
                else if ( cFollowingVowel == THAI_CHARACTER_SARA_UEE )  // สระ เอืx
                {
                    if ( cPaddingConsonant == THAI_CHARACTER_O_ANG )     // สระ เอือ
                        return true;
                }
            }
            return false;
        }

		/// <summary>
		/// สระ ที่ต้องวาง วรรณยุกต์ ไว้ด้านหน้า ได้แก่ อะ อำ และ อา
		/// </summary>
        /// <example>ดูตัวอย่างการใช้ใน WrongGrammar_tonemarkWithVowel()</example>
        public static readonly char[] cVowelAfterToneMark_arr = 
		{	
			ThaiClass.THAI_CHARACTER_SARA_A,
			ThaiClass.THAI_CHARACTER_SARA_AM,
			ThaiClass.THAI_CHARACTER_SARA_AA
		};
		/// <summary>
		/// List of char ที่ไม่ปรากฎการใช้ร่วมกับวรรณยุกต์ ซึ่งได้แก่ ฏ ฌ ฒ
		/// </summary>
        /// <example>ดูตัวอย่างการใช้ใน WrongGrammar_tonemark()</example>
		public static readonly char[] cNotUseWithToneMark_arr = { 'ฏ', 'ฌ', 'ฒ' };
		/// <summary>
		/// ชุดตัวอักษรที่เลิกใช้แล้ว ใช้เฉพาะการกล่าวถึงเรื่องในประวัติศาสตร์
		/// </summary>
        /// <example>ดูตัวอย่างการใช้ใน WrongGrammar_SimpleCheck()</example>
		public const string strExpiredCharacters="ฃฅ";
		/// <summary>
		///  พยัญชนะที่ใช้ร่วมกับ ไม้หันอากาศ+วรรณยุกต์ไม่ได้  ได้แก่ ฌ ฎ ฏ ฐ ฑ ฒ ภ ฤ ฦ ศ ษ ฬ 
		/// </summary>
		public static readonly char[] cNotUseWithMaiHanAKatTonemark_arr =
		{	ThaiClass.THAI_CHARACTER_CHO_CHOE,
			ThaiClass.THAI_CHARACTER_DO_CHADA, 
			ThaiClass.THAI_CHARACTER_TO_PATAK, 
			ThaiClass.THAI_CHARACTER_THO_THAN, 
			ThaiClass.THAI_CHARACTER_THO_NANGMONTHO, 
			ThaiClass.THAI_CHARACTER_THO_PHUTHAO, 
			ThaiClass.THAI_CHARACTER_PHO_SAMPHAO, 
			ThaiClass.THAI_CHARACTER_RU, 
			ThaiClass.THAI_CHARACTER_LU, 
			ThaiClass.THAI_CHARACTER_SO_SALA, 
			ThaiClass.THAI_CHARACTER_SO_RUSI, 
			ThaiClass.THAI_CHARACTER_LO_CHULA
		};
		/// <summary>
		/// ชุดของตัวอักษร ที่ห้ามใช้ต่อจากวรรณยุกต์ ซึ่งได้แก่ ไม้หันอากาศ อิ อี อึ อื อุ อู
		/// </summary>
		public static readonly char[] cNotFollowToneMark_arr = 
		{	ThaiClass.THAI_CHARACTER_MAI_HANAKAT,
			ThaiClass.THAI_CHARACTER_SARA_I,
			ThaiClass.THAI_CHARACTER_SARA_II,
			ThaiClass.THAI_CHARACTER_SARA_UE,
			ThaiClass.THAI_CHARACTER_SARA_UEE,
			ThaiClass.THAI_CHARACTER_SARA_U,
			ThaiClass.THAI_CHARACTER_SARA_UU
		};
		/// <summary>
		/// สระที่ผสมกับ สระเอ ได้ ได้แก่ สระอิ สระอี สระอื  โดยผสมเป็น เกิ- เกี- เกื-
		/// </summary>
		public static readonly char[] cVowelCanCombineWithSaraE_arr = 
		{
			ThaiClass.THAI_CHARACTER_SARA_I,
			ThaiClass.THAI_CHARACTER_SARA_II,
			ThaiClass.THAI_CHARACTER_SARA_UEE
		};
		/// <summary>
		/// อักขระที่ไมีมีที่ใช้ร่วมกับ ฑัณทฆาต ได้แก่ ฉ ผ ฝ ฤ ฦ อ
		/// </summary>
		public static readonly char[] cNotUseWithThanthakhat_arr =
		{	ThaiClass.THAI_CHARACTER_CHO_CHING,
			ThaiClass.THAI_CHARACTER_PHO_PHUNG, 
			ThaiClass.THAI_CHARACTER_FO_FA, 
			ThaiClass.THAI_CHARACTER_RU, 
			ThaiClass.THAI_CHARACTER_LU, 
			ThaiClass.THAI_CHARACTER_O_ANG 
		};
		/// <summary>
		/// สระที่สามารถผสมกับสระเอ ได้  ซึ่งได้แก่ อะ อา อิ อี อื  กลายเป็น เกะ เกา เกิ- เกี- เอื-
		/// </summary>
		public static readonly char[] cVowelCanMixWithSaraE_arr = 
		{	
			ThaiClass.THAI_CHARACTER_SARA_A,
			ThaiClass.THAI_CHARACTER_SARA_AA,
			ThaiClass.THAI_CHARACTER_SARA_I,
			ThaiClass.THAI_CHARACTER_SARA_II,
			ThaiClass.THAI_CHARACTER_SARA_UEE
		};
		/// <summary>
		/// ชุดพยัญชนะไทย ที่ไม่มีที่ใช้เร่วมกับสระผสม เอะ เอียะ เอีย เอือะ เอือ เอาะ เอา ซึ่งได้แก่ ฌ ฒ ฎ ฎ ษ ยกเว้น เฒ่า
		/// </summary>
		public static readonly char[] cConsonantNotUseWithCompositVowelSet1_arr = 
		{
			ThaiClass.THAI_CHARACTER_CHO_CHOE,
			ThaiClass.THAI_CHARACTER_THO_PHUTHAO,
			ThaiClass.THAI_CHARACTER_DO_CHADA,
			ThaiClass.THAI_CHARACTER_TO_PATAK,
			ThaiClass.THAI_CHARACTER_SO_RUSI
		};

		/// <summary>
		/// ชุดพยัญชนะที่ไม่มีที่ใช้ร่วมกับ สระแอะ ซึ่งได้แก่ ฆ ฌ ฒ ฎ ฏ ณ ษ ญ 
		/// </summary>
		public static readonly char[] cConsonantNotUseWithSaraAe_arr = 
		{
			ThaiClass.THAI_CHARACTER_KHO_RAKHANG,
			ThaiClass.THAI_CHARACTER_CHO_CHOE,
			ThaiClass.THAI_CHARACTER_THO_PHUTHAO,
			ThaiClass.THAI_CHARACTER_DO_CHADA,
			ThaiClass.THAI_CHARACTER_TO_PATAK,
			ThaiClass.THAI_CHARACTER_NO_NEN,
			ThaiClass.THAI_CHARACTER_SO_RUSI,
			ThaiClass.THAI_CHARACTER_YO_YING
		};

		/// <summary>
		/// ชุดพยัญชนะที่ไม่มีที่ใช้ร่วมกับ สระโอะ ซึ่งได้แก่ ฆ ฌ ฒ ฎ ฏ ณ ษ ญ (ตรงกับ สระแอะ ?)
		/// </summary>
		public static readonly char[] cConsonantNotUseWithSaraOo_arr = 
		{
			ThaiClass.THAI_CHARACTER_KHO_RAKHANG,
			ThaiClass.THAI_CHARACTER_CHO_CHOE,
			ThaiClass.THAI_CHARACTER_THO_PHUTHAO,
			ThaiClass.THAI_CHARACTER_DO_CHADA,
			ThaiClass.THAI_CHARACTER_TO_PATAK,
			ThaiClass.THAI_CHARACTER_NO_NEN,
			ThaiClass.THAI_CHARACTER_SO_RUSI,
			ThaiClass.THAI_CHARACTER_YO_YING
		};
		/// <summary>
		/// ชุดพยัญชนะที่ไม่มีที่ใช้ร่วมกับ สระแอะ ซึ่งได้แก่ ฆ ฌ ฒ ญ ฑ ฎ ฏ ถ ฝ ฟ ณ ว ษ ศ ฬ ฮ
		/// </summary>
		public static readonly char[] cConsonantNotUseWithSaraAm_arr = 
		{
			ThaiClass.THAI_CHARACTER_KHO_RAKHANG,
			ThaiClass.THAI_CHARACTER_CHO_CHOE,
			ThaiClass.THAI_CHARACTER_THO_PHUTHAO,
			ThaiClass.THAI_CHARACTER_YO_YING,
			ThaiClass.THAI_CHARACTER_THO_NANGMONTHO,
			ThaiClass.THAI_CHARACTER_DO_CHADA,
			ThaiClass.THAI_CHARACTER_TO_PATAK,
			ThaiClass.THAI_CHARACTER_THO_THUNG,
			ThaiClass.THAI_CHARACTER_NO_NEN,
	        ThaiClass.THAI_CHARACTER_FO_FA,
	        ThaiClass.THAI_CHARACTER_FO_FAN,
    		ThaiClass.THAI_CHARACTER_WO_WAEN,
			ThaiClass.THAI_CHARACTER_SO_RUSI,
			ThaiClass.THAI_CHARACTER_SO_SALA,
            ThaiClass.THAI_CHARACTER_LO_CHULA,
			ThaiClass.THAI_CHARACTER_HO_NOKHUK
		};
        /// <summary>
        /// Word list wchic can use with SaraAI-MaiMuan
        /// คำที่ใช้ได้กับสะระใอ (ไม้ม้วน)
        /// </summary>
        private static readonly string[] strSaraAiMaiMuanWordList2Char_arr = 
        {
            "ใจ",
            "ใด",
            "ใน",
            "ใบ",
            "ใย",
            "ใส"
        };
        private static readonly string[] strSaraAiMaiMuanWordList3Char_arr = 
        {
            "ใคร",
            "ใช่",
            "ใช้",
            "ใต้",
            "ใบ้",
            "ใฝ่",
            "ใภ้",   /* สะใภ้ */
            "ใส่",
            "ให้"
        };
        private static readonly string[] strSaraAiMaiMuanWordList4Char_arr = 
        {
            "ใกล้",
            "ใคร่",
            "ใหญ่",
            "ใหม่"
        };
        /// <summary>
        /// Test wether the given word is in SaraAi-MaiMuan list
        /// </summary>
        /// <param name="strToCheck">input word to be check</param>
        /// <param name="iIndex"> The position of the word within strA.</param>
        /// <param name="iCheckLength">length of the word</param>
        /// <returns>true if in the list, otherwise false</returns>
        public static bool IsInMaiMuanList(string strToCheck, int iIndex, int iCheckLength)
        {
            int iMaxLen = strToCheck.Length;
            string[] strTarget_arr;
            if ( iCheckLength == 2 )
                strTarget_arr = strSaraAiMaiMuanWordList2Char_arr;
            else if ( iCheckLength == 3 )
                strTarget_arr = strSaraAiMaiMuanWordList3Char_arr;
            else if ( iCheckLength == 4 )
                strTarget_arr = strSaraAiMaiMuanWordList4Char_arr;
            else
                return false;
            if ( iIndex+iCheckLength > iMaxLen )
                return false;

            foreach ( string strWord in strTarget_arr )
            {
            	if ( string.Compare(strToCheck, iIndex, strWord, 0, iCheckLength ) == 0 )
                {
                    return true;
                }
            }
            return false;
        }
        /// <summary>
        /// Thai Stop word
        /// </summary>
        /// <remarks>Stop words are the words in a stop list (or stoplist or negative dictionary)
        ///         which are filtered out (i.e. stopped) before or after processing of natural language 
        ///         data (text) because they are deemed insignificant. There is no single universal 
        ///         list of stop words used by all natural language processing tools, nor any agreed 
        ///         upon rules for identifying stop words, and indeed not all tools even use such a 
        ///         list. Therefore, any group of words can be chosen as the stop words for a given 
        ///         purpose. The "general trend in [information retrieval] systems over time has 
        ///         been from standard use of quite large stop lists (200–300 terms) to very small 
        ///         stop lists (7–12 terms) to no stop list whatsoever".
        ///         source: https://en.wikipedia.org/wiki/Stop_word
        ///  2024-12-05 sarayut suspect list, should remove ?
        ///      การลบคำเหล่านี้ออกก่อนการประมวลผล อาจทำให้ความหมายของ content เป้าหมายเปลี่ยนไป
        ///      อาทิ "เขา" "เรา" "ถูก" 
        /// </remarks>
        /// <seealso cref="https://github.com/rkcosmos/deepcut/blob/master/deepcut/stop_words.py"/>
        public static readonly string[] strStopWord_arr =
        {
            "กล่าว",     // should remove ?
            "กว่า",      // should remove ?
            "กัน",
            "กับ",
            "การ",
            "ก็",
            "ก่อน",      // should remove ?
            "ขณะ",      // should remove ?
            "ขอ",       // should remove ?
            "ของ",      // should remove ?
            "ขึ้น",
            "คง",
            "ครั้ง",
            "ความ",
            "คือ",
            "จะ",       // should remove ?
            "จัด",       // should remove ?
            "จาก",
            "จึง",
            "ช่วง",
            "ซึ่ง",
            "ดัง",       // should remove ?
            "ด้วย",
            "ด้าน",
            "ตั้ง",       // should remove ?
            "ตั้งแต่",
            "ตาม",
            "ต่อ",       // should remove ?
            "ต่าง",      // should remove ?
            "ต่างๆ",
            "ต้อง",      // should remove ?
            "ถึง",
            "ถูก",       // should remove ?
            "ถ้า",
            "ทั้ง",       // should remove ?
            "ทั้งนี้",
            "ทาง",
            "ทำ",       // should remove ?
            "ทำให้",
            "ที่",
            "ที่สุด",      // should remove ?
            "ทุก",       // should remove ?
            "นอกจาก",
            "นัก",
            "นั้น",
            "นำ",       // should remove ?
            "นี้",
            "น่า",       // should remove ?
            "บาง",      // should remove ?
            "ผล",       // should remove ?
            "ผ่าน",
            "พบ",
            "พร้อม",
            "มา",       // should remove ?
            "มาก",
            "มี",
            "ยัง",
            "รวม",      // should remove ?
            "ระหว่าง",    // should remove ?
            "รับ",       // should remove ?
            "ราย",      // should remove ?
            "ร่วม",      // should remove ?
            "ลง",
            "วัน",       // should remove ?
            "ว่า",
            "สำหรับ",
            "สุด",       // should remove ?
            "ส่ง",       // should remove ?
            "ส่วน",      // should remove ?
            "หนึ่ง",      // should remove ?
            "หรือ",
            "หลัง",
            "หลังจาก",
            "หลาย",     // should remove ?
            "หาก",
            "อยาก",
            "อยู่",
            "อย่าง",
            "ออก",
            "อะไร",
            "อาจ",
            "อีก",
            "เขา",      // should remove ?
            "เข้า",      // should remove ?
            "เคย",
            "เฉพาะ",    // should remove ?
            "เช่น",      // should remove ?
            "เดียว",     // should remove ?
            "เดียวกัน",   // should remove ?
            "เนื่องจาก",
            "เปิด",      // should remove ?
            "เปิดเผย",    // should remove ?
            "เป็น",
            "เป็นการ",
            "เพราะ",
            "เพื่อ",
            "เมื่อ",
            "เรา",      // should remove ?
            "เริ่ม",      // should remove ?
            "เลย",
            "เห็น",      // should remove ?
            "เอง",
            "แต่",
            "แบบ",      // should remove ?
            "แรก",      // should remove ?
            "และ",      // should remove ?
            "แล้ว",
            "แห่ง",      // should remove ?
            "โดย",
            "ใน",
            "ให้",
            "ได้",
            "ไป",       // should remove ?
            "ไม่",       // should remove ?
            "ไว้"
        };
    }
}
