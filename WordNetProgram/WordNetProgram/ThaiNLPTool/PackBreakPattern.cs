using System;
using System.Collections.Generic;
using System.Globalization;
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
/// 1 2024-05-01 Sarayut Chaisuriya Create on c#
/// </remarks>
/// 

namespace ThaiNLPTool
{
	class PackBreakPattern
	{
		public ushort usCount=0;	/* current num entries */
		private BreakPattern[] bpData_arr;
		/// <summary>
		/// PackBreakPattern - constructor, all member are nil
		/// </summary>
		/// <param name="ui16Alloc"></param>
		public PackBreakPattern(UInt16 ui16Alloc)
		{
			bpData_arr = new BreakPattern[ui16Alloc];
			UInt16 ui16Idx;
			for ( ui16Idx=0; ui16Idx<ui16Alloc; ui16Idx++ )
				bpData_arr[ui16Idx] = null;
		}
		public int addMember(BreakPattern bpToBeAdded)
		{
			try 
			{
				if ( isFull() )
					Console.WriteLine("BreakPattern::addMember() - The Pack is Fulled");
				bpData_arr[usCount] = bpToBeAdded;
				usCount++;
			}
			catch (Exception)
			{
				return -1;
			}
			return 0;
		}
		public BreakPattern getMember(ushort usMemberID)
		{
			try 
			{
				if ( usMemberID >= usCount)
				{
					Console.WriteLine("PackBreakPattern::getMember() - usMemberID out of range");
					return (BreakPattern )null;
				}
				return bpData_arr[usMemberID];
			}
			catch (ArgumentException)
			{
				return (BreakPattern )null;
			}
		}
		public ushort getAllocateSize()
		{
			return (ushort )bpData_arr.Length;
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
			ushort usSearchHash = BreakPattern.ComputeHash(strPhase);
			ushort usIdx;
			BreakPattern bp;
			for ( usIdx=0; usIdx<usCount; usIdx++ )
			{
				bp = bpData_arr[usIdx];
				if ( bp == null )
					break;
				if ( bp.usHash == usSearchHash )
				{
					if ( string.Compare(bp.strFullPattern, strPhase, true, new CultureInfo("th-TH")) == 0 )
						return bp;	/* found - return */
					/* else continue */
				}
			}
			/* not found */
			return (BreakPattern )null;
		}
		/// <summary>
		/// SearchSequential - also return found result index
		/// </summary>
		/// <param name="strPhase"></param>
		/// <param name="usFoundOffset"></param>
		/// <returns>success: not null BreakPattern object and usFoundOffset will be set, otherwise null </returns>
		public BreakPattern SearchSequential(string strPhase, ref ushort usFoundOffset)
		{
			ushort usSearchHash = BreakPattern.ComputeHash(strPhase);
			ushort usIdx;
			BreakPattern bp;
			usFoundOffset = 0;
			for ( usIdx=0; usIdx<usCount; usIdx++ )
			{
				bp = bpData_arr[usIdx];
				if ( bp == null )
					break;
				if ( bp.usHash == usSearchHash )
				{
					if ( string.Compare(bp.strFullPattern, strPhase, true, new CultureInfo("th-TH")) == 0 )
					{
						usFoundOffset = usIdx;
						return bp;	/* found - return */
					}
					/* else continue */
				}
			}
			/* not found */
			return (BreakPattern )null;
		}
		public bool isEmpty()
		{
			if ( usCount == 0 )
				return true;
			return false;
		}
		public bool isFull()
		{
			if ( usCount >= bpData_arr.Length )
				return true;
			return false;
		}
		public void Clear()
		{
			if ( this == null )
				return;
			if ( bpData_arr == null )
				return;
			if ( bpData_arr.Length <= 0 )
				return;
			foreach ( BreakPattern bp in bpData_arr )
			{
				if ( bp != null )
					bp.Clear();
			}
			Array.Clear(bpData_arr, 0, bpData_arr.Length);
			usCount = 0;
		}
	}
}
