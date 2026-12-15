using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace UsageBarSpikes
{
    internal static class CaptureSpike
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string logPath = args.Length > 0 ? args[0] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "capture.log");
            string shown = "UsageBar capture: ";
            try
            {
                byte[] input;
                using (Stream stdin = Console.OpenStandardInput())
                using (var buffer = new MemoryStream())
                {
                    stdin.CopyTo(buffer);
                    input = buffer.ToArray();
                }
                var root = new JavaScriptSerializer().DeserializeObject(new UTF8Encoding(false).GetString(input)) as Dictionary<string, object>;
                var line = new StringBuilder();
                line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
                object session;
                root.TryGetValue("session_id", out session);
                line.Append(" session=").Append(Hash(session as string));
                object limits;
                if (root.TryGetValue("rate_limits", out limits) && limits != null)
                {
                    line.Append(" rate_limits=").Append(new JavaScriptSerializer().Serialize(limits));
                    shown += "rate_limits ok";
                }
                else
                {
                    line.Append(" rate_limits=(none)");
                    shown += "no rate_limits";
                }
                var paths = new List<string>();
                Flatten(root, "", paths);
                line.Append(" keys=").Append(string.Join(",", paths));
                File.AppendAllText(logPath, line + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                shown += "error " + ex.GetType().Name;
            }
            using (Stream stdout = Console.OpenStandardOutput())
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(shown);
                stdout.Write(bytes, 0, bytes.Length);
            }
            return 0;
        }

        // rate_limits를 뺀 나머지는 "키 경로=값 해시"만 남긴다. 계정을 구분할 키가 있는지, /login 뒤 바뀌는지 보기 위함.
        private static void Flatten(object node, string prefix, List<string> paths)
        {
            var dict = node as Dictionary<string, object>;
            if (dict != null)
            {
                foreach (KeyValuePair<string, object> pair in dict)
                {
                    if (prefix.Length == 0 && pair.Key == "rate_limits") continue;
                    Flatten(pair.Value, prefix.Length == 0 ? pair.Key : prefix + "." + pair.Key, paths);
                }
                return;
            }
            var array = node as object[];
            if (array != null)
            {
                paths.Add(prefix + "[" + array.Length + "]");
                return;
            }
            paths.Add(prefix + "=" + Hash(node == null ? "null" : Convert.ToString(node, CultureInfo.InvariantCulture)));
        }

        private static string Hash(string value)
        {
            if (value == null) return "-";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                return BitConverter.ToString(hash, 0, 4).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
