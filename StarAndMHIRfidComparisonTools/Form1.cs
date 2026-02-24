using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StarAndMHIRfidComparisonTools
{
    public partial class Form1 : Form
    {
        private Dictionary<string, TagInformation> _dictMhi = new Dictionary<string, TagInformation>();
        private Dictionary<string, TagInformation> _dictTitan = new Dictionary<string, TagInformation>();
        private Thread _threadetcQueue;
        private int uniqToMhi;
        private int uniqueToTitan;
        private int availToBoth;
        private string _workingPath;
        private string _workingPathfile;
        private string _outputFilePath;
        public Form1()
        {
            InitializeComponent();
        }

        private void EtcQueProcess()
        {
            DirectoryInfo dirinf = new DirectoryInfo(_workingPath);
            string name = dirinf.Name;

            string outputCsv = _workingPath + string.Format("\\TitanAndMhiCompare_{0}.csv", dirinf.Name);

            if (File.Exists(outputCsv))
                File.Delete(outputCsv);

            File.AppendAllText(outputCsv, string.Format("Time,EPC,Tid,TngoTag,MHICount,TitanCount" + Environment.NewLine));

            if ((_dictMhi.Count > 0) && (_dictTitan.Count > 0))
            {
                foreach (var item in _dictMhi)
                {
                    int titanCount = 0;
                    if (_dictTitan.ContainsKey(item.Key))
                    {
                        availToBoth++;
                        titanCount = _dictTitan[item.Key].CountTag;
                    }
                    else
                    {
                        uniqToMhi++;
                    }
                    File.AppendAllText(outputCsv, string.Format("'{0},'{1},{2},{3},{4},{5}" + Environment.NewLine,item.Value.DetectedDateTime, item.Key, item.Value.TagIdInString, item.Value.IsAuthenticated, item.Value.CountTag, titanCount));
                }

                foreach (var item in _dictTitan)
                {
                    int mhiCount = 0;
                    if (_dictMhi.ContainsKey(item.Key))
                    {

                    }
                    else
                    {
                        File.AppendAllText(outputCsv, string.Format("'{0},'{1},{2},{3},{4},{5}" + Environment.NewLine, item.Value.DetectedDateTime, item.Key, item.Value.TagIdInString, item.Value.IsAuthenticated, mhiCount, item.Value.CountTag));
                        uniqueToTitan++;
                    }
                }


                lblAvailToBoth.Text = availToBoth.ToString();
                lblUniqToMhi.Text = uniqToMhi.ToString();
                lblUniqToTitan.Text = uniqueToTitan.ToString();
            }

        }
        private void Combine()
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog();
            fbd.SelectedPath = Directory.GetCurrentDirectory();
            if (fbd.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;

            Path.GetDirectoryName(fbd.SelectedPath);
            _workingPath = fbd.SelectedPath;
            CombineMultipleDays();

        }

        private void CombineMultipleDays()
        {
            DirectoryInfo di = new DirectoryInfo(_workingPath);
            FileInfo[] fiArray = di.GetFiles("*.log");

            if (fiArray.Count() > 0)
            {
                var n = fiArray[0].Name.Split('_')[0];
                FileInfo[] fiArray2 = di.GetFiles(string.Format("{0}*.log", n));

                //n = "20" + n;
                string _workingPath2 = _workingPath + "\\" + n;

                if (!Directory.Exists(_workingPath2))
                    Directory.CreateDirectory(_workingPath2);

                foreach (var item in fiArray2)
                {

                    item.MoveTo(_workingPath2 + "\\" + item.Name);
                }


                //string path = Directory.GetCurrentDirectory();
                string output = _workingPath2 + "\\combine.txt";
                _workingPathfile = output;

                if (File.Exists(output))
                    File.Delete(output);

                Task.Factory.StartNew(() => { CombineMultipleFilesIntoSingleFile(_workingPath2, "*.log", output); });
                CombineMultipleDays();
            }
            else
            {
                //string message = "DoneAll";
                //MessageBox.Show(message);
            }

        }

        private void CombineMultipleFilesIntoSingleFile(string inputDirectoryPath, string inputFileNamePattern, string outputFilePath = @"D:\test.txt")
        {
            string[] inputFilePaths = Directory.GetFiles(inputDirectoryPath, inputFileNamePattern, SearchOption.AllDirectories);
            Console.WriteLine("Number of files: {0}.", inputFilePaths.Length);

            DirectoryInfo di = new DirectoryInfo(inputDirectoryPath);
            FileInfo[] fiArray = di.GetFiles(inputFileNamePattern, SearchOption.AllDirectories);
            Array.Sort(fiArray, (x, y) => StringComparer.OrdinalIgnoreCase.Compare(x.LastWriteTime, y.LastWriteTime));

            //foreach (var item in inputFilePaths)
            //{
            //FileInfo filePros = new FileInfo(item);

            _outputFilePath = outputFilePath;
            //_outputFilePath = Path.Combine(filePros.Directory + "\\combine.txt");

            using (var outputStream = File.Create(outputFilePath))
            {
                foreach (var inputFilePath in fiArray)
                {
                    using (var inputStream = File.OpenRead(inputFilePath.FullName))
                    {
                        // Buffer size can be passed as the second argument.
                        inputStream.CopyTo(outputStream);
                    }
                    Console.WriteLine("The file {0} has been processed.", inputFilePath);
                }
            }
            ////}
            //string message = "Done";
            //MessageBox.Show(message);
        }
        private void button1_Click(object sender, EventArgs e)
        {
            // Combine();

            FileInfo f;
            OpenFileDialog openFileDialog1 = new OpenFileDialog
            {
                InitialDirectory = @"C:\",
                Title = "Browse ETC Log",

                CheckFileExists = true,
                CheckPathExists = true,

                DefaultExt = "txt",
                Filter = "text files (*.txt)|*.txt",
                FilterIndex = 2,
                RestoreDirectory = true,

                ReadOnlyChecked = true,
                ShowReadOnly = true
            };

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                string s = openFileDialog1.FileName;
                f = new FileInfo(s);
                string path2 = f.DirectoryName;
                string EtcLogpath = f.FullName;

                _workingPath = path2;
                //string outputCsv = path2 + "\\ThresholdOnly.csv";
                extractTagIdAndCountWithRssi(EtcLogpath, path2, "ana");
            }

            lblEpcCountMhi.Text = _dictMhi.Count().ToString();
        }

        private void extractTagIdAndCountWithRssi(string _outputFilePath, string pathFolder, string namaFail)
        {
            string[] lines = File.ReadAllLines(_outputFilePath);
            int count = 0;
            string tagId = "";
            string tagIdOld = "";

            string outputTxt = pathFolder + "\\" + namaFail + ".txt";

            if (File.Exists(outputTxt))
                File.Delete(outputTxt);

            string outputCsv = pathFolder + "\\" + namaFail + ".csv";
            string header = "TagId,TagCount,BestRssi,LowRssi,AverageRssi";
            File.AppendAllText(outputCsv, header + Environment.NewLine);
            double rssi = 0;
            int totalTag = 0;

            foreach (string line in lines)
            {
                if (line.Contains("[TAG DETECT] [READER->LCS]"))
                {
                    DateTime tagDt;
                    //string format = "yyyy/MM/dd HH:mm:ss.fff";
                    //DateTime.TryParseExact(line.Substring(0, 23), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out tagDt);

                    //DateTime dtEnd;
                    string format = "yy/MM/dd HH:mm:ss.fff";
                    DateTime.TryParseExact(line.Substring(1, 21), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out tagDt);


                    byte[] send = new byte[152];
                    string[] split = line.Remove(0, 74).Trim(' ').Split('-');
                    send = split.Select(s => Convert.ToByte(s, 16)).ToArray();

                    ProcessTagDetect(send, tagDt);
                }

            }
        }

        private void ProcessTagDetect(byte[] cmdReceived, DateTime dtDetected)
        {       

            short sentDataLength = 0;
            byte[] packet;
            byte[] packetData;

            var progressIndicator = new byte[2];
            var errorCode = new byte[2];

            Array.Copy(cmdReceived, 35, progressIndicator, 0, 2);
            Array.Copy(cmdReceived, 37, errorCode, 0, 2);

            var len = cmdReceived[39];
            byte[] tagId = new byte[len];

            Array.Copy(cmdReceived, 40, tagId, 0, len);
            var tagIdInString = BitConverter.ToString(tagId);
            tagIdInString = tagIdInString.Replace("-", "");

            byte[] epc = new byte[12];
            Array.Copy(cmdReceived, 56, epc, 0, len);
            var epcInString = BitConverter.ToString(epc);
            epcInString = epcInString.Replace("-", "");

            byte[] keyring = new byte[4];
            Array.Copy(cmdReceived, 71, keyring, 0, 4);

            bool authe = false;

            if (keyring[1] == 0x7F || keyring[1] == 0x80 || keyring[1] == 0x81)
            {
                authe = true;
            }

            TagInformation tagInfo = new TagInformation()
            {
                DetectedDateTime = dtDetected,
                EpcInString = epcInString,
                TagIdInByte = tagId,
                CountTag = 1,
                IsAuthenticated = authe,
            };

            if (_dictMhi.Count > 0)
            {
                if (_dictMhi.ContainsKey(tagInfo.EpcInString))
                {
                    TagInformation mediumDet = _dictMhi[tagInfo.EpcInString];
                    mediumDet.CountTag++;
                    _dictMhi[tagInfo.EpcInString] = mediumDet;
                }
                else
                {
                    _dictMhi.Add(tagInfo.EpcInString, tagInfo);
                }
            }
            else
            {
                _dictMhi.Add(tagInfo.EpcInString, tagInfo);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            //Combine();

            FileInfo f;
            OpenFileDialog openFileDialog1 = new OpenFileDialog
            {
                InitialDirectory = @"C:\",
                Title = "Browse Titan Log",

                CheckFileExists = true,
                CheckPathExists = true,

                DefaultExt = "txt",
                Filter = "text files (*.txt)|*.txt",
                FilterIndex = 2,
                RestoreDirectory = true,

                ReadOnlyChecked = true,
                ShowReadOnly = true
            };

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                string s = openFileDialog1.FileName;
                f = new FileInfo(s);
                string path2 = f.DirectoryName;
                string EtcLogpath = f.FullName;

                //string outputCsv = path2 + "\\ThresholdOnly.csv";
                ExtractLogTitan(EtcLogpath, path2, "ana");
            }

            lblEpcCountTitan.Text = _dictTitan.Count().ToString();
        }

        private void ExtractLogTitan(string etcLogpath, string path2, string v)
        {
            string[] lines = File.ReadAllLines(etcLogpath);

            string outputTxt = path2 + "\\" + v + ".txt";

            if (File.Exists(outputTxt))
                File.Delete(outputTxt);

            string outputCsv = path2 + "\\" + v + ".csv";
            string header = "TagId,TagCount,BestRssi,LowRssi,AverageRssi";
            File.AppendAllText(outputCsv, header + Environment.NewLine);
            double rssi = 0;
            int totalTag = 0;

            foreach (string line in lines)
            {
               

                if (line.Contains("TagArriveReport"))
                {
                    DateTime dtEnd;
                    string format = "yy/MM/dd HH:mm:ss.fff";
                    DateTime.TryParseExact(line.Substring(1, 21), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out dtEnd);

                    string[] split = line.Split(',');
                    string epc = "";
                    if (split[1].Length > 25)
                    {
                        epc = split[1].Substring(6, 24);

                        string mfgNo = "";
                        byte[] tbyte = new byte[24];

                        if (split[2].Length > 23)
                        {
                            mfgNo = split[2].Substring(6, 24);

                            //var tbyte= StringToByteArray(mfgNo);

                            tbyte = Enumerable.Range(0, mfgNo.Length)
                                     .Where(x => x % 2 == 0)
                                     .Select(x => Convert.ToByte(mfgNo.Substring(x, 2), 16))
                                     .ToArray();
                        }
                        else
                        {

                        }

                        TagInformation tagInfo = new TagInformation()
                        {
                            DetectedDateTime = dtEnd,
                            EpcInString = epc,
                            TagIdInByte = tbyte,
                            CountTag = 1,
                            IsAuthenticated = false
                        };

                        if (_dictTitan.Count > 0)
                        {
                            if (_dictTitan.ContainsKey(tagInfo.EpcInString))
                            {
                                TagInformation mediumDet = _dictTitan[tagInfo.EpcInString];
                                mediumDet.CountTag++;

                                if (string.IsNullOrEmpty(mediumDet.TagIdInString))
                                {
                                    mediumDet.TagIdInByte = tagInfo.TagIdInByte;
                                }

                                _dictTitan[tagInfo.EpcInString] = mediumDet;
                            }
                            else
                            {
                                _dictTitan.Add(tagInfo.EpcInString, tagInfo);
                            }
                        }
                        else
                        {
                            _dictTitan.Add(tagInfo.EpcInString, tagInfo);
                        }
                    }
                }

                if (line.Contains("TagReport,"))
                {
                    DateTime dtEnd;
                    string format = "yy/MM/dd HH:mm:ss.fff";
                    DateTime.TryParseExact(line.Substring(1, 21), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out dtEnd);

                    if (line.Length > 55)
                    {
                        var rptsplit = line.Split(',');
                        if (rptsplit[1].Length > 28)
                        {
                            string epc = rptsplit[1].Substring(6, 24);

                            TagInformation tagInfo = new TagInformation()
                            {
                                DetectedDateTime = dtEnd,
                                EpcInString = epc,
                                CountTag = 1,
                                IsAuthenticated = false
                            };

                            if (_dictTitan.Count > 0)
                            {
                                if (_dictTitan.ContainsKey(epc))
                                {
                                    TagInformation mediumDet = _dictTitan[epc];
                                    mediumDet.CountTag++;
                                    _dictTitan[epc] = mediumDet;
                                }
                                else
                                {
                                    _dictTitan.Add(tagInfo.EpcInString, tagInfo);
                                }
                            }
                            else
                            {
                                _dictTitan.Add(tagInfo.EpcInString, tagInfo);
                            }
                        }
                    }
                }

            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            EtcQueProcess();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void button4_Click(object sender, EventArgs e)
        {
            _dictMhi = new Dictionary<string, TagInformation>();
            _dictTitan = new Dictionary<string, TagInformation>();
            uniqToMhi = 0;
            uniqueToTitan = 0;
            availToBoth = 0;
            _workingPath = "";

            lblAvailToBoth.Text = "";
            lblUniqToMhi.Text = "";
            lblUniqToTitan.Text ="";
            lblEpcCountMhi.Text = _dictMhi.Count().ToString();
            lblEpcCountTitan.Text = _dictTitan.Count().ToString();
        }

    }

    
}
