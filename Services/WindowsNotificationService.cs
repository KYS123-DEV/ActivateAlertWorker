using Microsoft.Toolkit.Uwp.Notifications;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// 윈도우 OS의 API를 호출하는 구체적인 인프라 로직
/// </summary>
namespace ActivateAlertWorker.Services
{
  class WindowsNotificationService : INotificationService
  {
    public void ShowNotification(string title, string message)
    {
      // 현재 화면에 떠 있거나 대기열에 있는 이 프로그램의 모든 알림을 즉시 강제 삭제
      ToastNotificationManagerCompat.History.Clear();

      // 윈도우 시스템 알림창 가동
      new ToastContentBuilder()
          .AddText(title)
          .AddText(message)
          .Show();
    }
  }
}
