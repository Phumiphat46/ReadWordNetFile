using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WordNetProgram
{
    public class WordNetFrame
    {
        public string FrameNumber { get; set; }   // 1–35, the WordNet sentence frame
        public string WordNumber { get; set; }    // hex; 00 means every word in the synset
    }
}
