using System;
using System.Threading;

namespace UsageBar
{
    internal delegate Mutex MutexFactory(out bool created);

    // 6.5 실행 여부 표식(이름 있는 뮤텍스). 브리지 모드에서는 쓰지 않는다(4.3).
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
    }
}
