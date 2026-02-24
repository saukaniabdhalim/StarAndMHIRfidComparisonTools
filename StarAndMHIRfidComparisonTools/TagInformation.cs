using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarAndMHIRfidComparisonTools
{
    public class TagInformation
    {
        private byte[] _tagId;
        private byte[] _data;

        public byte[] TagIdInByte { get { return _tagId; } set { _tagId = value; } }
        public string TagIdInString
        {
            get { return _tagId.ByteArrayToBinHex(); }
        }
        public DateTime DetectedDateTime { get; set; }
        public TimeSpan Elapsed { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int TrcClass { get; set; }
        public string PlateNo { get; set; }
        public byte[] Data
        {
            get { return _data; }
            set { Array.Copy(value, 0, _data, 0, value.Length); }
        }

        public TagInformation()
            : this(new byte[12], DateTime.Now)
        {
        }

        public TagInformation(byte[] tagId, DateTime detectedDt)
            : this(tagId, detectedDt, true)
        {
        }

        public TagInformation(byte[] tagId, DateTime detectedDt, bool isAuthenticated)
        {
            _tagId = tagId;
            DetectedDateTime = detectedDt;
            IsAuthenticated = isAuthenticated;
        }

        public TagInformation(byte[] tagId, byte[] data, DateTime detectedDt)
        {
            _tagId = tagId;
            DetectedDateTime = detectedDt;
            _data = new byte[data.Length];
            Array.Copy(data, _data, data.Length);
        }

        public TagInformation(byte[] tagId, DateTime detectedDt, bool isAuthenticated, double rssi)
        {
            _tagId = tagId;
            DetectedDateTime = detectedDt;
            IsAuthenticated = isAuthenticated;
            RSSI = rssi;
        }
        public string EpcInString { get; set; }
        public string UserInString { get; set; }
        public bool IsAuthenticated { get; set; }
        public double RSSI { get; set; }
        public double Freq { get; set; }
        public int CountTag { get; set; }
       
    }  


}
