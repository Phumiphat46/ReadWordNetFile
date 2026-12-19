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
/// 1 2025-05-24 Sarayut Chaisuriya Create on c#
/// </remarks>
/// 
namespace ThaiNLPTool
{
	class ListTools
	{
		public static int Compare
							(	ref List<NLPSegmentationToken> lstA, 
								int iBegA, 
								ref List<NLPSegmentationToken> lstB, 
								int iBegB, 
								int iCompareLen
							)
		{	/*** nil ***
		 	 */
			if ( lstA==null )
			{
				if ( lstB==null )
					return 0;
				else
					return -1;
			}
			else if ( lstB == null )
			{	/* lstA not null */
				return +1;
			}
			/*** lst A and lstB is not nil ***
			 */
			if ( lstA.Count < (iBegA+1) )
			{
				if ( lstB.Count < (iBegB+1) )
					return 0;
				else
					return -1;
			}
			else if ( lstB.Count < (iBegB+1) )
			{
				return +1;
			}
			/*** lstA and lstB is not nil and not empty ***
			 * lstA.Count-iBegA is len of sting A to be process
			 * lstB.Count-iBegB is len of sting B to be process
			 * iLoopCount := min (lstA.Count-iBegA, lstB.Count-iBegB)
			 */
			int iLoopCount = lstA.Count-iBegA;
			if ( iLoopCount > (lstB.Count-iBegB) )
				iLoopCount = (lstB.Count-iBegB);
			/*** foreach char in iLoopCount ***
			 */
			int i;
			for ( i=0; i<iLoopCount; i++ )
			{
				int iCompareResult=NLPSegmentationToken.Compare(lstA[iBegA+i], lstB[iBegB+i]);
				if ( iCompareResult != 0 )
					return iCompareResult;
				if ( i >= iCompareLen )
/*			v<--*/	break;
			}
			if ( i >= iCompareLen )
				return 0;
			if ( iBegA + iLoopCount == lstA.Count )
			{	/* at end of lstA */
				if ( iBegB + iLoopCount == lstB.Count )
				{	/* at end of lstB */
					return 0;
				}
				else
				{	/* at end of lstA but not end of lstB */
					return -1;
				}
			}
			else if ( iBegB + iLoopCount == lstB.Count )
			{	/* at end of lst B, but not end of lstA */
				return +1;
			}
			else
			{	/* not reach here */
				return 0;
			}
		}
		/// <summary>
		/// The "indexOf" tyle string function, but use with List of syllable phase in List
		/// </summary>
		/// <param name="lstTokenSource"></param>
		/// <param name="lstTokenKey"></param>
		/// <param name="iStartPosition">zero based index of the syllable to start search</param>
		/// <returns>zero-based index, the found position int lstTokenSource, -1 if not found</returns>
		public static int IndexOfListToken
						(	ref List<NLPSegmentationToken> lstTokenSource, 
							ref List<NLPSegmentationToken> lstTokenKey,
							int iStartPosition
						)
		{
			/*
			 * Validation
			 */
			if (	( lstTokenSource==null )
				||	( lstTokenKey==null )
				)
				return -1;	/* not found */
			/*
			 loop find each corrent of 1st syllable from lstTokenKey in lstTokenSource
			 */
			NLPSegmentationToken tokFirst = lstTokenKey[0];
			;
			/*** sequential search ***/
			for ( int iTokIdx=iStartPosition; iTokIdx<lstTokenSource.Count; iTokIdx++ )
			{
				NLPSegmentationToken tokCurr=lstTokenSource[iTokIdx];
				if ( tokFirst.getPhase().Equals(tokCurr.getPhase()) )
				{	/* match */
					bool bFound=true;
					for ( int iKeyIdx=1; iKeyIdx<lstTokenKey.Count; iKeyIdx++ )
					{
						if ( ! lstTokenSource[iTokIdx+iKeyIdx].getPhase().Equals(lstTokenKey[iKeyIdx].getPhase()) )
						{
							bFound = false;
/*					v<--*/	break;
						}
					}
					if ( ! bFound )
/*			v<-------*/	break;
					/* reach here when found */
					return iTokIdx;
				}
			}
			return -1;	/* not found */
		}
	}
}
