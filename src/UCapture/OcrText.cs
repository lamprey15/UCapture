using System;
using System.Linq;
namespace UCapture;
internal static class OcrText {
    internal static string Normalize(string value)=>value.Replace("\r\n","\n").Replace('\r','\n').Trim();
    internal static string JoinLines(string value)=>string.Join(" ",Normalize(value).Split('\n').Select(line=>line.Trim()).Where(line=>line.Length>0));
}
