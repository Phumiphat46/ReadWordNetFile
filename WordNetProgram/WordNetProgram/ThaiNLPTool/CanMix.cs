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
	class CanMix
	{
		ConsonantOptionArray[] OptionRows = new ConsonantOptionArray[48];
        /// <summary>
        /// CanMix - Constructor of canMax matrix
        /// </summary>
        /// <remarks>1 2024-05-01 Sarayut Chaisuriya, create on c#
        /// Map position to unicode
        /// </remarks>
        /*    00      01      02       03      04      05      06     07      08       09       0A       0B       0C       0D        0E       0F    */
        /* 00 -       ก       ข        ฃ       ค       ฅ       ฆ      ง       จ        ฉ        ช        ซ        ฌ       ญ         ฎ        ฏ  00 */
        /* 01 ฐ       ฑ       ฒ       ณ       ด       ต       ถ      ท       ธ        น        บ        ป        ผ       ฝ         พ        ฟ  01 */
        /* 02 ภ       ม       ย        ร       ฤ       ล       ฦ      ว       ศ        ษ        ส        ห        ฬ       อ         ฮ        -  02 */
        /*    00      01      02       03      04      05      06     07      08       09       0A       0B       0C       0D        0E       0F    */
        public CanMix()
		{
			try
			{
				int iRowIdx;
				UInt16 ui16ControlConsonant = (UInt16 )ThaiClass.THAI_CHARACTER_KO_KAI;
				for ( iRowIdx=0; iRowIdx<OptionRows.Length; iRowIdx++ )
				{
				OptionRows[iRowIdx] = new ConsonantOptionArray((char )ui16ControlConsonant);
					ui16ControlConsonant++;
				}
				/*
				 * Setup each map row
				 */
				SetMap_Ko_Kai();		/* ก weerachai */
				SetMap_Kho_Kai();		/* ข weerachai */
				/* skip THAI_CHARACTER_KHO_KHUAT ฃ รวิภาศ */
				SetMap_Kho_Kwai();		/* ค weerachai */
				/* skip THAI_CHARACTER_KHO_KHON ฅ */
				SetMap_Kho_Rakhang();	/* ฆ weerachai*/
				SetMap_Ngo_Ngu();		/* ง weerachai*/
                SetMap_Cho_Chan();      /* จ pada */
                SetMap_Cho_Ching();     /* ฉ pada */
                SetMap_Cho_Chang();     /* ช pada */
                SetMap_So_So();         /* ซ pada*/
                SetMap_Cho_Choe();      /* ฌ pada */
                SetMap_Yo_Ying();       /* ญ pada */
                SetMap_Do_Chada();      /* ฎ pornpol */
                SetMap_To_Patak();      /* ฏ pornpol*/
                SetMap_Tho_Than();      /* ฐ pornpol*/
                SetMap_Tho_Nangmontho();    /* ฑ pornpol*/
                SetMap_Tho_Phuthao();   /* ฒ pornpol*/
                SetMap_No_Nen();        /* ณ pornpol*/
                SetMap_Do_Dek();        /* ด pornpol*/
                SetMap_To_Tao();        /* ต รวิภาศ */
                SetMap_Tho_Thung();     /* ถ รวิภาศ */
                SetMap_To_Thahan();     /* ท รวิภาศ */
                SetMap_Tho_Thong();     /* ธ รวิภาศ */
                SetMap_No_Nu();         /* น วีรพัฒน์ */
                SetMap_BoBaimai();      /* บ วีรพัฒน์ */
                SetMap_PoPla();         /* ป วีรพัฒน์ */
                SetMap_PhoPhung();      /* ผ วีรพัฒน์ */
                SetMap_FoFa();          /* ฝ วีรพัฒน์ */
                SetMap_Pho_Phan();      /* พ สิปปภาส */
                SetMap_Fo_Fan();        /* ฟ สิปปภาส  */
                SetMap_Pho_Samphao();   /* ภ สิปปภาส */
                SetMap_Mo_Ma();         /* ม สิปปภาส */
                SetMap_Yo_Yak();        /* ย สิปปภาส */
                SetMap_Ro_Rua();        /* ร วิษณุ */
				/* skip THAI_CHARACTER_RU ฤ วิษณุ */
                SetMap_Lo_Ling();       /* ล วิษณุ */
				/* skip THAI_CHARACTER_LU ฦ วิษณุ */
                SetMap_Wo_Waen();       /* ว วิษณุ */
                SetMap_So_Sala();       /* ศ วิษณุ */
                SetMap_So_Rusi();       /* ษ ธีรวีร์ */
                SetMap_So_Sua();        /* ส ธีรวีร์ */
                SetMap_Ho_Hip();        /* ห ธีรวีร์ */
                SetMap_Lo_Chula();      /* ฬ ธีรวีร์ */
                SetMap_O_Ang();         /* อ ธีรวีร์ */
                SetMap_Ho_Nokhuk();     /* ฮ ธีรวีร์ */
             }
			catch (Exception)
			{
				// todo: add log processing here
				throw;
			}
		}

		/// <summary>
		/// SetMap_KO_KAI - setup the map matrix for KO_HAI ก
		/// </summary>
		/// <returns>0 on success, otherwise -1</returns>
		/// <remarks>
		/// based on CanMix project by sarayut chaisuriya, Weerachai Sa-ngoun_kittipha on 2023-11-21
		/// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
		/// 2025-05-01 Sarayut edit/revise work from weerachai
		/// </remarks>
		/* version
				1 2024-05-01 Sarayut Chaisuriya, create on c#
		*/
		private int SetMap_Ko_Kai()
		{
			UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_KO_KAI - (UInt16 )0x0E00);
			/*      00    01   02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F */
			/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,   00 */
			/* 00  -     ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ    ญ    ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x01);    /*กึกกอง ถูกกว่านี กกธูป supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x04);    /*ครึกครื้น คลุกคลาน คลุกคลี  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x07);    /*กิ่งโพธิ์ คนเก่ง กงเต็ก supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x08);   /*กิจชัย ฉกาจ ธุรกิจ  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0A);   /*ไก่ชน ไก่ชน เอกชน supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0B);  /* ซุกซน ลูกซอง เอกซเรย์ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0D);  /*กัญญา กัญญา กุญแจ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0E);  /*กฎหมาย มงกุฎ ปรากฎ   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0F);  /*ทุกฏ ชาปรากฏ สวยมงกุฏ  supakorn*/
            /*     00    01   02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F  */
            /* 01  1,    0,   0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ    ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x10); /*โกฐก้านพ โกฐกระดูก  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x13);	/* กัณหา กัณฎกะ กุณแสง เกณฑ์ */
			OptionRows[ui16Code].setCharOption((int )0x14); /*สังกัดกลาง โพธิ์เกิด บุญเกิด  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x15); /*บาสเกตบอล ประยุกต์ สังเกต  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x17); /*ฟักทอง อิเล็กทรอนิก โปรดักท์   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x18); /*นักธรรม กำธร ยกธงขาว  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x19); /*แก่นต้น กนก ก้อนใจ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1A); /*ประกอบ กาบทอง สิประกอบ  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1B); /* กัปตัน แก๊ป สกปรก  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1E); /*กำพราก บกพร่อง ลูกพรรค   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1F); /*ซักฟอก ผงซักฟอก ตกฟอง supakorn*/
            /*     00    01   02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,   1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0    02 */
            /* 02  ภ     ม    ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x21); /* โกมล เกมเรียง ก้ามปู  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x22); /*นิกาย สมเกียรติ กุยช่าย     supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x23); /*เจริญการ การทหาร เวชกรณ์   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x25); /*พิกุล กลม กัลยา  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x27); /*แก้วแหวน แก้วตา กองแก้ว supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x28); /*กุศล กุศล บรรยากาศ   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x29); /*อภิรักษ์ ประจักษ์ กฤษศิริ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x2A); /*แก๊ส ดอกสร้อย ฟิสิกส์ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x2C); /*มหากาฬ กาฬสินธุ supakorn*/
            // OptionRows[ui16Code].setCharOption((int )0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
			 * Success end
			 */
			return 0;
		}

		/// <summary>
		/// SetMap_KHO_KAI - setup the map matrix for KHO_HAI ข
		/// </summary>
		/// <returns>0 on success, otherwise -1</returns>
		/// <remarks>
		/// based on CanMix project by sarayut chaisuriya, Weerachai Sa-ngoun_kittipha on 2023-11-21
		/// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
		/// 2025-05-01 Sarayut ปรับแก้โดยใช้ข้อมูลจาก วีรชัยแล้ว
		/// </remarks>
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		/* 00  -     ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0,   00 */

		/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
		/* 01  0,    0,    0,    1,    1,   1,    0,    0,    0,    1,    1,    1,    0,   0,    0,    0,   01 */

		/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0    02 */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		/* version
				1 2024-05-01 Sarayut Chaisuriya, create on c#
		 */
		private int SetMap_Kho_Kai()
		{
			UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_KHO_KAI - (UInt16 )0x0E00);
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0,   00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x01);     /*เขก เรียนแขก ขิก   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x04);		/* พยัคฆขัคศฤงคาล, สุรขัคอนันต์ */
			OptionRows[ui16Code].setCharOption((int )0x07);     /*เข้มแข็ง กล้าแข็ง ของดี   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0A);		/* ขัช ขัชก */
			OptionRows[ui16Code].setCharOption((int )0x0D);		/* เช๋ญ ทักขิญ ลำเข็ญ เข็ญใจ */
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 01  0,    0,    0,    1,    1,   1,    0,    0,    0,    1,    1,    1,    0,   0,    0,    0,   01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x13);  /*ทักขิณ ขัณฑ ศิขัณฑ์  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x14);  /*ขัดเปา ขัดขวาง ขัดเกลา   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x15);  /* ขัตติยะ สิทธิเขต รักขิต supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x19);  /*เขียนคำ ขอบขัน ขุนหมื่น supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1A);  /*ขอบคุณ ขบคิด ขบขัน  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1B);		/*  วิกเขป สังเขป  */
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0    02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x20);	/* สังโขภ ธาติโขภ */
			OptionRows[ui16Code].setCharOption((int )0x21); /*เข้มแข็ง ขุมทรัพย์ แขมพิมาย supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x22); /*แดงเขียว ไพรเขียว ผิวเขียว  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x23);	/* ปฏิสังขรณ์ ศิงขร */
			OptionRows[ui16Code].setCharOption((int )0x25); /* ขลม โขลง ขี้ลอก supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x27); /* บัวเขียว ขาว ฟักข้าว   supakorn*/
            /*
			 * Success end
			 */
			return 0;
		}
		/// <summary>
		/// SetMap_KHOKWAI - setup the map matrix for KHO_KWAI ค
		/// </summary>
		/// <returns>0 on success, otherwise -1</returns>
		/// <remarks>
		/// based on CanMix project by sarayut chaisuriya, Weerachai Sa-ngoun_kittiphan on 20223-11-21
		/// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
		/// </remarks>
		/* Original work from sarayut */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* 00  0,    1,    0,    0,    0,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    0,  00 */
		/* 01  1,    1,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
		/* Work from 20223-11-21 Weerachai Sa-ngoun_kittiphan */
		/* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0,  00 */
		/* 01  0,    0,    0,    1,    1,   0,    0,    0,    0,    1,    1,    0,    0,   0,    0,    0,  01 */
		/* 02  0,    1,    1,    1,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* version
		 		1 2024-05-01 Sarayut Chaisuriya, create on c#
					Weerachi suggest to change at 08 0B 0D 0E   10 11 15 16 17 18 1B 1E 1F   20 25 27 28 29 2A 2C 2D
					Now, sarayut already merge suggest from weerachai
		*/
		private int SetMap_Kho_Kwai()
		{
			UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_KHO_KWAI - (UInt16 )0x0E00);
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x01); /*โคกทอง คำกลาง ช้างโคกสูง  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x07); /* ใจคง คงควร supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x0A); /*คชส่าน โค้ช คชบุตร  supakorn*/
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x10);		/* นงคุฐ อังคุฐ */
			OptionRows[ui16Code].setCharOption((int )0x11);		/* ลคุฑ ครุฑ */
			OptionRows[ui16Code].setCharOption((int )0x13);     /*ช่อคูณ คูณกลาง โชคคุณ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x14);     /* คิดเพียร คิดเห็น คิดการ  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x15);		/* โคตรไม้ อนาคต ผ้าคอตต้อน พบในชื่อคน แค็ตตาล็อก เนียโคต*/
			OptionRows[ui16Code].setCharOption((int )0x16);		/* คูถ พบใน dict2542 คำเดียว */
			OptionRows[ui16Code].setCharOption((int )0x17);		/* ต้นแคททรียา แอคคอทด์ คัทซี */
			OptionRows[ui16Code].setCharOption((int )0x18);		/* คาธ มคธ มุคธ์ คี๊ธแฮริส แคธอินเตอร์เทรด คัธรียา */
			OptionRows[ui16Code].setCharOption((int )0x19);     /* คนควร คนเก่ง คำนนท์  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1A);     /* แคบหมู โคบอลต์ ควบคุม  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1B);		/* แค๊ป เฮลิคอปเตอร์ แคปซูล แอปพลิเคชัน */
			OptionRows[ui16Code].setCharOption((int )0x1E);		/* คัพภํ ศัพท์ องคาพยพ พรรคพวก */
			OptionRows[ui16Code].setCharOption((int )0x1F);		/* เคฟล่า ค็อฟฟี่ ดิสคัฟเวอรี เซลส์คี๊ฟเม้นท์ ดิโอเรียนทัลสคาฟซ์ */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    0,    1,    0,    1,   1,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x21); /* คมคาย คมสัน คุ้มเรือน supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x22); /*เคยศึก คู่เคียง คดเคี้ยว  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x23); /*ครองใจ สาคร อัครบุตร supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x25);	/* มงคล ออพติคอล แคล */
			OptionRows[ui16Code].setCharOption((int )0x27);	/* ควร คาร แควร์ คิ้ว */
			OptionRows[ui16Code].setCharOption((int )0x28);	/* นเรศวร นาเคศ */
			OptionRows[ui16Code].setCharOption((int )0x2A);	/* คอสเมติค ดอกแคสเปีย กลูโคส */
			OptionRows[ui16Code].setCharOption((int )0x2C);	/* ครุฬ ลคุฬ */
			//OptionRows[ui16Code].setCharOption((int )0x2D);	/* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
			/*
			 * Success end
			 */
			return 0;
		}
		/// <summary>
		/// SetMap_KHO_RAKHANG - setup the map matrix for KHO_RAKHANG ฆ
		/// </summary>
		/// <returns>0 on success, otherwise -1</returns>
		/// <remarks>
		/// based on CanMix project by sarayut chaisuriya, Weerachai Sa-ngoun_kittiphan on 20223-11-21
		/// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
		/// </remarks>
		/* Original work from sarayut */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
		/* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
		/* 02  0,    1,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  02 */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* Work from 20223-11-21 Weerachai Sa-ngoun_kittiphan */
		/* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
		/* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
		/* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  02 */
		/* version
			 	1 2024-05-01 Sarayut Chaisuriya, create on c#
					Weerachi suggest to change at 19 21 29 
					Now, sarayut already merge suggest from weerachai
		*/
		private int SetMap_Kho_Rakhang()
		{
			UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_KHO_RAKHANG - (UInt16 )0x0E00);
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,   00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x07);		/* ระฆัง */
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,   01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x15);      /* เฆ่ฅ แฆ่ฅ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x19);		/* เฆี่ยน พยัคฆิน เวฆิน */
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 02  0,    1,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x21);		/* ทิฆัมพร ฐาฆัมทิพย์ */
			OptionRows[ui16Code].setCharOption((int )0x29);		/*  โฆษณา นิรโฆษ นฤโฆษ */
            /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
			/*
			 * Success end
			 */
			return 0;
		}

		/// <summary>
		/// SetMap_NGO_NGU - setup the map matrix for NGO_NGU ง
		/// </summary>
		/// <returns>0 on success, otherwise -1</returns>
		/// <remarks>
		/// based on CanMix project by sarayut chaisuriya, Weerachai Sa-ngoun_kittiphan on 20223-11-21
		/// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
		/// </remarks>
		/* Original work from sarayut */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
		/* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0   02 */
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* Work from 20223-11-21 Weerachai Sa-ngoun_kittiphan */
		/* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
		/* 01  0,    0,    0,    0,    1,   0,    0,    0,    0,    0,    1,    1,    0,   0,    0,    0,  01 */
		/* 02  0,    1,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
		/* version
			 	1 2024-05-01 Sarayut Chaisuriya, create on c#
					Weerachi suggest to change at 04 08 0A 0B   15 17 18 19 1E 1F   20 23 25 27 2A 2D
					Now, sarayut already merge suggest from weerachai
		*/
		private int SetMap_Ngo_Ngu()
		{
			UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_NGO_NGU - (UInt16 )0x0E00);
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,   00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x01);		/* งก โงกสูงเนิน งอก งั่ก เงือก งัด */
			OptionRows[ui16Code].setCharOption((int )0x07);		/* งง งวง ง่อง แง่ง หชกระจองหง่อง */
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 01  0,    0,    0,    0,    1,   0,    0,    0,    0,    1,    1,    1,    0,   0,    0,    0,   01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
			OptionRows[ui16Code].setCharOption((int )0x14);     /*ทองดวง สงัด งดงาม  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x19);		/* งาน เงิน เงื่อน งอน */
			OptionRows[ui16Code].setCharOption((int )0x1A);     /*สงบ  งาบๆ เงีบยเหงา   supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1B);     /* ทองปอ ก้างปลา พุงปลา supakorn*/
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   1,    0,    0    02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x21);     /*งั่ฑ ง่าฑ งิ่ฑ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x22);     /*เสงี่ยม ว่าง่าย เสงี่ยม  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x23);		/* ผงร [ผะ-หงอน] ผงาร */
			OptionRows[ui16Code].setCharOption((int )0x25);		/* ทังวล กังวล โคกวงวลวิทยา */
			OptionRows[ui16Code].setCharOption((int )0x27);		/* โง้ว งิ้ว ระดังงัว เงี้ยว ง้าว */
			// OptionRows[ui16Code].setCharOption((int )0x2D);	/* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
			/*
			 * Success end
			 */
			return 0;
        }

        /// <summary>
        /// SetMap_CHO_CHAN - setup the map matrix for CHO_CHAN จ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #อาจารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    1,    1,    0,   1,    0,    0,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /// #pada
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   1,    0,    0,  00 */
        /* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    1,    0,    0,    0,   0,    0,    0   02 */
        private int SetMap_Cho_Chan()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_CHO_CHAN - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   1,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /*ใจกล้า คงประจักษ์ เจ็กมา   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x04); /*บริจาค ร์โปรเจคท์ แจ็ค*/
            OptionRows[ui16Code].setCharOption((int)0x07); /*กระจ่างโพธิ์ จงเพียร พุทธจง supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0A); /*จิชดาเดค นส จิชดา พช*/
            OptionRows[ui16Code].setCharOption((int)0x0B); /*เทรดแอนด์โลจิซทิคส์สยาม แจซเพอร์ครีเอชั่น แจ๊ซมีน่าครีเอชั่น */
            OptionRows[ui16Code].setCharOption((int)0x0D); /*ประจัญ มารผจญ จัญไร  supakorn*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /*นาง กาญจนา จูฑศฤงค์ นาย พยอม จูฑศฤงค์ นาย วิสุทธิ จูฑปริกขานนท์*/
            OptionRows[ui16Code].setCharOption((int)0x13); /*จัณฑาล จัณฑ์ วิจุณ  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x14); /* เจ็ดมา ประจาด บรรเจิด supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x15); /*เจตนา ใจตรง จิตรสม supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x17); /*จัทร์หอม โจทย์ ปัจจุทธรณ์ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x18); /*นาย สุกิจ สิทธิสัจจธรรม */
            OptionRows[ui16Code].setCharOption((int)0x19); /*เจนนา จันดี จั่นขุนทด  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x1B); /*ใจประเสริฐ เจือปน ใจปลาวิว    supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x1E); /*เบญจพร เบญจพรชัย เบญจพลอะไหล่1992*/
            OptionRows[ui16Code].setCharOption((int)0x1F); /*เบญจฟลาวเวอร์ ตัดเสื้อเจฟฟี่ บจก เจฟเฟอร์สันเทรดดิ้งคัมป*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    1,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /*เบญจภรณ์วัฒนา นส เบญจภรณ์ ผลิตวานนท์ นส เบญจภรณ์ อ่อนละมัย */
            OptionRows[ui16Code].setCharOption((int)0x21); /*จอมแก้ว แจ่มศรี จุมทา  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x22); /* เจียง กำจาย เจียด   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x23); /* เทพจร กำจร จร์ญ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x25); /* จำลอง จุลรักชา จลาจล supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x27); /* ใจวงค์ กระจาว จวง  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x28); /*เบญจศก*/
            OptionRows[ui16Code].setCharOption((int)0x29); /* เจษฎา จรรโจษ โจษจน  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x2A); /*ปัจจูส หจก สมชัยโลจิสติคส์ หจก ออนเนสท์แอ๊ดจัสท์เตอร์*/
            // OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_CHO_CHING - setup the map matrix for CHO_CHING ฉ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Natthawut, on 2024-05-02
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /* Original work from sarayut */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00	0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    1,    0,	 00 */
        /* 01	1,    0,    0,    0,    1,   1,    0,    1,    0,    1,    1,    0,    0,   0,    1,    0,	 01 */
        /* 02	0,    1,    1,    0,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0	 02 */

        /* 00   0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01   1,    0,    0,    0,    1,   1,    0,    1,    0,    1,    1,    0,    0,   0,    1,    0,  01 */
        /* 02   0,    1,    1,    0,    0,   1,    0,    1,    1,    0,    0,    0,    0,   0,    0,    0   02 */

        private int SetMap_Cho_Ching()
        {
        	UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_CHO_CHING - (UInt16 )0x0E00);

            /*      00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00	0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    1,    0,	00 */
            /* 00	0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,	00 */
            /* 00 -       ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* ฉุกเฉิน กงฉาก ฉีก  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x07); /* กระเฉง โฉ่งฉ่าง ฉาง  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0E); /*ฉั่ฎ ฉ่าฎ ฉิ่ฎ supakorn*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01	1,    0,    0,    0,    1,   1,    0,    1,    0,    1,    1,    0,    0,   0,    1,    0,	 01 */
            /* 01   1,    0,    0,    0,    1,   1,    0,    1,    0,    1,    1,    0,    0,   0,    1,    0,   01 */
            /* 01   ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x10); /* ฉัฐกานต์ ฉัฐ supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x14); /* ฉะฉาด กระฉูด กระเฉด supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x15); /* ฉัตร ปาริฉัตร ฉัตรมงคล supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x17); /* เฉท ฉาทนะ บริเฉท  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x19); /*ฉันทาคติ ฉันวุติ ฉาดฉาน  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1A); /*เฉียบ ฉาบ ฉับๆ  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x1E); /*ฉัพพรรณร ฏิปุจฉาพยากรณ  supakorn*/
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02	0,    1,    1,    0,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0	02 */
            /* 02   0,    1,    1,    0,    0,   1,    0,    1,    1,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02   ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x21); /*โฉมทอง เฉม ฉิมพลี supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x22); /* ฉวย ฉาย ฉะเฉื่อย    supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x25); /* เฉลย ฉลองชัย ฉลอม  supakorn*/
            OptionRows[ui16Code].setCharOption((int )0x27); /*ฉวย เฉียว   supakorn*/
            /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for CHO_CHANG ช
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Pada Insawang on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>

        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
        /* 01  1,    0,    1,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /* pada */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   1,    1,    1,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Cho_Chang()
        {
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_CHO_CHANG - (UInt16 )0x0E00);
			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   1,    1,    1,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);  /* ช่อกลาง กรรโชก ช็อกโกเลต supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x04);  /*โชคคุณ ราชคม เจริญโชค   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x07);  /*ช่างเหล็ก เชียงใหม่ ช่างไม้ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x08);  /*เชียจ ใช้จ ชะจ  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0A);  /*ประชาชน เชื้อชาติ ชัชวาล supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0B);  /*ชั่ซ ช่าซ ชิ่ซ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0D);  /*เชาว์ชาญ เชิญ ชัยชาญ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0E);  /*ชั่ฎ ช่าฎ ชิ่ฎ  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x0F);  /*พิเชฏฐ์ ชัฏ เชฏฐ์  supakorn*/

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  1,    0,    1,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* พิเชฐ เชฐพัฒนา ใชฐ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x12);  /* ชั่ฒ ช่าฒ [ชิ่ฒ   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x13); /*ชิณณะ สมโภชณ์ ชุณหปักษ  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x14);  /*ชุดนอก เชิดชัย เช็ดหน้า supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x15); /*ชาตรี พิชิต วิชิต  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x17);  /*เมทัลชีท ชูทรัพย์ บีเชิ๊ท supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x18); /*ราชธรรม วิชาธร ธัชธร   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x19);  /* เจริญชนม์ สดชื่น เช่น  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x1A);  /* ชอบใจ ชอบธรรม ชอบสวน   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x1B);  /*ชัปนะ ราโชปโภค รัชชูปการ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x1E);  /*คงชีพ เดชพระคุณ ชุชีพ  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x1F);  /*เชฟ เชื่อฟัง ชีฟอง  supakorn*/

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);  /*คชาภรณ์ ชั่ภ แชภ  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x21); /* โคตรชุม ชมเชย ชมกลาง   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x22);  /*เทียรชัย แก้วไชย ไชยศิริ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x23);  /*เพชรแก้ว  เพชรบุญ เพ็ชรลา supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x25); /*ชลอ ชลธาร เชลย  supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x27);  /* ช่วงศรี ชาวไร่ ชาวเมือง supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x28);  /* ชูศรี เดชศรีษะ เวชศรีสัม   supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x29);  /* เชษฐ มัญชิษฐ สรุเชษฐ์ supakorn*/
            OptionRows[ui16Code].setCharOption((int)0x2A);  /*เชื้อสุข ราชสมบัติ เชื้อสาย    supakorn*/
            // OptionRows[ui16Code].setCharOption((int)0x2D);   /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for SO_SO ซ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /* pada work */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    1,   1,    0,    0,    0,    1,    1,    1,    0,   0,    0,    1,  01 */
        /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_So_So()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_SO_SO - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /** ซัก ซอกแซก ซาก */
            OptionRows[ui16Code].setCharOption((int)0x04); /** แซค(ชื่อคน) ซ็อคเกอร์(ทับศัพท์ภาษาอังกฤษ) มอเตอร์ไซค์ */
            OptionRows[ui16Code].setCharOption((int)0x07); /** ซอง เซ็ง ซึ้ง */
            OptionRows[ui16Code].setCharOption((int)0x08); /** ซอสเซจ(ทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x0A); /** เซิช(ทับศัพท์ภาษาอังกฤษ) */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    0,    1,   1,    0,    0,    0,    1,    1,    1,    0,   0,    0,    1,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x14); /** ดีไซด์(ทับศัพท์ภาษาอังกฤษ) คาร์บอนไดออกไซด์ ซัดข้าวสาร */
            OptionRows[ui16Code].setCharOption((int)0x15); /** เซตหนัง เว็บไซต์ */
            OptionRows[ui16Code].setCharOption((int)0x17); /** เซ็ท แอนทาไซท์ เซ็ทอัพ(ทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x18); /** เซาธ์(ทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x19); /** ซ้อน ซน ซ่อน */
            OptionRows[ui16Code].setCharOption((int)0x1A); /** ซับ ซาบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /** ซิป ซุป คอนเซ็ปท์(ทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x1E); /** ซัพพอร์ต ซัพพลาย */
            OptionRows[ui16Code].setCharOption((int)0x1F); /** ซอฟท์แวร์(ทับศัพท์ภาษาอังกฤษ) เซฟตี้(ทับศัพท์ภาษาอังกฤษ) */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            /*OptionRows[ui16Code].setCharOption((int )0x20);*/ /** ภ 0x20 ไม่มีคำที่สะกดด้วย_ภ */
            OptionRows[ui16Code].setCharOption((int)0x21); /** ซึม ซ่อม ซม.(ตัวย่อของเซนติเมตร)  */
            OptionRows[ui16Code].setCharOption((int)0x22); /** ซ้าย ซอย ซวย */
            OptionRows[ui16Code].setCharOption((int)0x23); /** โปรเซสเซอร์(ทับศัพท์ภาษาอังกฤษ) เซอร์โว(ทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x25); /** ดีเซล พิกเซล แคปซูล */
            OptionRows[ui16Code].setCharOption((int)0x27); /** จิ๊กซอว์ กระซวก แซว */
            /*OptionRows[ui16Code].setCharOption((int )0x28);*/ /** ศ 0x28 ไม่มีคำที่สะกดด้วย_ศ */
            /*OptionRows[ui16Code].setCharOption((int )0x29);*/ /** ษ 0x29 ไม่มีคำที่สะกดด้วย_ษ */
            OptionRows[ui16Code].setCharOption((int)0x2A); /** ซอส ออสโมซิส โปรเซสเซอร์ */
            // OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for CHO_CHOE ฌ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    0,    1,    0,   1,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0   02 */
        /* pada */
        /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */

        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Cho_Choe()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_CHO_CHOE - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x07); /** โพชฌงค์ ภุฌงค์(ชื่อคน) ท้าวภุชฌงค์(นามสกุล) */
            OptionRows[ui16Code].setCharOption((int)0x0A); /** ฌิชย์ไทย ฌัชชา ฌชนนท์ */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x15); /** อัชฌัตติก */
            OptionRows[ui16Code].setCharOption((int)0x19); /** ฌาน มัชฌันติก อรูปฌาน */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,    0,    1,    0,   1,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0   02 */
            /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x21); /** มัชฌิมชนบท มัชฌิมวิทยา มัชฌิมสยาม */
            OptionRows[ui16Code].setCharOption((int)0x23); /** ปฐมฌาร ฆฌรรัตน์ */
            OptionRows[ui16Code].setCharOption((int)0x25); /** วิฌวล ฌัลลิกา */
            OptionRows[ui16Code].setCharOption((int)0x2D);/* กรณี อ ให้ถือว่าสะกดได้เอาไว้ก่อน:  */
            /*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for YO_YING ญ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    1,    0,   1,    0,    0,    0,    1,    1,    1,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    1,    0,    0,   0,    0,    0,    1,    0,    0,    0,    0,   0,    0,    0   02 */
        /* pada work */
        /* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    1,    0,   1,    0,    0,    0,    1,    1,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Yo_Ying()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_YO_YING - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /** เหรัญญิก อารัญญิก  */
            OptionRows[ui16Code].setCharOption((int)0x07); /** หญิง  */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    1,    0,   1,    0,    0,    0,    1,    1,    1,    0,   0,    0,    0,  01 */
            /* 01  0,    0,    0,    1,    0,   1,    0,    0,    0,    1,    1,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x13); /** สัญญาณ ประติญาน */
            OptionRows[ui16Code].setCharOption((int)0x15); /** ญัตติ อนุญาต เบญญาตม์(ชื่อคน) */
            OptionRows[ui16Code].setCharOption((int)0x19); /** ญวน ปฏิญาน วิญญาน */
            OptionRows[ui16Code].setCharOption((int)0x1A); /** ญิบ หญิบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /** อาชญัปติ์  */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    0,    1,    0,    0,   0,    0,    0,    1,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  0,    0,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x22); /** เญยธรรม ไญยธรรม */
            OptionRows[ui16Code].setCharOption((int)0x28); /** สมเญศ */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for DO_CHADA ฎ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    0,    1,    0,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /* pada work */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    0,    1,    0,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Do_Chada()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_DO_CHADA - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /** ไตรปิฎก ศาฎก โปฎก(นามสกุล) */
            OptionRows[ui16Code].setCharOption((int)0x07); /** ปฤษฎางค์ อัษฎางค์ ดุสฎังค์(นามสกุล) */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x19); /** สระฎัน(นามสกุล) กฤษฎิน(ชื่อคน) */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,    0,    1,    0,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  0,    1,    0,    1,    0,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x21); /** กระฎุมพี กุฎุมพี */
            OptionRows[ui16Code].setCharOption((int)0x23); /** ราษฎร สุราษฎร์ธานี รุราษฎร์ */
            OptionRows[ui16Code].setCharOption((int)0x25); /** ชฎิล ปฎล นวปฎล */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for TO_PATAK D
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, pornpol on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    1,   0,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0   02 */
        /* pornpol work */
        /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_To_Patak()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_TO_PATAK - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0,  00 */
            /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /** ปฏัก ศรีโปฏก อานัฏก์ */
            OptionRows[ui16Code].setCharOption((int)0x04); /** ปฏิคหิต ปฏิคคหิต */
            OptionRows[ui16Code].setCharOption((int)0x0D); /** ปฏิญญา ปฏิญญาวิบูล */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0   02 */
            /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
			// OptionRows[ui16Code].setCharOption((int )0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
			/*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for THO_THAN ฐ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    1,    0,    0,    0,   0,    1,    0,  01 */
        /* 02  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    1,    0,    0,   0,    0,    0   02 */
        /* Pornpol work */
        /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Tho_Than()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_THO_THAN - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /** กัณฐก สันทิฐิก- อุปัฏฐาก */
            OptionRows[ui16Code].setCharOption((int)0x07); /** กุฎฐัง อัฏฐังค์ อัฏฐังสะ */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    1,    0,    0,    0,   0,    1,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x15); /** ฐิตพร(ชื่อคน) ฐิตธนี(ชื่อคน) */
            OptionRows[ui16Code].setCharOption((int)0x19); /** ฐาน กฐิน เวฐน์ */
            OptionRows[ui16Code].setCharOption((int)0x1E); /** โผฏฐัพพะ  */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    1,    0,    0,   0,    0,    0   02 */
            /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x21); /** ปฐม อัฐม นครปฐม */
            OptionRows[ui16Code].setCharOption((int)0x2A); /** โกฐาส  */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for THO_NANGMONTHO ฑ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    0,    0,    1,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    1,    0,   1,    0,    0,    1,    0,    0,    0,    0,   0,    0,    0   02 */
        /* Pornpol work */
        /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Tho_Nangmontho()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_THO_NANGMONTHO - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /** ฑาก มณฑก มัณฑุก */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   1,    0,    0,    0,    0,    0,    1,    0,   0,    0,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x15); /** บัณฑิต ยมฑูต ลีละฑุต */
            OptionRows[ui16Code].setCharOption((int)0x1B); /** มณฑป มรฑป บิณฑาปสิทธิ์ */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    0,    0,    1,    0,   1,    0,    0,    1,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x23); /** ไพฑูรย์ วิฑูรย์ บัณฑร */
            OptionRows[ui16Code].setCharOption((int)0x25); /** ปริมณฑล กุณฑล จัณฑาล */
            OptionRows[ui16Code].setCharOption((int)0x28); /** โฆฑศ  */
            //OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
			* Success end
			*/
			return 0;
		}
        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for THO_PHUTHAO ฒ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// sarayut review on 2024-06-04
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* Original work from sarayut */
        /* 00  0,    1,    0,    0,    1,   0,    0,    0,    0,    0,    1,    0,    0,   0,    1,    1,  00 */
        /* 01  1,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Tho_Phuthao()
        {
            //    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_THO_PHUTHAO - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
			/* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */

            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    0,    0,    0,    0,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
			/* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
             /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /* ฮ 0x0E not spelling consonant */
			/*
			* Success end
			*/
			return 0;
		}


        /// <summary>
        /// SetMap_NO_NEN - setup the map matrix for NO_NEN ณ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Natthawut on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>

        /* Original work from sarayut */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    1,    0,    0,    1,   0,    0,    0,    0,    0,    1,    0,    0,   0,    1,    1,  00 */
        /* 01  1,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_No_Nen()
    	{
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_NO_NEN - (UInt16 )0x0E00);

			/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
			/* 00  0,    1,    0,    0,    1,   0,    0,    0,    0,    0,    1,    0,    0,   0,    1,    1,  00 */
			/* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
			/* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* โกณก เรณุก เวณิก */
            OptionRows[ui16Code].setCharOption((int)0x04); /* ซีรณัคคิ */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* พงคพณิช ณัชชา */
            OptionRows[ui16Code].setCharOption((int)0x0E); /* ณัฎวันฒน์ */
            OptionRows[ui16Code].setCharOption((int)0x0F); /* ณัฏชูพงศ์ ปณิฏฐา */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  1,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* ณัฐพล ณฐพล */
            /*OptionRows[ui16Code].setCharOption((int	)0x14);*/ /* ด 0x14 ไม่มีคำที่สะกดด้วย_ด */
            OptionRows[ui16Code].setCharOption((int)0x15); /* คณิต ปราณีต */
            OptionRows[ui16Code].setCharOption((int)0x17); /* ประณุท */
            /*OptionRows[ui16Code].setCharOption((int	)0x18);*/ /* ธ 0x18 ไม่มีคำที่สะกดดเวย_ธ */
            OptionRows[ui16Code].setCharOption((int)0x19); /* ผณิน วงศ์อาณันย์ คณน */
            /*OptionRows[ui16Code].setCharOption((int	)0x1A);*/ /* ณ 0x1A ไม่มีคำที่สะกดด้วย_ณ */
            /*OptionRows[ui16Code].setCharOption((int	)0x1B);*/ /* ป 0x1B ไม่มีคำที่สะกดด้วย_ป */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* มหรณพ */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    0,    0,    1,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            /*OptionRows[ui16Code].setCharOption((int )0x20);*/ /* ภ 0x20 ไม่มีคำที่สะกดด้วย_ภ */
            OptionRows[ui16Code].setCharOption((int)0x21); /* ประณม ประณาม ปกรณัม */
            /*OptionRows[ui16Code].setCharOption((int )0x22);*/ /* ย 0x22 ไม่มีคำที่สะกดด้วย_ย */
            OptionRows[ui16Code].setCharOption((int)0x23); /* เณร */
            OptionRows[ui16Code].setCharOption((int)0x25); /* กุณาล */
            /*OptionRows[ui16Code].setCharOption((int )0x27);*/ /* ว 0x27 ไม่มีคำที่สะกดด้วย_ว */
            OptionRows[ui16Code].setCharOption((int)0x28); /* คเณศ ณิศรา */
            OptionRows[ui16Code].setCharOption((int)0x29); /* ณัษฐา ขณิษฐา ณษมา */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* ปัณณาส */
			//OptionRows[ui16Code].setCharOption((int )0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */


			/*
			* Success end
			*/
			return 0;
			}

        /// <summary>
        /// SetMap_DO_DEK - setup the map matrix for DO_DEK ด
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Natthawut on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>

        /* Original work from sarayut */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */

	    /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
	    /* 01  0,    0,    0,    0,    1,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
	    /* 02  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        private int SetMap_Do_Dek()
        {
    	    UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_DO_DEK - (UInt16 )0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /*วันดึก ดอกไม้ สะดวก*/
            OptionRows[ui16Code].setCharOption((int)0x04); /* โปรดัคส์(คำทับศัพท์ภาษาอังกฤษ) เซ็นจูรี่เด็คคอร์(คำทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x07); /* แดง ดวงเงิน ดงกัลยา */
            OptionRows[ui16Code].setCharOption((int)0x08); /* พระสมเด็จ เผด็จ ดุจ */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* เดชพระคุณ ดัชนี สวีดิช */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* เดซติเนซ เดอะไดซ์ */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* กฤดาญชลี */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    0,    1,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* ดิฐ */
            /*OptionRows[ui16Code].setCharOption((int )0x13);*/ /* ณ 0x13 ไม่มีคำที่สะกดด้วย_ณ */
            OptionRows[ui16Code].setCharOption((int)0x14); /* เด็ด โดด ดีด */
            OptionRows[ui16Code].setCharOption((int)0x15); /* อดีต เครดิต ดัตซ์ */
            OptionRows[ui16Code].setCharOption((int)0x17); /* ออดิท เจไดท์ ดอทคอม */
            OptionRows[ui16Code].setCharOption((int)0x18); /* ดอธเรสโซลูชั่น */
            OptionRows[ui16Code].setCharOption((int)0x19); /* ด่าน ดุนมะดัน */
            OptionRows[ui16Code].setCharOption((int)0x1A); /* ประดับ คำดิบ ดาบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /* อแดปเตอร์ สันดาป สดูป */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* แดพยูวี */
            OptionRows[ui16Code].setCharOption((int)0x1F); /* ดีฟเลิฟ เดฟเตอร์ เซฟไดฟ์ */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /* เศวดีภ */
            OptionRows[ui16Code].setCharOption((int)0x21); /* ดม โดม กันดั้ม */
            OptionRows[ui16Code].setCharOption((int)0x22); /* โดย ดาย เดี๋ยว */
            OptionRows[ui16Code].setCharOption((int)0x23); /* อุดร นิรันดร์ ไดร์ฟ */
            OptionRows[ui16Code].setCharOption((int)0x25); /* สมดุล นพดล โมเดล */
            OptionRows[ui16Code].setCharOption((int)0x27); /* ดวง ดาว เดี่ยว */
            OptionRows[ui16Code].setCharOption((int)0x28); /* กษิดิศ จุลดิศ */
            OptionRows[ui16Code].setCharOption((int)0x29); /* ดิษเจริญ กระดาษ */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* ฮาร์ดดิสค์ */
            OptionRows[ui16Code].setCharOption((int)0x2C); /* ดาฬ */
            // OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */


            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_TO_TAO - setup the map matrix for TO_TAO ต
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Natthawut on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>

        /* Original work from sarayut */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
	    /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
	    /* 01  0,    0,    0,    1,    1,   0,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
	    /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */

	    /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
	    /* 01  0,    0,    0,    1,    1,   0,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
	    /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */

        private int SetMap_To_Tao()
        {
    		UInt16 ui16Code=(UInt16 )((UInt16 )ThaiClass.THAI_CHARACTER_TO_TAO - (UInt16 )0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x01); /* ตก,แตก,ติ้ก,ตอก Naratip */
            
            /*OptionRows[ui16Code].setCharOption((int )0x04); ค 0x04 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int )0x06); ฆ 0x06 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int )0x07);
            OptionRows[ui16Code].setCharOption((int )0x08);
            OptionRows[ui16Code].setCharOption((int )0x0A);
            OptionRows[ui16Code].setCharOption((int )0x0B);
            OptionRows[ui16Code].setCharOption((int )0x0D);
            
            /* OptionRows[ui16Code].setCharOption((int )0x0F);ฏ 0x0F ไม่สามารถนำมาเป็นตัวสะกด */
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    1,    1,   0,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   0,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int )0x13);
            
            /* OptionRows[ui16Code].setCharOption((int )0x14);ฑ 0x14 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int )0x16);
            
            /*OptionRows[ui16Code].setCharOption((int )0x17); ท 0x17 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int )0x18); ธ 0x18 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int )0x19);
            OptionRows[ui16Code].setCharOption((int )0x1A);
            OptionRows[ui16Code].setCharOption((int )0x1B);
            
            /*OptionRows[ui16Code].setCharOption((int )0x1E); พ 0x1E ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int )0x1F); ฟ 0x1F ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            /* ภ 0x20 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int )0x20);
            OptionRows[ui16Code].setCharOption((int )0x21);
            OptionRows[ui16Code].setCharOption((int )0x22);
            OptionRows[ui16Code].setCharOption((int )0x23);
            OptionRows[ui16Code].setCharOption((int )0x25);
            OptionRows[ui16Code].setCharOption((int )0x27);
            
            /*OptionRows[ui16Code].setCharOption((int )0x28); ฦ 0x28 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int )0x29); ษ 0x29 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int )0x2A);
            
            /*OptionRows[ui16Code].setCharOption((int )0x2C); ฬ 0x2C ไม่สามารถนำมาเป็นตัวสะกด */
            //OptionRows[ui16Code].setCharOption((int )0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */


            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for Tho_Thung ถ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #อาจารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /// #rawipass
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F		*/
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */

        private int SetMap_Tho_Thung()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_THO_THUNG - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            
            /*OptionRows[ui16Code].setCharOption((int)0x04); ค 0x04 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08);
            
            /*OptionRows[ui16Code].setCharOption((int)0x0A); ช 0x0A ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x0B); ซ 0x0B ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            
            /*OptionRows[ui16Code].setCharOption((int)0x13); ณ 0x13 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x14);
            
            /*OptionRows[ui16Code].setCharOption((int)0x15); ต 0x15 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x17); ท 0x17 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x18); ธ 0x18 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            
            /*OptionRows[ui16Code].setCharOption((int)0x1B); ป 0x1B ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x1E); พ 0x1E ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x1F); ฟ 0x1F ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            
            /*OptionRows[ui16Code].setCharOption((int)0x20); ภ 0x20 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x21);
            
            /*OptionRows[ui16Code].setCharOption((int)0x22); ย 0x22 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            
            /*OptionRows[ui16Code].setCharOption((int)0x28); ศ 0x28 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x29); ษ 0x29 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x2A); ส 0x2A ไม่สามารถนำมาเป็นตัวสะกด */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }
		
		/// <summary>
        /// SetMap_XX - setup the map matrix for To_Thahan ท
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
		/// #อาจารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
		/* 01  1,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
		/// #rawipas
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
		/* 01  1,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        private int SetMap_To_Thahan()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_TO_THAHAN - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1, /* 00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            
            /*OptionRows[ui16Code].setCharOption((int)0x04); ค 0x04 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x07);
            
            /*OptionRows[ui16Code].setCharOption((int)0x08); จ 0x08 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x0A);
            
            /*OptionRows[ui16Code].setCharOption((int)0x0B); ซ 0x0B ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x0D); ญ 0x0D ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x0E); ฎ 0x0E ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x0F); ฏ 0x0F ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  1,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            
            /*OptionRows[ui16Code].setCharOption((int)0x10); ฐ 0x10 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x13);
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E);
            
            /*OptionRows[ui16Code].setCharOption((int)0x1F); ฟ 0x1F ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            
            /*OptionRows[ui16Code].setCharOption((int)0x20); ภ 0x20 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29);
            OptionRows[ui16Code].setCharOption((int)0x2A);
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            OptionRows[ui16Code].setCharOption((int)0x2F);
            /*
             * Success end
             */
            return 0;
        }
		
		/// <summary>
        /// SetMap_XX - setup the map matrix for Tho_Thong ธ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
		/// #จารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
		/* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
		/// #ravipas
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
		/* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        
        private int SetMap_Tho_Thong()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_THO_THONG - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            
            /*OptionRows[ui16Code].setCharOption((int)0x01); ก 0x01 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x04); ค 0x04 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x07);
            
            /*OptionRows[ui16Code].setCharOption((int)0x08); จ 0x08 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x0A);
            
            /*OptionRows[ui16Code].setCharOption((int)0x0B); ซ 0x0B ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x0D);
            
            /*OptionRows[ui16Code].setCharOption((int)0x0F); ฏ 0x0F ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            
            /*OptionRows[ui16Code].setCharOption((int)0x13); ณ 0x13 ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x14); ด 0x14 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x15);
            
            /*OptionRows[ui16Code].setCharOption((int)0x17); ธ 0x17 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x19);
            
            /*OptionRows[ui16Code].setCharOption((int)0x1A); บ 0x1A ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x1B); ป 0x1B ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x1E); พ 0x1E ไม่สามารถนำมาเป็นตัวสะกด */
            
            /*OptionRows[ui16Code].setCharOption((int)0x1F); ฟ 0x1F ไม่สามารถนำมาเป็นตัวสะกด */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            /* ภ 0x20 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            /*OptionRows[ui16Code].setCharOption((int)0x22);  ย 0x22 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x23);
            /*OptionRows[ui16Code].setCharOption((int)0x25);  ล 0x25 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x27);
            /* OptionRows[ui16Code].setCharOption((int)0x28); ศ 0x28 ไม่สามารถนำมาเป็นตัวสะกด */
            /*OptionRows[ui16Code].setCharOption((int)0x29); ษ 0x29 ไม่สามารถนำมาเป็นตัวสะกด */
            /*OptionRows[ui16Code].setCharOption((int)0x2A); ส 0x2A ไม่สามารถนำมาเป็นตัวสะกด */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }
		
		/// <summary>
        /// SetMap_XX - setup the map matrix for No_Nu น
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
		/// #จารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		/* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    0,    0,   1,    1,    1,  00 */
		/* 01  1,    1,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
        /// #rawipas
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
		/* 01  1,    1,    1,    1,    1,   1,    1,    1,    0,    1,    1,    0,    0,   0,    1,    0,  01 */
		/* 02  0,    1,    1,    1,    1,   1,    0,    1,    1,    1,    1,    0,    1,   0,    0,    0   02 */
        		
        private int SetMap_No_Nu()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_NO_NU - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    0,    0,   1,    1,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /*นอก นก โนก นัก เน็ก Naratip */
            OptionRows[ui16Code].setCharOption((int)0x02); /*สุนัข โหราเท้าสุนัข ชิสุเป็น สุนัขที่มีขนาดเล็ก ขนยาว */
            OptionRows[ui16Code].setCharOption((int)0x04); /*นาค Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x06); /*นาย โสภณ อนัฆพัชรินทร์ นาย จุมพฎ อนัฆพัชรินทร์ */
            OptionRows[ui16Code].setCharOption((int)0x07); /* นอง นาง นั่ง หนึ่ง Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x08); /* กำเน็จ แมเน็จเจอร์(คำทับซับ) Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x0A); /* นิช(ชื่อคน) นงนุช(ชื่อคน) Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x0D); /* อำนาญ ธรรมนูญ Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x0E); /* นัฎฐิกา(ชื่อคน) ชนานาฎ(ชื่อคน) Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x0F); /* นัฏ นาฏศิลป์ Naratip*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    1,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    1,    1,    1,    1,   1,    1,    1,    0,    1,    1,    0,    0,   0,    1,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* นัฐศักดิ์ อำนิฐ Naratip*/
            
            /* OptionRows[ui16Code].setCharOption((int)0x11);  ฑ 0x11 ไม่สามารถนำมาเป็นตัวสะกด */
            OptionRows[ui16Code].setCharOption((int)0x12); /* ธนาฒย์(ชื่อคน) Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x13); /* คำนวณ Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x14); /* นวด กำเนิด นิดหน่อย Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x15); /* เนตร โน็ต ประนีต Naratip */
            OptionRows[ui16Code].setCharOption((int)0x16); /* อนาถ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x17); /* จันทร์ สนิท Naratip */
            OptionRows[ui16Code].setCharOption((int)0x18); /*คนึงนิจ พินิจ วินิจฉัย*/
            OptionRows[ui16Code].setCharOption((int)0x19); /* แน่น ดำเนิน เนิน Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x1A); /* แนบ ขนบ คำนับ นับ Naratip*/
            OptionRows[ui16Code].setCharOption((int)0x1B); /*ระเทศไทยในพระบรมราชินูปถัมภ์ ไทยนิปปอนแอร์ ไทยนิปปัน*/
            OptionRows[ui16Code].setCharOption((int)0x1E); /* นิพพาน Naratip */
            OptionRows[ui16Code].setCharOption((int)0x1F); /*แอดวานซ์นาฟ ไทยเคนแนฟ คุณเนฟ(นางศศิวรีย์ เนตรผง)*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    1,   1,    0,    1,    1,    1,    1,    0,    1,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /*นภมณฑล นภวิถี นภศินธุ์*/
            OptionRows[ui16Code].setCharOption((int)0x21); /* น้อม นาม นม Naratip */
            OptionRows[ui16Code].setCharOption((int)0x22); /* น้อย จำหน่าย Naratip */
            OptionRows[ui16Code].setCharOption((int)0x23); /* นรา นรก Naratip */
            OptionRows[ui16Code].setCharOption((int)0x25); /* นิล นวล Naratip */
            OptionRows[ui16Code].setCharOption((int)0x27); /* มะนาว อำนวย Naratip */
            OptionRows[ui16Code].setCharOption((int)0x28); /* วินาศ NAratip */
            OptionRows[ui16Code].setCharOption((int)0x29); /* มนุษย์ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* นอส(ทับศัพศ์north) Naratip */
            OptionRows[ui16Code].setCharOption((int)0x2C); /* นฬป naratip */
            //OptionRows[ui16Code].setCharOption((int)0x2D);/* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_BoBaimai - setup the map matrix for BoBaimai บ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Weeraphat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*Sarayut
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    1,    1,    1,   1,    0,    1,  00 */
        /* 01  1,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    0,    1,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /*Rawipas */
        private int SetMap_BoBaimai()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_BO_BAIMAI - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    1,    1,    1,   1,    0,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* บก บอก บุก Naratip */
            OptionRows[ui16Code].setCharOption((int)0x04); /* โน็ตบุค บุคคลล Naratip */
            OptionRows[ui16Code].setCharOption((int)0x07); /* บาง บัง เบื้อง Naratip */
            OptionRows[ui16Code].setCharOption((int)0x08); /*อก อาทิ ดำ,นํ้าเงิน,เบจ และสีอื่นๆอีกมาสามา, เขบ็จขบวน, สบจ*/
            OptionRows[ui16Code].setCharOption((int)0x0A); /* บวช Naratip */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* 18บิซ(ชื่อทับศัพศ์) Naratip */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* บุญ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x0F); /* กบฏ Naratip */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* บัฐยาพฤต(ชื่อคน) Naratip */
            OptionRows[ui16Code].setCharOption((int)0x13); /* บัณฑิต บัณทม Naratip */
            OptionRows[ui16Code].setCharOption((int)0x14); /* เบียด บด บูด Naratip */
            OptionRows[ui16Code].setCharOption((int)0x15); /* บุตร แบตเตอร์ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x16); /* ขบถ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x17); /* บท บาท Naratip */
            OptionRows[ui16Code].setCharOption((int)0x18); /* บูธโชว์(ทับศัพท์) Naratip */
            OptionRows[ui16Code].setCharOption((int)0x19); /* บิน บ้าน บาน Naratip */
            OptionRows[ui16Code].setCharOption((int)0x1A); /* แบบ บุบ เบียบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /* บุปผา Naratip */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* บุพเพสันนิวาส Naratip */
            OptionRows[ui16Code].setCharOption((int)0x1F); /* บุฟเฟ Naratip */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    0,    1,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29); /* บุษกล บุษกร บุษบา*/
            OptionRows[ui16Code].setCharOption((int)0x2A); /* เบส บาส โบสถ์ Naratip */
            //OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_PoPla - setup the map matrix for PoPla ป
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Weeraphat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
        /*Sarayut
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    1,   1,    0,    1,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    0,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /*Rawipas */
        private int SetMap_PoPla()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_PO_PLA - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    1,   1,    0,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* ปก ปาก ปัก Naratip */
            OptionRows[ui16Code].setCharOption((int)0x04); /* สเปค โอลิมปิค Nararatip */
            OptionRows[ui16Code].setCharOption((int)0x07); /* ปิงปอง ลูกโป้ง Naratip */
            OptionRows[ui16Code].setCharOption((int)0x08); /* ปัจจัย ปัจเจก ปัจฉิม Naratip */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* ปูชนียะ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* สเปซเทค ชับสเปซ แองเจิ้ลสเปซ*/
            OptionRows[ui16Code].setCharOption((int)0x0D); /* ปัญญา ปัญหา Naratip */
            OptionRows[ui16Code].setCharOption((int)0x0E); /* ปุฎ ปฎล นาย สมพร ปัฎฐา*/
            OptionRows[ui16Code].setCharOption((int)0x0F); /* จริยาปิฏก Naratip */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    0,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* ปฐพี ปฐม ปฐมนิเทศ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x13); /* กระษาปณ์ ปัณณะ Naratip */
            OptionRows[ui16Code].setCharOption((int)0x14); /* ปัด เปิด ปิด Naratip */
            OptionRows[ui16Code].setCharOption((int)0x15); /* สถาปัตยกรรม ปัตนี Naratip */
            OptionRows[ui16Code].setCharOption((int)0x16); /* ปัถวี ปัถพี Naratip */
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x18);
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E); /* ปุพพะ ปัพภาระ ปัพพาชนะ*/
            OptionRows[ui16Code].setCharOption((int)0x1F);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29);
            OptionRows[ui16Code].setCharOption((int)0x2A);
            OptionRows[ui16Code].setCharOption((int)0x2C); /* ปุฬวะ, นาย ปาฬ ณ ป้อมเพชร์*/
            //OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_PhoPhung - setup the map matrix for PhoPhung ผ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Weeraphat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
        /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*sarayut
		/* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   1,    0,    0,  00 */
        /* 01  1,    0,    0,    0,    1,   1,    0,    0,    0,    1,    1,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    1,    0,    0,   1,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /*Rawipas */
        private int SetMap_PhoPhung()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_PHO_PHUNG - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   1,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04); /* ผคม ผัคคุณ ผัคคุณมาส*/
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08); /* ผจญ ผจญภัย ผจง*/
            OptionRows[ui16Code].setCharOption((int)0x0A); /* รณะทีโอที (หน้าบ้าน ผช ประสิทธิ์ อ้นเต่า)*/
            OptionRows[ui16Code].setCharOption((int)0x0B); /* */
            OptionRows[ui16Code].setCharOption((int)0x0D);
            OptionRows[ui16Code].setCharOption((int)0x0F); /* โผฏฐัพพะ นางสุปราณี ผุฏฐธรรม*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    0,    1,   1,    0,    0,    0,    1,    1,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x17); /* ไผทเทพ ผทมเพลิง ผทม*/
            OptionRows[ui16Code].setCharOption((int)0x18); /* งานเครื่องเคลือบดินเผาธนนท์(นายมณฑล คงลอย)(*/
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B); /* สัมผัปบาป*/
            OptionRows[ui16Code].setCharOption((int)0x1E); /* ผาพบุญ พะงันผัพพ์*/
            OptionRows[ui16Code].setCharOption((int)0x1F); /* หมื่นบุปผาฟลอรีส*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    0,    0,   1,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /*นาง วนิดา เผ่าภคะ*/
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23); /* ผรสุ ผรณาปีติ ผรณ*/
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28); /* ผศอพาร์ทเม้นท์(ผศ จิตต  ผศ กฤษณรักษ์ ธีรรัฐ  ผศ ดร สมาน อัศวภูมิ*/
            OptionRows[ui16Code].setCharOption((int)0x29); /* โผษ ผุษ*/
            OptionRows[ui16Code].setCharOption((int)0x2A);
            //OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_FoFa - setup the map matrix for FoFa ฝ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Weeraphat on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*sarayut
		/* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    1,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /*Rawipas */

        private int SetMap_FoFa()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_FO_FA - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04); /* ี ส่วนควบคุมเงินฝาก ฝคง. (โทรสาร)*/
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08); /* ฝอจ*/
            OptionRows[ui16Code].setCharOption((int)0x0A); /* */
            OptionRows[ui16Code].setCharOption((int)0x0B); /**/
            OptionRows[ui16Code].setCharOption((int)0x0D); /**/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    0,    1,   0,    0,    0,    0,    1,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15); /**/
            OptionRows[ui16Code].setCharOption((int)0x17); /* ค้าสวัสดิการ ศฝท  อินโนเฝทเทตมานูแฟคเจอริ่ง ียน วิวัฒน์พลเมือง ศฝท.ยศ.ทร*/
            OptionRows[ui16Code].setCharOption((int)0x18); /* ชมรมไฝ่ธรรมวันพุธ*/
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A); /* อัลแฝบ(ประเทศไทย) โรงงาน บ*/
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E); /* ใต้ฝ่าพระบาท*/
            OptionRows[ui16Code].setCharOption((int)0x1F); /* */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    0,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /* */
            OptionRows[ui16Code].setCharOption((int)0x21); /* นาย กระบวน ไฝมณี ริญจักรยาน2(นายหุ่ง ฝ่ามวัน) เจริญกิจ(นายเถา ฝ่ามกวาง)*/
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23); /* */
            OptionRows[ui16Code].setCharOption((int)0x25); /**/
            OptionRows[ui16Code].setCharOption((int)0x27); /**/
            OptionRows[ui16Code].setCharOption((int)0x28); /* เฝ้าศพ*/
            OptionRows[ui16Code].setCharOption((int)0x29); /* */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* บลูมไลฝส์*/
            //OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for Pho_Phan พ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Chavanvit 2024-5-3
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ์
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   0,    1,    0,  00 */
        /* 01  0,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        private int SetMap_Pho_Phan()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_PHO_PHAN - (UInt16)0x0E00);
            /// #ของน้อง
            /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   0,    1,    0,  00 */
		    /* 01  0,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
		    /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */


            /*    00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00 0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   0,    1,    0,  00 */
            /* 00 0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   0,    1,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04);
            OptionRows[ui16Code].setCharOption((int)0x06);
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08);
            OptionRows[ui16Code].setCharOption((int)0x0A);
            OptionRows[ui16Code].setCharOption((int)0x0B);
            OptionRows[ui16Code].setCharOption((int)0x0E);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x12);
            OptionRows[ui16Code].setCharOption((int)0x13);
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x16);
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x18);
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E);
            OptionRows[ui16Code].setCharOption((int)0x1F);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29);
            OptionRows[ui16Code].setCharOption((int)0x2A);
            OptionRows[ui16Code].setCharOption((int)0x2C);
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

		/// <summary>
        /// SetMap_XX - setup the map matrix for Fo_Fan ฟ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Chavanvit on 2023-5-3
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
		/// #จารยุทธ์
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
		/* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        private int SetMap_Fo_Fan()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_FO_FAN - (UInt16)0x0E00);
            /*      00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00   0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00   0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00   -     ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /// ของน้อง
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
			/* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    0,    0,  01 */
			/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    0,    0,    1,    0,   0,    1,    0   02 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* ฟอก ฟัก กราฟฟิก */
            OptionRows[ui16Code].setCharOption((int)0x04); /* แปซิฟิค แฟคทอรี่(คำทับศัพท์ภาษาอังกฤษ) เคมแฟค */
            OptionRows[ui16Code].setCharOption((int)0x07); /* ฟัง ฟอง เฟือง */
            OptionRows[ui16Code].setCharOption((int)0x08); /* เมทัลฟอจจิ้ง */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* โกลเบิลฟีช แฟชโมเดล โปรเฟชชั่น */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* เซอร์เฟซโพรเท็ค ออฟฟิซ ฟอซลิ้งค์ */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* เฟญญ่า */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0,   01 */
            /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    0,    0,   01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ    01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x14); /* ฟาด ฟัด ฟองฟอด */
            OptionRows[ui16Code].setCharOption((int)0x15); /* ฟุต กราไฟต์ บุฟเฟต์ */
            OptionRows[ui16Code].setCharOption((int)0x17); /* ลิฟท์ เจซอฟท์ */
            OptionRows[ui16Code].setCharOption((int)0x18); /* เฟธแอนด์ ฟูธพันท์ */
            OptionRows[ui16Code].setCharOption((int)0x19); /* แฟน ฟัน ฟื้น */
            OptionRows[ui16Code].setCharOption((int)0x1A); /* แฟบ ฟิบ ฟุบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /* โปรแฟป */
            /*OptionRows[ui16Code].setCharOption((int)0x1E);*/ /* พ 0x1E ไม่มีคำที่สะกดด้วย_พ */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0    02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    0,    0,    1,    0,   0,    1,    0    02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            /*OptionRows[ui16Code].setCharOption((int)0x20);*/ /* ภ 0x20 ไม่มีคำที่สะดด้วย_ภ */
            OptionRows[ui16Code].setCharOption((int)0x21); /* เฟี้ยม โฟม แฟ้ม */
            OptionRows[ui16Code].setCharOption((int)0x22); /* ฟุ่มเฟือย เฟี้ยว กระฟาย */
            OptionRows[ui16Code].setCharOption((int)0x23); /* เฟอร์นิเจอร์ เฟิร์ส(ทับศัพท์ภาษาอังกฤษ) ฟาร์ม */
            OptionRows[ui16Code].setCharOption((int)0x25); /* โฟล์คลิฟท์ ไฟล์ แฟลต */
            OptionRows[ui16Code].setCharOption((int)0x27); /* ฟิวเจอร์ ฟาวคอน ฟิวส์ */
            OptionRows[ui16Code].setCharOption((int)0x28); /* ออฟฟิศ */
            /*OptionRows[ui16Code].setCharOption((int)0x29);*/ /* ษ 0x29 ไม่มีคำที่สะกดด้วย_ษ */
            OptionRows[ui16Code].setCharOption((int)0x2A);  /* ฟอสฟอรัส เฟส เฟิสท์เอ็นเตอร์ไพรส์*/
            /*OptionRows[ui16Code].setCharOption((int)0x2B);*/ /* ห ใช้เป็นตัวสะกดไม่ได้ */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for Pho_SamPhao ภ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Chavanvit on 2023-5-5
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ์
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
        /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */

        private int SetMap_Pho_Samphao()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_PHO_SAMPHAO - (UInt16)0x0E00);
            /// #ของน้อง
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0   02 */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* ภักดิ์ พิเภก ภิกษุ */
            OptionRows[ui16Code].setCharOption((int)0x04); /* วิภาค โภคสมบัติ ภัค */
            OptionRows[ui16Code].setCharOption((int)0x07); /* ศุภางค์ตระกูล วิภังค์  */
            OptionRows[ui16Code].setCharOption((int)0x08); /* อภิจฉา นภจร สุภัจฉวี(ชื่อคน) */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* สมโภชน์ พิภัช ภุช */
            /*OptionRows[ui16Code].setCharOption((int)0x0B);*/ /* ซ 0x0B ไม่มีคำที่สะกดด้วย_ซ */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* ภิญโญ สรภัญญะ ปริภุญช์ */
            OptionRows[ui16Code].setCharOption((int)0x0F); /* ราชภัฏ */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ    พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x13); /* โสภณ ผลิตภัณฑ์ ปฏิภาณ */
            OptionRows[ui16Code].setCharOption((int)0x14); /* ใจมิภัดดิ์ */
            OptionRows[ui16Code].setCharOption((int)0x15); /* ภัตตาคาร ภูต วิเภตก์ */
            OptionRows[ui16Code].setCharOption((int)0x17); /* วุฒิภัทร สมภาท ประเภท */
            /*OptionRows[ui16Code].setCharOption((int)0x18);*/ /* ธ 0x18 ไม่มีคำที่สะกดด้วย_ธ */
            OptionRows[ui16Code].setCharOption((int)0x19); /* โสภน ภินท์ อัพภาน */
            /*OptionRows[ui16Code].setCharOption((int)0x1A);*/ /* บ 0x1A ไม่มีคำที่สะกดด้วย_บ */
            /*OptionRows[ui16Code].setCharOption((int)0x1B);*/ /* ป 0x1B ไม่มีคำที่สะกดด้วย_ป */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* ภาพ ภพ ภัพ */
            OptionRows[ui16Code].setCharOption((int)0x1F); /* ภีฟลอรีสท์ */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x21); /* ภูมรินทร์ กรภุม จันทรภิม */
            OptionRows[ui16Code].setCharOption((int)0x22); /* ภัย ภาย พรประไภย(นามสกุล) */
            OptionRows[ui16Code].setCharOption((int)0x23); /* นภาภรณ์ สมภาร คัมภีร์ */
            OptionRows[ui16Code].setCharOption((int)0x25); /* กุมภิล แพคภัลย์ ภัลลภา(ชื่อคน) */
            OptionRows[ui16Code].setCharOption((int)0x27); /* ภาวนา วิภาวดี */
            OptionRows[ui16Code].setCharOption((int)0x28); /* ภฤศ เนตรประภิศ(นามสกุล) ศรีรัตโนภาศ */
            OptionRows[ui16Code].setCharOption((int)0x29); /* สัมภาษณ์ วิภูษณ์ โศภูษฐ์ */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* อาภาส มลภัสร์ ภิส */
            //OptionRows[ui16Code].setCharOption((int)0x2B); /* ห ใช้เป็นตัวสะกดไม่ได้ */
            OptionRows[ui16Code].setCharOption((int)0x2D);   /* ไม่ถูกนะ แต่กรณี อ ให้ถือว่าสะกดได้เอาไว้ก่อน: เกษตรอำเภอเชียงแสน อาสาสมัครสาธารณสุขอำเภอเมืองชัยภูมิ สถานีตำรวจภูธรอำเภอ นครไทย*/
            //OptionRows[ui16Code].setCharOption((int)0x2E); /* ฮ ใช้เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_Moma - setup the map matrix for MO_MA ม
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Chavanvit on 2023-5-5
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
		/// #จารยุทธ์
		/*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		/* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
		/* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */

        private int SetMap_Mo_Ma()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_MO_MA - (UInt16)0x0E00);
            /// #ของน้อง
            /* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* มาก ปาโมกข์ ยิ้มหมวก */
            OptionRows[ui16Code].setCharOption((int)0x02); /* ประมุข เมขลา  */
            OptionRows[ui16Code].setCharOption((int)0x04); /* สามัคคี สมัคร เซรามิค */
            OptionRows[ui16Code].setCharOption((int)0x06); /* เมฆ มัฆวาน โมฆะ */
            OptionRows[ui16Code].setCharOption((int)0x07); /* เมือง มงคล มั่งคั่ง */
            OptionRows[ui16Code].setCharOption((int)0x08); /* มุจลินทร์ ตระโมจ มฤจฉา */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* ไวร์เมช รีโมช คอมมิชชั่น */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* เดอะเมซซ่า คอมเมิซ แมซซ์เอส */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* มอญ ประมวญ มัญจา */
            OptionRows[ui16Code].setCharOption((int)0x0F); /* มัฏฐะ สมฏฐาน */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x13); /* ประมาณ มณฑา มุณฑกะ */
            OptionRows[ui16Code].setCharOption((int)0x14); /* มด มุด มอด */
            OptionRows[ui16Code].setCharOption((int)0x15); /* กองเมต ผูกมิตร นาคมาตร */
            OptionRows[ui16Code].setCharOption((int)0x17); /* สมุทร ปราโมทย์ สมาท(คำทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x18); /* มัธยม สุเมธ */
            OptionRows[ui16Code].setCharOption((int)0x19); /* มัน แม่นมั่น หมื่น */
            OptionRows[ui16Code].setCharOption((int)0x1A); /* มอบ กระหมิบ ละโมบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /* สมีป แม็ปอินเตอร์เทรด(คำทับศัพท์ภาษาอังกฤษ) */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* ดามพ แมพไอที */
            OptionRows[ui16Code].setCharOption((int)0x1F); /* มูฟ เคมฟลีท แมฟครีเอชั่น */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x21); /* แหม่ม ละม่อม มุม */
            OptionRows[ui16Code].setCharOption((int)0x22); /* พิมาย เมี่ยง เหมย */
            OptionRows[ui16Code].setCharOption((int)0x23); /* ภมร มาร สามารถ */
            OptionRows[ui16Code].setCharOption((int)0x25); /* มูล กมลภพ มวล */
            OptionRows[ui16Code].setCharOption((int)0x27); /* แมว มัว อมาวสี */
            OptionRows[ui16Code].setCharOption((int)0x28); /* ปรางมาศ ปรเมศวร์ มัศยา */
            OptionRows[ui16Code].setCharOption((int)0x29); /* เมษ โมษ ราชมาษ */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* นมัสการ มัสยิด */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_YoYak - setup the map matrix for Yo_Yak ย
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, natthapol vingvorn on 2024-05-03
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        ///#จารยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
        /* 01  1,    1,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        ///#Sipphapas
        /*      00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F */
        /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
        /* 01  0,    1,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */

        private int SetMap_Yo_Yak()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_YO_YAK - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* ยก แยก ยาก */
            OptionRows[ui16Code].setCharOption((int)0x04); /* พยัคฆ์ ประโยค ยุค */
            OptionRows[ui16Code].setCharOption((int)0x06); /* วงพยัฆ(นามสกุล) พยาฆร์ */
            OptionRows[ui16Code].setCharOption((int)0x07); /* เยี่ยง ย่าง แซ่ยั่ง */
            OptionRows[ui16Code].setCharOption((int)0x08); /* ขี้เกียจ ประกิตโวยาจน์ */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* อภิยุช ประโยชน์ ทายัช */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* เพี๊ยซ */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* ยวญ เหรียญ ยัญ */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    1,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    1,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            /*OptionRows[ui16Code].setCharOption((int)0x10);*/ /* ฐ 0x10 ไม่มีคำที่สะกดด้วย_ฐ */
            /*OptionRows[ui16Code].setCharOption((int)0x11);*/ /* ฑ 0x11 ไม่มีคำที่สะกดด้วย_ฑ */
            OptionRows[ui16Code].setCharOption((int)0x13); /* สายัณห์ บรรยัณ */
            OptionRows[ui16Code].setCharOption((int)0x14); /* ยอด ประหยัด ยัด */
            OptionRows[ui16Code].setCharOption((int)0x15); /* นิยต คาพยุต พยัต */
            OptionRows[ui16Code].setCharOption((int)0x17); /* ทายาท ยุทธ */
            OptionRows[ui16Code].setCharOption((int)0x18); /* คณายุธ */
            OptionRows[ui16Code].setCharOption((int)0x19); /* เยน เย็น เยิน */
            OptionRows[ui16Code].setCharOption((int)0x1A); /* แยบ ยับ เย็บ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /* ยิบโซ สุริยุปราคา  */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* พายัพ ยุพเรศ */
            OptionRows[ui16Code].setCharOption((int)0x1F); /* เพียฟสยาม ซันยิฟ(ชื่อคน) รายีฟ(ชื่อคน) */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /* ภ 0x20 ไม่มีคำที่สะกดด้วย_ภ */
            OptionRows[ui16Code].setCharOption((int)0x21); /* ยม แย้ม ยิ้ม */
            OptionRows[ui16Code].setCharOption((int)0x22); /* ย้อย ย้าย ยาย */
            OptionRows[ui16Code].setCharOption((int)0x23); /* เกียรติ ประยูร */
            OptionRows[ui16Code].setCharOption((int)0x25); /* เยล ขยล ไปยาล */
            OptionRows[ui16Code].setCharOption((int)0x27); /* ยาว */
            OptionRows[ui16Code].setCharOption((int)0x28); /* ยศ ชาเยศ */
            OptionRows[ui16Code].setCharOption((int)0x29); /* อายุษ บุญยัษเฐียร */
            OptionRows[ui16Code].setCharOption((int)0x2A); /* ยีส ปายาส มัธยัสถ์ */
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
            * Success end
            */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for Ro_Rua ร
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, natthapol vingvorn on 2024-05-04
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
        /* 01  1,    1,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    0,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
        /// #Wisanu
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    0,   0,    0,    0,    1,    0,    1,    0,    0,   0,    0,    0,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    1,    0,    0,    1,    1,    0,    0,   0,    1,    0,  01 */
        /* 02  0,    1,    1,    0,    0,   0,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0   02 */
        private int SetMap_Ro_Rua()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_RO_RUA - (UInt16)0x0E00);
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
		    /* 00  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    0,  00 */
		    /* 00  0,    1,    0,    0,    0,   0,    0,    0,    1,    0,    1,    0,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /* รก รัก ปรึกษา */
            OptionRows[ui16Code].setCharOption((int)0x02); /* เรข */
            OptionRows[ui16Code].setCharOption((int)0x04); /* แทรคเตอร์ โรค ร็อค */
            OptionRows[ui16Code].setCharOption((int)0x06); /* อรรฆ อนรรฆ */
            OptionRows[ui16Code].setCharOption((int)0x07); /* รัง แรง เร่ง */
            OptionRows[ui16Code].setCharOption((int)0x08); /* เสร็จ นิโรจน์ ตรวจ */
            OptionRows[ui16Code].setCharOption((int)0x0A); /* ราช รัชนี วิภาริช */
            OptionRows[ui16Code].setCharOption((int)0x0B); /* ครูซ เกรซ เรซซิ่งบอย */
            OptionRows[ui16Code].setCharOption((int)0x0D); /* เจริญ สำราญ เหรัญญิก */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    1,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    1,    1,   1,    1,    0,    0,    1,    1,    0,    0,   0,    1,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10); /* ประเสริฐ รัฐ เขมราฐ */
            OptionRows[ui16Code].setCharOption((int)0x11); /* ครุฑ ครุฑกระทง เล็บครุฑ */
            OptionRows[ui16Code].setCharOption((int)0x12); /* วิโรฒ พนาวรรฒน์ ศรีนครินทรวิโรฒ */
            OptionRows[ui16Code].setCharOption((int)0x13); /* กษรพรรณ การุณ */
            OptionRows[ui16Code].setCharOption((int)0x14); /* รอด รด กรวด */
            OptionRows[ui16Code].setCharOption((int)0x15); /* เลี่ยมรัตน์ สุจริต วรุตน์ */
            OptionRows[ui16Code].setCharOption((int)0x16); /* รถ สหรัถ สามารถ */
            OptionRows[ui16Code].setCharOption((int)0x17); /* ปรอท วรรทณา อภิรุทธ์ */
            OptionRows[ui16Code].setCharOption((int)0x18); /* วิวรรธน์ นิโรธ โกรธ */
            OptionRows[ui16Code].setCharOption((int)0x19); /* รน เรือน รื่น */
            OptionRows[ui16Code].setCharOption((int)0x1A); /* เรียบ ริบ ราบ */
            OptionRows[ui16Code].setCharOption((int)0x1B); /* รูป ทริป ยุโรป */
            OptionRows[ui16Code].setCharOption((int)0x1E); /* ทรัพย์ เคารพ */
            OptionRows[ui16Code].setCharOption((int)0x1F); /*คลอโรฟอร์ม กราฟ เรือฟริเกต*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    0,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  0,    1,    1,    0,    0,   0,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20); /* ปรารภ ครรภ์ กัลภารภ */
            OptionRows[ui16Code].setCharOption((int)0x21); /* ร่ม ริม เริ่ม */
            OptionRows[ui16Code].setCharOption((int)0x22); /* ร้อย รวย ราย */
            OptionRows[ui16Code].setCharOption((int)0x25); /* ปลาแมคเคอเรลในซอสมะเขือเทศ สรัลชนา เครื่องดับเพลิงอิมพีเรียล */
            OptionRows[ui16Code].setCharOption((int)0x27); /* เร็ว ริว ร้าว */
            OptionRows[ui16Code].setCharOption((int)0x28); /* เยาวเรศ รัศมี ทุเรศ */
            OptionRows[ui16Code].setCharOption((int)0x29); /* ตรุษจีน บุรุษ ผู้พิทักษ์สันติราษฏร์ */
            OptionRows[ui16Code].setCharOption((int)0x2C); /* วิรุฬณ์การไฟฟ้า เกษตรวิรุฬห์ พิรุฬห์เอ็นจิเนียริ่ง */
            //OptionRows[ui16Code].setCharOption((int)0x2D); /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
		    * Success end
		    */
            return 0;
        }
		
	    /// <summary>
        /// SetMap_XX - setup the map matrix for Lo_Ling ล
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, natthapol vingvorn on 2024-05-04
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
		/// #จารยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
		/* 01  0,    1,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
		/// #Wisanu
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		/* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
		/* 01  1,    1,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    0,  01 */
		/* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    1,    0,    1,    0,   1,    0,    0   02 */
        private int SetMap_Lo_Ling()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_LO_LING - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
		    /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
		    /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01); /*ลาก สลัก สลาก*/
            OptionRows[ui16Code].setCharOption((int)0x02); /*คำส่วนใหญ่ที่พบได้บ่อยคือคำว่า เลข*/
            OptionRows[ui16Code].setCharOption((int)0x03); /*ฃ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x04); /*คล่อง คลื่น คลาย*/
            OptionRows[ui16Code].setCharOption((int)0x05); /*สลุต ขลุต*/
            OptionRows[ui16Code].setCharOption((int)0x06); /*นาย อับดุลฆอนี เจะโซะ*/
            OptionRows[ui16Code].setCharOption((int)0x07); /*ปลง หลง กลอง*/
            OptionRows[ui16Code].setCharOption((int)0x08); /*เป็นคำที่หาได้ยาก ส่วนใหญ่เป็นคำนาม เช่น ผลจันทร์(ชื่อของผลไม้ชนิดนึ่ง) ปลาจวด(ชื่อปลาชนิดหนึ่ง)*/
            OptionRows[ui16Code].setCharOption((int)0x09); /*ฉ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x0A); /*ชล ลาช คลาช*/
            OptionRows[ui16Code].setCharOption((int)0x0B); /*คำส่วนใหญ่ที่พบได้บ่อยคือคำว่า สไลซ์*/
            OptionRows[ui16Code].setCharOption((int)0x0C); /*ฌ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x0D); /*วลัญช์ชัยออโต้กรุ๊ป ศรีพลาญชัยการไฟฟ้า กาลัญญู*/
            OptionRows[ui16Code].setCharOption((int)0x0E); /*นลาฎ*/
            OptionRows[ui16Code].setCharOption((int)0x0F); /*นลาฏ นาย พลัฏฐ์ จันทรโศภิน*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    1,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    1,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10);  /*นาย เอกชลัฐ ศิริพิชัยพรหม */
            OptionRows[ui16Code].setCharOption((int)0x11);  /*คำส่วนใหญ่ที่พบได้บ่อยคือคำว่า ลานฑ์*/
            OptionRows[ui16Code].setCharOption((int)0x12);  /*ฒ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x13);  /*ลางสังหรณ์ ลักษณะ ลักษณ์*/
            OptionRows[ui16Code].setCharOption((int)0x14);  /*ฉลาด ปลัด ปลอด*/
            OptionRows[ui16Code].setCharOption((int)0x15);  /*กัลลาต ตลาด ตลก*/
            OptionRows[ui16Code].setCharOption((int)0x16);  /*ลัดถนน ลานถนน ลายถัก*/
            OptionRows[ui16Code].setCharOption((int)0x17);  /*ทะลัก ทะเล หล่นทับ*/
            OptionRows[ui16Code].setCharOption((int)0x18);  /*ลัทธิ ลำธาร บรรลุธรรม*/
            OptionRows[ui16Code].setCharOption((int)0x19);  /*ลาน หลาน กลิ่น*/
            OptionRows[ui16Code].setCharOption((int)0x1A);  /*หลบ ลูบ หลับ*/
            OptionRows[ui16Code].setCharOption((int)0x1B);  /*ปลาย สลิป ปลูก*/
            OptionRows[ui16Code].setCharOption((int)0x1C);  /*ผล ลงผา ลานผัก*/
            OptionRows[ui16Code].setCharOption((int)0x1D);  /*ลมฝน ลุยฝน หลับฝัน*/
            OptionRows[ui16Code].setCharOption((int)0x1E);  /*ลพบุรี ลมพัด ลำพัง*/
            OptionRows[ui16Code].setCharOption((int)0x1F);  /*ลิฟท์โดยสาร แคลิฟอร์เนียม ไลฟ์คอมมิวนิเคชั่น*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    1,    0,    1,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);  /*ลาภ ประคัลภ์ โลภ*/
            OptionRows[ui16Code].setCharOption((int)0x21);  /*ลม กลม แซ่ลิ้ม*/
            OptionRows[ui16Code].setCharOption((int)0x22);  /*เถาวัลย์ เลี่ยงภัย แย้มลอย*/
            OptionRows[ui16Code].setCharOption((int)0x23);  /*ดอลลาร์ วิไลวรรณ เทอรเลอร์*/
            OptionRows[ui16Code].setCharOption((int)0x24);  /*ฤ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x25);  /*เพชรบูรณ์ การ์เด้น ฮิลล์ เซลล์ ละลอก*/
            OptionRows[ui16Code].setCharOption((int)0x26);  /*ฦ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x27);  /*แกล้วกล้า พลวง พิลาวรรณ์*/
            OptionRows[ui16Code].setCharOption((int)0x28);  /*แก้วเลิศ วิลาศ ลีลาศ*/
            OptionRows[ui16Code].setCharOption((int)0x29);  /*ศลิษฎ์ ลัษณาการ นางสาว สุนันท์ มังคลัษเฐียร*/
            OptionRows[ui16Code].setCharOption((int)0x2A);  /*พิลาส วิปลาส สังกิเลส*/
            //            OptionRows[ui16Code].setCharOption((int)0x2B);  /* wrong: เทศบาลศรีสวัสดิ์วิทยา เลิศเฟอร์นิเจอร์ เลิศเสรีอุตสาหกรรม*/
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            OptionRows[ui16Code].setCharOption((int)0x2E);  /*หลีฮงจั่น หลี่ฮง(นายจิราวุธ แซ่หั่น) กิ้มหลีฮวด*/

            /*
            * Success end
            */
        	return 0;
       	}

        /// <summary>
        /// SetMap_XX - setup the map matrix for Wo_waen ว
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya on 2024-05-10
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* sarayut */
        /* 00  1,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  00 */
        /* 01  1,    1,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0,  02 */
        private int SetMap_Wo_Waen()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_WO_WAEN - (UInt16)0x0E00);
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    1,    1,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    1,    1,  01 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);  /*วก วิก เวก*/
            OptionRows[ui16Code].setCharOption((int)0x02);  /*หัวขวาน กล่าวขวัญ ข้าวของ*/
            OptionRows[ui16Code].setCharOption((int)0x03);  /*ฃ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x04);  /*นั่งไหว้ครู ไขว่คว้า ชั่วคราว*/
            OptionRows[ui16Code].setCharOption((int)0x05);  /*ฅ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x06);  /*นาง สุภา วิฆเนศ วิฆเนศยูนิเทรด นาย พิพัฒน์ เขมาวุฆณ์*/
            OptionRows[ui16Code].setCharOption((int)0x07);  /*เวียงคำ แก้วดวงผาง คำหลวง*/
            OptionRows[ui16Code].setCharOption((int)0x08);  /*ตรวจ ตำรวจนครบาล นิทานวจนะ*/
            OptionRows[ui16Code].setCharOption((int)0x09);  /*ฉ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x0A);  /*วงศ์เวชวินิต วัชระ ประเวช*/
            OptionRows[ui16Code].setCharOption((int)0x0B);  /*ข้าวซอย โรงแรมดิเอวาซอนภูเก็ต เซอร์วิซ*/
            OptionRows[ui16Code].setCharOption((int)0x0C);  /*ฌ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x0D);  /*ขวัญใจ ครวญ ขวัญพรรษา*/
            OptionRows[ui16Code].setCharOption((int)0x0E);  /*นาย กุลวัฎ นันทนากุล เกวัฎ กฤชวัฎ*/
            OptionRows[ui16Code].setCharOption((int)0x0F);  /*ไตรวัฏ วัฏจักร วิวัฏ*/
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  1,    1,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ    พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10);  /*กาญจนวิฐเซอร์วิส นาย ศิโรเวฐน์ แก้วมั่น ศิโรเวฐน์*/
            OptionRows[ui16Code].setCharOption((int)0x11);  /*สตรีวุฑฒิศึกษา วัฑกีก่อสร้าง นาง พัชรา อมรสิริวัฑฒ์*/
            OptionRows[ui16Code].setCharOption((int)0x12);  /*วิชัยวัฒนา ธนวัฒน์ วัฒนธรรม*/
            OptionRows[ui16Code].setCharOption((int)0x13);  /*คำนวณ บริเวณ วัณณะ*/
            OptionRows[ui16Code].setCharOption((int)0x14);  /*ลวดลาย โอวาด อวดฉลาด*/
            OptionRows[ui16Code].setCharOption((int)0x15);  /*เสนาวัตร ค้าวัตถุ สารวัตร*/
            OptionRows[ui16Code].setCharOption((int)0x16);  /*ถอดเขี้ยวถอดเล็บ บัวถลา บ้านหัวถนน*/
            OptionRows[ui16Code].setCharOption((int)0x17);  /*แก้วทรัพย์ วิทยา สุวิทย์*/
            OptionRows[ui16Code].setCharOption((int)0x18);  /*อาวุธ ขีปนาวุธ ปฏิเวธ*/
            OptionRows[ui16Code].setCharOption((int)0x19);  /*เทวัน ชาระวัน ทำสวน*/
            OptionRows[ui16Code].setCharOption((int)0x1A);  /*ประจวบสุข อวบ ขวับ*/
            OptionRows[ui16Code].setCharOption((int)0x1B);  /*ทวีป วิปวาส ตัวประกอบ*/
            OptionRows[ui16Code].setCharOption((int)0x1C);  /*ผ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x1D);  /*ฝ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x1E);  /*แพรวพรรณ ไวพจน์ ผิวพรรณ*/
            OptionRows[ui16Code].setCharOption((int)0x1F);  /*ไมโครเวฟ กรีนมิวสิคเวฟ นครซีคิวเรดิโอเวฟ*/
            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0,  02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);  /*วิภนัย นาง ศิวาภรณ์ สุวรรณรัตน์ จิวาภรณ์*/
            OptionRows[ui16Code].setCharOption((int)0x21);  /*แก้วมณี วิมนต์ วิมลพรรณ*/
            OptionRows[ui16Code].setCharOption((int)0x22);  /*เวียงคำ หมื่นไวย์ ถวาย*/
            OptionRows[ui16Code].setCharOption((int)0x23);  /*แสงสุวรรณ วรรณา บวร*/
            OptionRows[ui16Code].setCharOption((int)0x24);  /*ฤ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x25);  /*เถาวัลย์ นวลนาง กังวล*/
            OptionRows[ui16Code].setCharOption((int)0x26);  /*ฦ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x27);  /*แวว แหวว วิวรรณ*/
            OptionRows[ui16Code].setCharOption((int)0x28);  /*นิเวศน์ ประเวศน์ เทเวศประกันภัย*/
            OptionRows[ui16Code].setCharOption((int)0x29);  /*วิษณุ ไวษณพ วิเทวษ*/
            OptionRows[ui16Code].setCharOption((int)0x2A);  /*แก้วสมบัติ วาสนา สวัสดิ์*/
            OptionRows[ui16Code].setCharOption((int)0x2B);  /*ห ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x2C);  /*ปลาวาฬ กังวาฬ นส สไบทิพย์ มัฆวาฬ*/
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }
        /// <summary>
        /// SetMap_XX - setup the map matrix for So_Sala ศ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, natthapol vingvorn on 2024-05-05
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
        /* 01  1,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    1,    1,    0,    0,   1,    0,    0   02 */
        /// #Wisanu
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    1,    0,    0,    1,   1,    0,    0,    1,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  1,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   1,    0,    0,  01 */
        /* 02  1,    0,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        private int SetMap_So_Sala()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_SO_SALA - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    1,   1,    0,    0,    1,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);  /*ธีรศักดิ์ พงษ์ศักดิ์ ศักรินทร์*/
            OptionRows[ui16Code].setCharOption((int)0x02);  /*คำส่วนใหญ่ที่พบได้บ่อยคือคำว่า เลิศขวัญ*/
            OptionRows[ui16Code].setCharOption((int)0x03);  /*ฃ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x04);  /*โรงพยาบาลศิครินทร์ ไอศครีมเดนมาร์ค ออฟฟิศคลับ(ไทย)*/
            OptionRows[ui16Code].setCharOption((int)0x05);  /*ฅ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x06);  /*คำส่วนใหญ่ที่พบได้บ่อยคือคำว่า สุสานสันติเวศฆ์กว๋องสิว*/
            OptionRows[ui16Code].setCharOption((int)0x07);  /*พิศวง ศฤงคารพัฒนา ศิงขร*/
            OptionRows[ui16Code].setCharOption((int)0x08);  /*มหัศจรรย์ ปีศาจ อัศจรรย์*/
            OptionRows[ui16Code].setCharOption((int)0x09);  /*ฉ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x0A);  /*นิศาชล เลิศชนะยนต์ ศศิชล*/
            OptionRows[ui16Code].setCharOption((int)0x0B);  /*คำส่วนใหญ่ที่พบได้บ่อยคือคำว่า เวช*/
            OptionRows[ui16Code].setCharOption((int)0x0C);  /*ฌ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x0D);  /*นาย กิตติพิศญ์ ดุงโคกขวด นาย ศัญไชย โชคกุลสวัสดิ์*/
            OptionRows[ui16Code].setCharOption((int)0x0E);  /*วิศิฎษ์ชัยนครนายก นาง อนงค์รัตน์ สิริวิศิฎฐกุล*/
            OptionRows[ui16Code].setCharOption((int)0x0F);  /*นาย วิศิฏร์ ดุลยพัชร์ นาย ธนาธร พิศิฏฐะศิริ*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  1,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    0,    0,   0,    0,    0,    0,    1,    0,    0,    0,   1,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ    พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10);  /*นาย พรชัย พงศ์ไพศิฐ นาย วิชัย ภาวสุทธิไพศิฐ*/
            OptionRows[ui16Code].setCharOption((int)0x11);  /*ฑ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x12);  /*ฒ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            OptionRows[ui16Code].setCharOption((int)0x13);  /*นาง จงจิตต์ ศุณเกษมสิริ นาย เลิศณรงค์ ตันกาบ นาย พศิณ แซ่โค้ว*/
            OptionRows[ui16Code].setCharOption((int)0x14);  /*ศดก ศิดล สหกรณ์ออมทรัพย์อัศศิดดีกจำกัด*/
            OptionRows[ui16Code].setCharOption((int)0x15);  /*โลหิต ฉลองพระหัตถ์ ศิลปหัตถกรรม*/
            OptionRows[ui16Code].setCharOption((int)0x16);  /*นาง มยุรี เทศถมยา นาย สุนทร เทศถนอม นาย สุรพล เทศถมยา*/
            OptionRows[ui16Code].setCharOption((int)0x17);  /*วิศุทธิ์ ศัทธนะ เลิศทรัพย์มาร์เก็ตติ้ง*/
            OptionRows[ui16Code].setCharOption((int)0x18);  /*สุริยพงศธร พงศธร ศศิธรโอสถ*/
            OptionRows[ui16Code].setCharOption((int)0x19);  /*ศูนย์กลาง ประเวศน์ โทรทัศน์*/
            OptionRows[ui16Code].setCharOption((int)0x1A);  /*ไพศุบล นวมินทราชินูทิศบดินทรเดชา จิตตมาศบริการ*/
            OptionRows[ui16Code].setCharOption((int)0x1B);  /*ไทยณรงค์พงศธรบริการ ยศธรอพาร์ทเมนท์ ศศิธรอินเตอร์เนชั่นแนล*/
            OptionRows[ui16Code].setCharOption((int)0x1C);  /*ผ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x1D);  /* รียน วิวัฒน์พลเมือง ศฝท.ยศ.ทร*/
            OptionRows[ui16Code].setCharOption((int)0x1E);  /*ทศพร ทศพล ศัพท์บัญญัติ*/
            OptionRows[ui16Code].setCharOption((int)0x1F);  /*บุญเลิศฟอร์คลิฟท์แอนด์พาร์ทเ อ็อฟฟิศฟอร์อินทีเรียแอนด์อาร*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    0,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    0,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);  /*ศุภชัย รัตนโศภณ ศุภกิจ*/
            OptionRows[ui16Code].setCharOption((int)0x21);  /*ทศม พรสมพิศมอเตอร์เซลส์ อนุบาลพิบูลเวศม์*/
            OptionRows[ui16Code].setCharOption((int)0x22);  /*อาศัยบุญ แพศย์ อาเศียร*/
            OptionRows[ui16Code].setCharOption((int)0x23);  /*ธรรมศร ศรนรินทร์ ตราช้าง 3 เศียร*/
            OptionRows[ui16Code].setCharOption((int)0x24);  /*ฤ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x25);  /*ศาลกลาง ศิลปไทย ศิลป์*/
            OptionRows[ui16Code].setCharOption((int)0x26);  /*ฦ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x27);  /*ธเนศวร พงศาวดาร พิฆเนศวร*/
            OptionRows[ui16Code].setCharOption((int)0x28);  /*นส ศศนันท์ สิรวิชญ์ นาง พนิดา อัศวศรีวรกุล นาย ณรงค์ เลิศศรีสันทัด*/
            OptionRows[ui16Code].setCharOption((int)0x29);  /*เศษสิงห์ วิเศษ เศษมนุษย์*/
            OptionRows[ui16Code].setCharOption((int)0x2A);  /*ดาราศาสตร์ บรรณารักษศาสตร์ สถาปัตยกรรมศาสตร์*/
            OptionRows[ui16Code].setCharOption((int)0x2B);  /*ห ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            OptionRows[ui16Code].setCharOption((int)0x2C);  /*ฬ ฒ ไม่ค่อยได้ใช้งานในปัจจุบัน*/
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            OptionRows[ui16Code].setCharOption((int)0x2B);  /*ฮ ไม่ใช่พยัญชนะที่ใช้ในการสะกด*/
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for So_Rusi ษ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, nattghapol vingvorn on 2024-05-05
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    1,    0,  00 */
        /* 01  0,    0,    1,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    0,    1,    0,    0,   1,    0,    0   02 */
        ///#Theelawee
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    1,    0,  00 */
        /* 01  0,    0,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    1,    1,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        private int SetMap_So_Rusi()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_SO_RUSI - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   0,    1,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    1,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04);/*พรรษาคม กรุงเทพจักษุคลีนิค รักษาความปลอดภัยนพกัญจน์*/
            OptionRows[ui16Code].setCharOption((int)0x07);/*นาย สิทธิเดช กฤษวงศ์ วิเศษวงศ์กรุ๊ป กล่องกระดาษวงศ์สว่าง*/
            OptionRows[ui16Code].setCharOption((int)0x08);/*โจษจน*/
            OptionRows[ui16Code].setCharOption((int)0x0A);/*ภิษัช วรรษชล รัตนศึกษาชนปรีดา*/
            OptionRows[ui16Code].setCharOption((int)0x0B);/* */
            OptionRows[ui16Code].setCharOption((int)0x0E);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    1,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    1,    1,    0,   1,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x12);
            OptionRows[ui16Code].setCharOption((int)0x13);
            OptionRows[ui16Code].setCharOption((int)0x14);/*ภาษาอังกฤษดวงแก้ว นาย ทรงศักดิ์ ภาษวดล*/
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x18);/*บุรุษธรรม วิษธร อาชีวศึกษาธนบุรี*/
            OptionRows[ui16Code].setCharOption((int)0x19);/*โรงงานกล่องกระดาษนครหลวง อาชีวศึกษานครศรีธรรมราช ปักษานดร*/
            OptionRows[ui16Code].setCharOption((int)0x1A);/*ไพโรจน์ศรีสะเกษบริการ อาคารบุษบง บุญรักษาบรรจุภัณฑ์*/
            OptionRows[ui16Code].setCharOption((int)0x1B);/*พฤกษาประดับ ศึกษาประชาสามัคคี อนุภาษประมวลกิจ*/
            OptionRows[ui16Code].setCharOption((int)0x1E);/*ภูษาพรรณ อุดมศึกษาพณิชยการ ที่ปรึกษาพยากรณ์ศาสตร์*/
            OptionRows[ui16Code].setCharOption((int)0x1F);/**/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    0,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);  /*พฤษภ พิมลชัยศึกษาภรณ์ ฤษภ*/
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);  /*อาชีวศึกษาลพบุรี*/
            OptionRows[ui16Code].setCharOption((int)0x27);  /*เกื้อกูลวงษ์ กล้วย พิลาวรรณ์*/
            OptionRows[ui16Code].setCharOption((int)0x28);  /*ศรีสะเกษศรีเจริญ กระดาษศรีสยาม นาย วิวัฒน์ วิเศษศรี*/
            OptionRows[ui16Code].setCharOption((int)0x2A);  /*ปักษาสวรรค์ ผู้พิพากษาสมทบ กฤษสมบูรณ์เฮ้าส์*/
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
            * Success end
            */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for So_Sua ส
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, Chavanvit on 2023-5-5
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารยุทธ์
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    1,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
        /* 01  1,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        private int SetMap_So_Sua()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_SO_SUA - (UInt16)0x0E00);
            /// #ของน้อง
            /* 00 0,    1,    1,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 01 1,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 02 1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    1,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 00  0,    1,    1,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    1,    1,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x02);
            OptionRows[ui16Code].setCharOption((int)0x04);
            OptionRows[ui16Code].setCharOption((int)0x06);
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08);
            OptionRows[ui16Code].setCharOption((int)0x0A);
            OptionRows[ui16Code].setCharOption((int)0x0B);
            OptionRows[ui16Code].setCharOption((int)0x0D);
            OptionRows[ui16Code].setCharOption((int)0x0E);
            OptionRows[ui16Code].setCharOption((int)0x0F);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  1,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    1,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10);
            OptionRows[ui16Code].setCharOption((int)0x12);
            OptionRows[ui16Code].setCharOption((int)0x13);
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x16);
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x18);
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E);
            OptionRows[ui16Code].setCharOption((int)0x1F);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    1,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29);
            OptionRows[ui16Code].setCharOption((int)0x2A);
            OptionRows[ui16Code].setCharOption((int)0x2C);
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

         /// <summary>
         /// SetMap_XX - setup the map matrix for Ho_Hip ห
         /// </summary>
         /// <returns>0 on success, otherwise -1</returns>
         /// <remarks>
         /// based on CanMix project by sarayut chaisuriya, Chavanvit on 2023-5-5
         /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
         /// </remarks>
         /// #จารยุทธ์
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
        /* 01  0,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        private int SetMap_Ho_Hip()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_HO_HIP - (UInt16)0x0E00);
            /// #ของน้อง
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   1,    0,    0,  00 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    0,  01 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 00  0,    1,    0,    0,    1,   0,    1,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   1,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04);
            OptionRows[ui16Code].setCharOption((int)0x06); /*มโหฆ*/
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08);
            OptionRows[ui16Code].setCharOption((int)0x0A);
            OptionRows[ui16Code].setCharOption((int)0x0B);/*ไหซอง*/
            OptionRows[ui16Code].setCharOption((int)0x0D);
            OptionRows[ui16Code].setCharOption((int)0x0F);  /*นายพัฒนกาญจน์ คหัฏฐา นายหะมะ หัฏฐเสรี หัฏฐะ*/


            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    1,    1,   1,    0,    1,    0,    1,    1,    1,    0,   0,    1,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ    พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x13);
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x16);/*นส วีนา โห้ถนอม นาย สนอง หัถรังษี นาง สหัถยา ลาดปาละ*/
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x18);/*หอประชุม สหประชาชาติ นาย สมชาย ลาภมหาประเสริฐ*/
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E);
            OptionRows[ui16Code].setCharOption((int)0x1F);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29);
            OptionRows[ui16Code].setCharOption((int)0x2A);
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */

            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for Lo_Chula ฬ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat on 2024-05-04
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    1,    0,   0,    0,    1,    0,    0,    1,    0,    0,   0,    0,    0   02 */

        /// #theelawee
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
        /// 
        /// 
        private int SetMap_Lo_Chula()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_LO_CHULA - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 00  0,    0,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x07); /*วิฬังค์ นาย วีรเกียรติ โชติจุฬางกูร นาย สมชาย โชติจุฬางกูร*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ  01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  0,    0,    0,    1,    0,   0,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    0,    0,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x23); /**/
            OptionRows[ui16Code].setCharOption((int)0x27); /*กเฬวราก นส จุฬวตี วิชัยดิษฐ นาย ภานุ กาฬวงศ์*/
            OptionRows[ui16Code].setCharOption((int)0x2A); /*โสฬส อัฐฬส โสฬสสหกิจ*/
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for O_Ang อ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat on 2024-05-04
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        /// #theelawee
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   1,    0,    0,  00 */
        /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
        private int SetMap_O_Ang()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_O_ANG - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    1,    0,   1,    0,    1,  00 */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    1,    0,    1,    0,    0,   1,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ   00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04);
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x08);
            OptionRows[ui16Code].setCharOption((int)0x0A);
            OptionRows[ui16Code].setCharOption((int)0x0B); /*คอซอง ลำพูนไอซ์ อัซซูร์โร*/
            OptionRows[ui16Code].setCharOption((int)0x0D);
            OptionRows[ui16Code].setCharOption((int)0x0F); /*อัฏฐะ อัฏนา อัฏฐังสะ*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 01  1,    0,    0,    1,    1,   1,    1,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  1,    0,    0,    1,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x10);
            OptionRows[ui16Code].setCharOption((int)0x13);
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x16);
            OptionRows[ui16Code].setCharOption((int)0x17);
            OptionRows[ui16Code].setCharOption((int)0x18);
            OptionRows[ui16Code].setCharOption((int)0x19);
            OptionRows[ui16Code].setCharOption((int)0x1A);
            OptionRows[ui16Code].setCharOption((int)0x1B);
            OptionRows[ui16Code].setCharOption((int)0x1E);
            OptionRows[ui16Code].setCharOption((int)0x1F);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F     */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  1,    1,    1,    1,    0,   1,    0,    1,    1,    1,    1,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -   02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x20);
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);
            OptionRows[ui16Code].setCharOption((int)0x25);
            OptionRows[ui16Code].setCharOption((int)0x27);
            OptionRows[ui16Code].setCharOption((int)0x28);
            OptionRows[ui16Code].setCharOption((int)0x29);
            OptionRows[ui16Code].setCharOption((int)0x2A);
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }

        /// <summary>
        /// SetMap_XX - setup the map matrix for Ho_Nokhuk ฮ
        /// </summary>
        /// <returns>0 on success, otherwise -1</returns>
        /// <remarks>
        /// based on CanMix project by sarayut chaisuriya, poonpipat on 2024-05-04
        /// Maping values for KO_KAI, 01 is KOKAI, 02 is KHO_KAI,...
        /// </remarks>
        /// #จารย์ยุทธ
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    0,    1,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
        /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0   02 */
        /// #theelawee
        /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
        /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
        /* 01  0,    0,    0,    0,    1,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
        /* 02  0,    1,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0   02 */
        private int SetMap_Ho_Nokhuk()
        {
            UInt16 ui16Code = (UInt16)((UInt16)ThaiClass.THAI_CHARACTER_HO_NOKHUK - (UInt16)0x0E00);

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 00  0,    1,    0,    0,    1,   0,    0,    1,    0,    0,    0,    1,    0,   0,    0,    0,  00 */
            /* 00  0,    1,    0,    0,    0,   0,    0,    1,    0,    0,    0,    0,    0,   0,    0,    0,  00 */
            /* 00 -      ก     ข     ฃ     ค    ฅ     ฆ     ง     จ     ฉ     ช     ซ     ฌ   ญ     ฎ     ฏ    00 */
            /* ฃ 0x03 not use character */
            /* ฅ 0x05 not use character */
            /* ฉ 0x09 not spelling consonant */
            /* ฌ 0x0C not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x01);
            OptionRows[ui16Code].setCharOption((int)0x04); /*มะฮอกกานี ฮอกกี้ ฮึกเหิม*/
            OptionRows[ui16Code].setCharOption((int)0x07);
            OptionRows[ui16Code].setCharOption((int)0x0B); /*พีเคเคเฮาซ์ ฮอซลิงค์เมดิคัล นาง ฮุซนา หมัดอะดั้ม*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 01  0,    0,    0,    0,    1,   1,    0,    1,    1,    1,    1,    1,    0,   0,    1,    1,  01 */
            /* 01  0,    0,    0,    0,    1,   1,    0,    0,    0,    0,    0,    0,    0,   0,    0,    0,  01 */
            /* 01  ฐ     ฑ     ฒ    ณ     ด    ต     ถ     ท     ธ     น     บ     ป     ผ    ฝ     พ     ฟ   01 */
            /* ผ 0x0C not spelling consonant */
            /* ฝ 0x0D not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x14);
            OptionRows[ui16Code].setCharOption((int)0x15);
            OptionRows[ui16Code].setCharOption((int)0x17); /*87 รถตู้ไดฮัทสุ เครื่อง 1,000 cc. สตอรองส์กรุ๊ป(พิซซ่าฮัท) สตอรองส์กรุ๊ป(พิซซ่าฮัทสาขาสยามสแควร์)*/
            OptionRows[ui16Code].setCharOption((int)0x18); /**/
            OptionRows[ui16Code].setCharOption((int)0x19); /**/
            OptionRows[ui16Code].setCharOption((int)0x1A); /**/
            OptionRows[ui16Code].setCharOption((int)0x1B); /**/
            OptionRows[ui16Code].setCharOption((int)0x1E); /*ฮ็อพแมนดีไซน์ นาง ฮัพเซาะห์ มะสาและ โฮพมานน์*/
            OptionRows[ui16Code].setCharOption((int)0x1F); /*เบคฮอฟฟ์ แฮฟเนียม โรงแรมเฮฟเว่น*/

            /*     00    01    02    03    04   05    06    07    08    09    0A    0B    0C   0D    0E    0F      */
            /* 02  0,    1,    1,    1,    0,   1,    0,    1,    0,    0,    1,    0,    0,   1,    0,    0   02 */
            /* 02  0,    1,    1,    0,    0,   0,    0,    0,    0,    0,    0,    0,    0,   1,    0,    0   02 */
            /* 02  ภ     ม     ย     ร     ฤ    ล     ฦ     ว     ศ     ษ     ส     ห     ฬ    อ     ฮ     -    02 */
            /* ฤ 0x04 not spelling consonant */
            /* ฦ 0x06 not spelling consonant */
            /* ห 0x0B not spelling consonant */
            /* ฮ 0x0E not spelling consonant */
            OptionRows[ui16Code].setCharOption((int)0x21);
            OptionRows[ui16Code].setCharOption((int)0x22);
            OptionRows[ui16Code].setCharOption((int)0x23);  /*555ฮาร์ดแวร์ เมกะเฮิรตซ์ โกลีสไฮร์*/
            OptionRows[ui16Code].setCharOption((int)0x25);  /*เครื่องมือวัดแอลกอฮอล์  เพชรบูรณ์ การ์เด้น ฮิลล์ 4เจโฮลดิ้ง*/
            OptionRows[ui16Code].setCharOption((int)0x27);  /**/
            OptionRows[ui16Code].setCharOption((int)0x2A);  /*หมากฮอส ฮิสทีเรีย 238เกสท์เฮ้าส์*/
            //OptionRows[ui16Code].setCharOption((int)0x2D);  /* อ เป็นพยัญชนะที่เป็นตัวสะกดไม่ได้ */
            /*
             * Success end
             */
            return 0;
        }
		public bool evaluate(char c1, char c2)
		{
			if (	( c1<ThaiClass.THAI_CHARACTER_KO_KAI )
				&&	( c1>ThaiClass.THAI_CHARACTER_HO_NOKHUK )
				)	/* out of thai consonant range */
				return false;

			UInt16 ui16Map=(UInt16 )c1;
			ui16Map = (UInt16 )(ui16Map - (UInt16)0x0E00) ;
			if ( OptionRows[ui16Map].getCharOption(c2) )
				return true;
			return false;
		}
	}
}
