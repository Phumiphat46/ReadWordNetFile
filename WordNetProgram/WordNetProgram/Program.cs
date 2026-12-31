using WordNetProgram.Test_Nested_Drop_Down;
using WordNetProgram.Test_Arrow_Button_30_Nov_26;
using WordNetProgram.Test_Manual_Analyzer;
namespace WordNetProgram
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Application.Run(new ModernAddThai());
            Application.Run(new ModernSearchData());
            Application.Run(new Convert_Data_To_JSON_Modern());
            //Application.Run(new Add_Thai_To_WordNet_Modern()); // unused
            Application.Run(new ModernAddThai ()); // first modern add thai
            
            Application.Run(new ModernMainMenu());
            Application.Run(new MainMenu());
            //Application.Run(new Sentence_Analyzer_Menu());
            //Application.Run(new Test_Manual_Analyzer_71226());

            // Graph Watcher program
            Application.Run(new Graph_Watcher_Menu());
            Application.Run(new modified_111126_Parent_Child_Of_Noun());
            Application.Run(new modified_141126_Part_Holonym_Part_Meronym_of_Noun());
            Application.Run(new modified_131126_Parent_Child_Of_Verb());
            Application.Run(new Cause_Effect_Of_Verb());

            //Application.Run(new IsA_Verb_Analyzer());
            //Application.Run(new Cause_Analyzer());
            //Application.Run(new PartOf_Analyzer_131226());
            Application.Run(new modified_141126_Part_Holonym_Part_Meronym_of_Noun());
            Application.Run(new _141126_Part_Holonym_Part_Meronym_of_Noun());
            Application.Run(new Test_Manual_Analyzer_71226());
            //Application.Run(new _71226_Manual_Analyze_Thai_Sentence());
            //Application.Run(new modified_011226_Parent_Child_Of_Noun());
            Application.Run(new Test_Arrow_Button());
            //Application.Run (new Nested_Drop_Down());
            Application.Run(new modified_111126_Parent_Child_Of_Noun());
            Application.Run(new MainMenu());
        }
    }
}