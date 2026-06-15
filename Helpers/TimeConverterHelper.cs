using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ActivateAlertWorker.Helpers
{
  public class TimeConverterHelper
  {
    // 문자열 단위를 물리적인 TimeSpan 구조체로 바꾸는 아키텍처 헬퍼 메서드
    public static TimeSpan CalculateTimeSpan(int interval, string unit)
    {
      return unit switch
      {
        "Second" => TimeSpan.FromSeconds(interval),
        "Minute" => TimeSpan.FromMinutes(interval),
        "Hour" => TimeSpan.FromHours(interval),
        _ => TimeSpan.FromMinutes(1) // 예외 발생 시 기본값 1분 방어선
      };
    }

    // 화면 표시용 한국어 단위 매핑
    public static string GetUnitKoreanName(string unit)
    {
      return unit switch { "Second" => "초", "Minute" => "분", "Hour" => "시", _ => "" };
    }
  }
}
