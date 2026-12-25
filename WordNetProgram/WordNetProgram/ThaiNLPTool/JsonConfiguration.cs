using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace ThaiNLPTool
{
    [SupportedOSPlatform("windows")]
	/// <summary>
	/// Configuration class for managing JSON-based application settings.
	/// the required pair are: system, version, type, date, InstallationFolder
	/// others are optional
	/// - The system name must be matched with the strGivenAppName(given application name) 
	///			which is part of calling parameter of constructor
	///	- The version is set to "1.0" by default.
	///	- The type is set to the strExpectType(given type) must be "Json Configuration".
	///	- The date is set to the current date and time in ISO 8601 format.
	///	- The InstallationFolder is set to the directory of the executable.
	/// </summary>
	/// <example><code>
	/// {
	//	"system":"ThaiNLPTool",
	//	"version":"1.0",
	//	"type":"Json Configuration",
	//	"date":"2025-05-30T21:27:36.4521005+07:00",
	//	"InstallationFolder":"D:\\YutData\\DistributedHome\\cdti\\ThaiNLPToolR2\\ThaiNLPToolR2",
	//	"HomePath": "D:\\YutData\\Dropbox\\ThaiEngine\\home\\NLPTools\\version1\\ongoing\\v100",
	//	"DefaultBreakPatternFile": " 0010.Th.Helper.v100.json",
	//	"BreakPatternSubfolder": "bruleDB",
	//	"PhasesSubfolder": "corpus.phases.json",
	//	"ClassificationSubfolder": "Classification.Corpus.json",
	//	}
	/// </code></example>
	public class JsonConfiguration
	{
		private string strSystemName;
		private string strAppType;
		private string strInstallationDirectory;
		private string strConfigurationPath;
		private List<(string strKey, string strValue)> lstConfigurationCollection = new List<(string, string)>();
		/// <summary>
		/// Initializes a new instance of the <see cref="JsonConfiguration"/> class, setting up the configuration file path
		/// and default values.
		/// </summary>
		/// <remarks>This constructor initializes the configuration file path based on the application's installation
		/// directory. If the configuration file does not exist, default values are added to the configuration collection. The
		/// installation directory is determined by traversing the parent directories of the application's
		/// executable.</remarks>
		/// <param name="strGivenAppName">The name of the application. Cannot be null, empty, or consist only of whitespace.</param>
		/// <param name="strFileName">The name of the configuration file. Cannot be null, empty, or consist only of whitespace.</param>
		/// <param name="strExpectSystemName">The expected system name. Cannot be null, empty, or consist only of whitespace.</param>
		/// <param name="strExpectType">The expected type of the configuration file.</param>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="strFileName"/>, <paramref name="strGivenAppName"/>, or <paramref
		/// name="strExpectSystemName"/> is null, empty, or consists only of whitespace. Thrown if the installation directory
		/// or executable directory cannot be determined.</exception>
		/// <exception cref="FileNotFoundException">Thrown if the configuration file exists but cannot be read successfully.</exception>
		public JsonConfiguration
						(	string strGivenAppName, 
							string strFileName,
							string strExpectSystemName,
							string strExpectType
						)
		{
			if ( string.IsNullOrWhiteSpace(strFileName) )
				throw new ArgumentNullException(nameof(strFileName),"strFileName cannot be null or empty or only Whitespace");
			if ( string.IsNullOrWhiteSpace(strGivenAppName) )
				throw new ArgumentNullException(nameof(strGivenAppName), "GivenAppName cannot be null or empty or only Whitespace");
			if ( string.IsNullOrWhiteSpace(strExpectSystemName) )
				throw new ArgumentNullException(nameof(strExpectSystemName),"strExpectName cannot be null or empty or only Whitespace");
			strSystemName = strExpectSystemName;
			strAppType = strExpectType;
			// .net9, the installation director will be 
			//  \folder\bin\Debug\net9-window10.xx.xx\xxx.exe
			//
			string strExePath = Assembly.GetExecutingAssembly().Location;
			string strExeDirectory = Path.GetDirectoryName(strExePath);
			if ( string.IsNullOrEmpty(strExeDirectory) )
				throw new ArgumentNullException("installation folder","Installation folder cannot be null, something wrong?");
			DirectoryInfo directoryInfo = new DirectoryInfo(strExeDirectory);
			if ( directoryInfo == null )
				throw new ArgumentNullException("ExeDirector","ExeDirectory cannot be null, something wrong?");
			strInstallationDirectory = directoryInfo.Parent?.Parent?.Parent?.FullName;
			if ( string.IsNullOrEmpty(strInstallationDirectory) )
				throw new ArgumentNullException(nameof(strInstallationDirectory), "installation directory cannot be null, something wrong?");
			strConfigurationPath = Path.Combine(strInstallationDirectory, strFileName);
			strSystemName = strGivenAppName;
			// ensure the directory exists
			if ( File.Exists(strConfigurationPath) )
			{
				if ( ! ReadFile(strSystemName) )
					throw new FileNotFoundException("Read setting.json failed, something wrong?", strConfigurationPath);
			}
			else
			{
				// add 1st member using AppName
				lstConfigurationCollection.Add(("system", strSystemName));
				// add 2nd member using AppName
				lstConfigurationCollection.Add(("version", "1.0"));
				// add 3rd member using type = "configuration file"
				lstConfigurationCollection.Add(("type", strAppType));
				// add 4th member using datetime now - ISO 8601 Compliance
				DateTime dtNow = DateTime.Now;
				lstConfigurationCollection.Add(("date", dtNow.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffffffzzz", CultureInfo.InvariantCulture)));
				// add 5th member using InstallationFolder
				lstConfigurationCollection.Add(("InstallationFolder", strInstallationDirectory));
			}
		}
		public string GetInstallationDirectory()
		{
			if ( string.IsNullOrWhiteSpace(strInstallationDirectory) )
				throw new ArgumentNullException(nameof(strInstallationDirectory), "strInstallationDirectory cannot be null or empty or only Whitespace");
			return strInstallationDirectory;
		}
		public List<(string strKey, string strValue)> GetConfigurations()
		{
			return lstConfigurationCollection;
		}
		public bool Add((string strName, string strValue) vtNewParameter)
		{
			if ( string.IsNullOrWhiteSpace(vtNewParameter.strName))
				throw new ArgumentNullException(nameof(vtNewParameter.strName), "strName cannot be null or empty or only Whitespace");
			if ( string.IsNullOrWhiteSpace(vtNewParameter.strValue))
				throw new ArgumentNullException(nameof(vtNewParameter.strValue), "strValue cannot be null or empty or only Whitespace");
			lstConfigurationCollection.Add(vtNewParameter);

			return true;
		}
		public bool Set(string strSetKey, string strNewValue) 
		{
			for ( int i=0; i<lstConfigurationCollection.Count; i++ )
			{
				if ( lstConfigurationCollection[i].strKey == strSetKey )
				{
					lstConfigurationCollection[i] = ( strSetKey, strNewValue);
					return true;
				}
			}
			return false;
		}
		public string GetConfigurationPath()
		{
			return strConfigurationPath;
		}
		public string GetAppType()
		{
			return strAppType;
		}
		public string Get(string strGetKey)
		{
			if ( string.IsNullOrWhiteSpace(strGetKey) )
				return null;
			var param = lstConfigurationCollection.FirstOrDefault(p => p.strKey == strGetKey);
			return param.strValue;
		}
		public bool WriteFile()
		{
			if ( string.IsNullOrWhiteSpace(strConfigurationPath) )
				throw new ArgumentNullException(nameof(strConfigurationPath),"strConfigurationPath cannot be null or empty or only Whitespace");
			using (	StreamWriter swConfigFile = new StreamWriter(	strConfigurationPath, 
																	false /*false = overwrite*/, 
																	new UTF8Encoding(true)	/* true= ensures UTF-8 with BOM. */
																)
				  )
			{
				string strLine;
				strLine = JsonWriter.strLeftCurlyBrace;
				swConfigFile.WriteLine(strLine);
				for ( int i=0; i<lstConfigurationCollection.Count; i++ )
				{
					string strJsonValue = JsonConvert.SerializeObject(lstConfigurationCollection[i].strValue, Formatting.Indented);
					strJsonValue = strJsonValue.Trim('"');
					if ( i+1 ==lstConfigurationCollection.Count )
						strLine	= JsonWriter.pairString(lstConfigurationCollection[i].strKey, strJsonValue);
					else
						strLine	= JsonWriter.pairString(lstConfigurationCollection[i].strKey, strJsonValue)
								+ JsonWriter.strComma;
					swConfigFile.WriteLine(strLine);
				}
				strLine = JsonWriter.strRightCurlyBrace;
				swConfigFile.WriteLine(strLine);
				swConfigFile.Close();
			}
			return true;
		}
		public bool ReadFile(string strSystemName)
		{
			JsonTextReader jreader = null;
			if ( string.IsNullOrWhiteSpace(strConfigurationPath) )
				throw new ArgumentNullException(nameof(strConfigurationPath),"strConfigurationPath cannot be null or empty or only Whitespace");
			try
			{
				// Check if the file exists
				if ( !File.Exists(strConfigurationPath))
				{
					return true; // Exit the program gracefully
				}
				/*
				 Read thru file header
				 */
				jreader = new JsonTextReader(new StreamReader(strConfigurationPath));
				/*
				 Basic flow
				    get start token {
				 */
				if ( JsonParser.GetObject(ref jreader, JsonToken.StartObject) != 0 )
					throw new ArgumentException("file corrupt, Expect start obejct");
				/* 
				 "system" : {strSystemName}
				 */
				string strResultValue="";
				if ( ! JsonParser.GetPairString(ref jreader, "system", ref strResultValue) )
					throw new ArgumentException("expect property name 'system'");
				if ( ! string.Equals(strResultValue, strSystemName) )
					throw new ArgumentException("invalid System Name in configuration file, here we expect {0}", strSystemName);

				//Console.WriteLine("Found: \"system\":\"{0}\"", strResult);
				lstConfigurationCollection.Add(("system", strSystemName));
				/* 
				 "version" : "1.0"
				 */
				if ( ! JsonParser.GetPairString(ref jreader, "version", ref strResultValue) )
					throw new ArgumentException("expect property name 'version'");
				//Console.WriteLine("Found: \"version=\":\"{0}\"", strResult);
				lstConfigurationCollection.Add(("version", strResultValue));
				/* 
				"type" : {strType}
				 */
				if ( ! JsonParser.GetPairString(ref jreader, "type", ref strResultValue) )
					throw new ArgumentException("expect property name 'type'");
				if ( ! string.Equals(strResultValue, strAppType) )
					throw new ArgumentException("invalid file Type in configuration file, here we expect {0}", strAppType);
				//Console.WriteLine("Found: \"type=\":\"{0}\"", strResult);
				lstConfigurationCollection.Add(("type", strResultValue));
				/* 
				 * "date" : "2024-05-11T06:21:26.8231520+07:00"
				 */
				DateTime dtDate=DateTime.MinValue;
				if ( ! JsonParser.GetPairDateTime(ref jreader, "date", ref dtDate) )
					throw new ArgumentException("expect property name 'date'");
				//Console.WriteLine("Found: \"date=\":\"{0}\"", dtDate.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffffffzzz", CultureInfo.InvariantCulture));
				lstConfigurationCollection.Add(("date", dtDate.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffffffzzz", CultureInfo.InvariantCulture)));
				/* 
				 "InstallationFolder" : "d:\..."
				 */
				if ( ! JsonParser.GetPairString(ref jreader, "InstallationFolder", ref strResultValue) )
					throw new ArgumentException("expect property name 'InstallationFolder'");
				//Console.WriteLine("Found: \"type=\":\"{0}\"", strResult);
				lstConfigurationCollection.Add(("InstallationFolder", strResultValue));
				/*
				loop: read others configuration values
				*/
				string strResultName="";
				while ( JsonParser.GetPairString(ref jreader, null, ref strResultName, ref strResultValue) )
				{
					lstConfigurationCollection.Add((strResultName, strResultValue));
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error reading file: {ex.Message}");
			}
			jreader.Close();
			return true;
		}
	}
}
