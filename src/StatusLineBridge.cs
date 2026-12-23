using System;
using System.IO;
using System.Text;

namespace UsageBar
{
    // 설계서 4.3. 어떤 경우에도 예외를 밖으로 내보내지 않고 0을 돌려준다.
    // WinForms·Drawing·UIA 형식을 쓰지 않는다(브리지에서 그 어셈블리를 불러오지 않게).
    public static class StatusLineBridge
    {
        public static int RunTee(Stream stdin, Stream stdout, string usagePath, long now)
        {
            byte[] input = ReadAll(stdin);
            try
            {
                stdout.Write(input, 0, input.Length);
                stdout.Flush();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.TeeWrite", ex);
            }
            finally
            {
                // 먼저 써 두면 저장이 실패하거나 멈춰도 출력은 넘어가 있다. 다만 기존 명령은 exe가 끝나야
                // 입력 끝(EOF)을 받는다(설계서 4.3). 그래서 아래 저장 시간도 표시 지연에 더해진다.
                try { stdout.Close(); }
                catch (Exception) { }
            }
            Save(input, usagePath, now);
            return 0;
        }

        public static int RunStatusLine(Stream stdin, Stream stdout, string usagePath, long now)
        {
            byte[] input = ReadAll(stdin);
            // 8장: 병합 저장 뒤의 usage.json 값을 보인다. 입력을 해석하지 못했거나 저장에 실패하면(동시 저장·백신 잠금)
            // 파일에 남아 있는 기존 값을 보인다. 이 다시 읽기는 --statusline에만 둔다(--tee 지연에 더하지 않게).
            UsageSnapshot shown = Save(input, usagePath, now) ?? LoadOrNull(usagePath);
            try
            {
                byte[] text = new UTF8Encoding(false).GetBytes(UsageFormatter.StatusLineText(shown, now));
                stdout.Write(text, 0, text.Length);
                stdout.Flush();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.StatusLineWrite", ex);
            }
            return 0;
        }

        private static byte[] ReadAll(Stream stdin)
        {
            var buffer = new MemoryStream();
            try
            {
                stdin.CopyTo(buffer);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Read", ex);
            }
            return buffer.ToArray();
        }

        // 병합 결과를 돌려준다. 입력을 해석하지 못했거나 저장에 실패하면 null이다(파일은 다시 읽지 않는다).
        // 입력을 해석하지 못하면 저장하지 않는다. usagePath가 null(데이터 폴더를 모름, 3장)이면 아무것도 하지 않는다.
        private static UsageSnapshot Save(byte[] input, string usagePath, long now)
        {
            if (usagePath == null) return null;
            RateLimitsInput parsed;
            try
            {
                string text = new UTF8Encoding(false, false).GetString(input).TrimStart('\uFEFF');
                parsed = UsageData.ParseStatusLineInput(text);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Parse", ex);
                return null;
            }
            try
            {
                return UsageStore.SaveMerged(usagePath, parsed, now);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Save", ex);
                return null;
            }
        }

        private static UsageSnapshot LoadOrNull(string usagePath)
        {
            if (usagePath == null) return null;
            try
            {
                LoadResult current = UsageStore.Load(usagePath);
                return current.Status == LoadStatus.Ok ? current.Snapshot : null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Load", ex);
                return null;
            }
        }
    }
}
