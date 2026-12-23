using System;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

namespace UsageBar.Tests
{
    // 11단계 Step 1(전체 검토 E6): 실행 여부 표식(뮤텍스) 얻기(6.5).
    public static class SingleInstanceTests
    {
        [Test]
        public static void TheFirstOwnsAndTheSecondSeesItRunning()
        {
            string name = @"Local\UsageBar.Test." + Guid.NewGuid().ToString("N");
            Mutex first = SingleInstance.OwnOrNull((out bool created) => new Mutex(true, name, out created));
            Assert.NotNull(first, "the first one owns it");
            try
            {
                Mutex second = SingleInstance.OwnOrNull((out bool created) => new Mutex(true, name, out created));
                Assert.Null(second, "already running");
            }
            finally
            {
                first.ReleaseMutex();
                first.Dispose();
            }
        }

        // 실제로 열 수 없는 표식(모두 거부로 잠금): .NET은 접근 거부 예외를 내고, 이미 실행 중으로 본다.
        // 뮤텍스는 관리자·SYSTEM도 DACL을 건너뛰지 못하므로 어느 계정에서 돌려도 같다(11단계 Step 1 검토).
        [Test]
        public static void AMutexThatCannotBeOpenedMeansRunning()
        {
            string name = @"Local\UsageBar.Test." + Guid.NewGuid().ToString("N");
            var security = new MutexSecurity();
            security.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.FullControl, AccessControlType.Deny));
            bool made;
            using (new Mutex(false, name, out made, security))
            {
                Assert.True(made, "locked mutex made");
                bool created;
                Assert.Throws<UnauthorizedAccessException>(() => new Mutex(true, name, out created).Dispose(), "opening it is denied");
                Assert.Null(SingleInstance.OwnOrNull((out bool c) => new Mutex(true, name, out c)), "already running");
            }
        }

        // 권한이 다른 인스턴스(예: 다른 관리자 계정으로 권한을 올림)가 만든 표식은 열 수 없을 수 있다(접근 거부):
        // 비정상 종료하지 않고 이미 실행 중으로 본다.
        [Test]
        public static void AccessDeniedMeansAnotherInstanceIsRunning()
        {
            Mutex mutex = SingleInstance.OwnOrNull((out bool created) =>
            {
                created = false;
                throw new UnauthorizedAccessException("made by an elevated instance");
            });
            Assert.Null(mutex, "already running");
        }

        // 11단계 Step 2: 관리자 권한으로 실행 중일 때만 메뉴 알림 하나를 낮은 권한에서도 받도록 허용한다(6.5).
        [Test]
        public static void OnlyAnElevatedInstanceAllowsTheMenuMessage()
        {
            var asked = new System.Collections.Generic.List<uint>();
            Func<uint, bool> allow = m => { asked.Add(m); return true; };
            Assert.True(SingleInstance.AllowMenuMessage(false, 0xC123, allow), "not elevated: nothing to do");
            Assert.Equal(0, asked.Count, "not elevated: the filter is left alone");
            Assert.True(SingleInstance.AllowMenuMessage(true, 0, allow), "no registered message: nothing to do");
            Assert.Equal(0, asked.Count, "no message: the filter is left alone");
            Assert.True(SingleInstance.AllowMenuMessage(true, 0xC123, allow), "elevated: allowed");
            Assert.Equal(1, asked.Count, "asked once");
            Assert.Equal(0xC123u, asked[0], "only the menu message");
            Assert.False(SingleInstance.AllowMenuMessage(true, 0xC123, m => false), "a failure is reported");
        }

        [Test]
        public static void OtherFailuresAreNotHidden()
        {
            Assert.Throws<WaitHandleCannotBeOpenedException>(() => SingleInstance.OwnOrNull((out bool created) =>
            {
                created = false;
                throw new WaitHandleCannotBeOpenedException("another kind of object has the name");
            }), "not taken as running");
        }
    }
}
