using System;
using System.Threading;

namespace UsageBar
{
    internal delegate Mutex MutexFactory(out bool created);

    // 6.5 실행 여부 표식(이름 있는 뮤텍스)과 권한이 다른 인스턴스 처리(11단계: 접근 거부도 실행 중, 관리자 권한이면 메뉴 알림 허용).
    // 브리지 모드에서는 쓰지 않는다(4.3).
    internal static class SingleInstance
    {
        // 표식을 새로 만들었으면 그것을(소유한 채로) 돌려주고, 이미 실행 중이면 null.
        // 실행 중인 쪽과 권한이 다르면(예: 다른 관리자 계정으로 권한을 올린 인스턴스가 만든 표식) 열 수 없어 접근 거부가 날 수 있다:
        // 비정상 종료하지 않고 이미 실행 중으로 본다(11단계 결정, 전체 검토 E6). 같은 계정의 관리자 권한이면 .NET이 권한을 줄여
        // 다시 열어 created=false가 될 수 있는데, 이것도 이미 실행 중이다. 다른 예외는 그대로 올린다.
        public static Mutex OwnOrNull(MutexFactory create)
        {
            Mutex mutex;
            bool created;
            try
            {
                mutex = create(out created);
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            if (created) return mutex;
            mutex.Dispose();
            return null;
        }

        // 6.5, 11단계 결정: 관리자 권한(UAC 상승)으로 실행 중이면, 일반 권한으로 한 번 더 실행한 쪽의 메뉴 알림을 UIPI가 버린다.
        // 그 알림(등록 메시지) 하나만 낮은 권한에서도 받도록 allow로 허용한다. 관리자 권한이 아니면 손대지 않는다.
        // 허용에 실패했으면 false(부르는 쪽이 기록한다).
        public static bool AllowMenuMessage(bool elevated, uint message, Func<uint, bool> allow)
        {
            if (!elevated || message == 0) return true;
            return allow(message);
        }

        // 관리자 그룹 권한이 살아 있는 토큰인지(UAC가 켜져 있으면 상승한 경우만 true). 관리자 그룹 기준이라, 관리자가 아닌 그룹
        // (Backup Operators 등)으로 권한을 올린 드문 경우는 빠진다(6.5 "관리자 권한", 메뉴는 우클릭으로 열 수 있다).
        // 판정에 실패하면 어떤 예외든 false: 알림을 허용하지 않는 쪽으로 떨어지고 앱 시작을 막지 않는다(11단계 Step 2 검토).
        public static bool IsElevated()
        {
            try
            {
                using (System.Security.Principal.WindowsIdentity identity = System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    return new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
