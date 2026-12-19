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
	public class NLPSegmentationToken
	{
		private string strPhase="";
		private string strBreakDescription="";
		private string strBreakCode="";
		private int iCounter=0;		/* num token with same strPhase value,*/
		private int iPosition=0;	/* position in input string */
		private ushort usHash=0;
		private int iUserPurpose=0;
		private const ushort CRC_INITIAL=(ushort )0x2A9B;
		/// <summary>
		///  basic constructor
		/// </summary>
		/// <param name="strNewPhase"></param>
		/// <param name="strNewDescription"></param>
		/// <param name="iCounter">initial value, should be 0 or 1</param>
		public NLPSegmentationToken
					(	string strNewPhase, 
						string strNewBreakDescription,
						string strNewCode,
						int iNewPosition,
						int iNewCounter
					)
		{
			setPhase(strNewPhase);
			setBreakDescription(strNewBreakDescription);
			setCounter(iNewCounter);
			setBreakCode(strNewCode);
			setPosition(iNewPosition);
		}
		/// <summary>
		/// Calculate hash using CRC style
		/// </summary>
		/// <param name="strSource"></param>
		/// <returns>upon successful calculate, the positive short int whil be returned, otherwise 0</returns>
		private static ushort ComputeHash(string strSource)
		{
			ushort usCalHash=CRC_INITIAL;		/* initiial value, should not zero */
			foreach (char cCurr in strSource )
			{
				usCalHash = (ushort)((ushort )(usCalHash << 1) | (ushort )((usCalHash >> 15) & 0x01));	/* Rotate right 1 bit */
				usCalHash = (ushort )(usCalHash ^ (ushort )cCurr);
			}
			return usCalHash;
		}
		public int getUserPurpose()
		{
			return iUserPurpose;
		}
		public string getPhase()
		{
			return strPhase;
		}
		public string getBreakDescription()
		{
			return strBreakDescription;
		}
		public int getCouter()
		{
			return iCounter;
		}
		public string getBreakCode()
		{
			return strBreakCode;
		}
		public int getPosition()
		{
			return iPosition;
		}
		public int setUserPurpose(int iNewUserPurpose)
		{
			iUserPurpose = iNewUserPurpose;
			return 0;
		}
		public int setPosition(int iNewPosition)
		{
			iPosition = iNewPosition;
			return 0;
		}
		public int setBreakCode(string strNewCode)
		{
			if ( strNewCode==null )
				throw new ArgumentException("not allow null code");
			strBreakCode = strNewCode;
			return 0;
		}
		public int setPhase(string strNewPhase)
		{
			if ( string.IsNullOrEmpty(strNewPhase) )
				throw new ArgumentException("not allow empty or null phase");
			strPhase = strNewPhase;
			usHash = ComputeHash(strNewPhase);
			return 0;
		}
		public int setBreakDescription(string strNewBreakDescription)
		{
			if ( strNewBreakDescription==null )
				throw new ArgumentException("not allow null BreakDestription");
			strBreakDescription = strNewBreakDescription;
			return 0;
		}
		public int setCounter(int iNewCounter)
		{
			if ( iNewCounter < 0 )
				throw new ArgumentException("not allow negative counter");
			iCounter = iNewCounter;
			return 0;
		}
		public int incrementCounter()
		{
			iCounter++;
			return 0;
		}
		/// <summary>
		/// get ushort Hash of this token
		/// </summary>
		/// <returns>always return usHash</returns>
		public ushort getHash()
		{
			return usHash;
		}
		public static int Compare(NLPSegmentationToken tokFirst, NLPSegmentationToken tokSecond)
		{
			if ( tokFirst.usHash < tokSecond.usHash )
				return -1;
			else if ( tokFirst.usHash > tokSecond.usHash )
				return +1;
			return string.Compare(tokFirst.strPhase, tokSecond.strPhase);
		}

	}
}
