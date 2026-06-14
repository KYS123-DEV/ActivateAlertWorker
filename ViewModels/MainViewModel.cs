using ActivateAlertWorker.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// 관찰자 패턴(INotifyPropertyChanged) 코드를 백그라운드에서 자동으로 빌드
namespace ActivateAlertWorker.ViewModels
{
  public partial class MainViewModel : ObservableObject
  {
    private readonly INotificationService _notificationService;
    private CancellationTokenSource? _cts;
    private Task? _timerTask;
    private static string SERVICE_PAUSED_MESSAGE = "서비스 중지됨";
    private static string SERVICE_RUNNING_MESSAGE = "일정 간격 알림 서비스 구동 중...";
    private static TimeSpan TIMER_INTERVAL = TimeSpan.FromMinutes(1);

    // UI에 바인딩되어 알림 상태를 표시할 속성
    [ObservableProperty]
    private string _statusMessage = SERVICE_PAUSED_MESSAGE;

    [ObservableProperty]
    private bool _isServiceRunning = false;

    // 의존성 주입(DI)을 통해 알림 인프라 서비스를 받아옴 (결합도 최소화)
    public MainViewModel(INotificationService notificationService)
    {
      _notificationService = notificationService;
    }

    // UI의 "시작" 버튼과 연결될 명령(Command)
    [RelayCommand]
    public void StartService()
    {
      if (IsServiceRunning) return;

      IsServiceRunning = true;
      StatusMessage = SERVICE_RUNNING_MESSAGE;

      _cts = new CancellationTokenSource();

      // 백그라운드 타이머 작업을 비동기(Async)로 실행.
      // 이때 UI 스레드는 조금도 차단(Blocking)되지 않고 자유롭게 유지.
      _timerTask = RunPeriodicTimerAsync(_cts.Token);
    }

    // UI의 "중지" 버튼과 연결될 명령(Command)
    [RelayCommand]
    public async Task StopService()
    {
      if (!IsServiceRunning) return;

      // 비동기 루프 취소 신호 발송
      _cts?.Cancel();

      try
      {
        // 실행 중이던 타이머 작업이 안전하게 종료될 때까지 await로 대기 (Graceful Shutdown)
        if (_timerTask != null)
        {
          await _timerTask;
        }
      }
      catch (OperationCanceledException) { /* 취소 예외는 정상 흐름이므로 무시 */ }
      finally
      {
        _cts?.Dispose();
        _cts = null;
        IsServiceRunning = false;
        StatusMessage = SERVICE_PAUSED_MESSAGE;
      }
    }

    /// <summary>
    /// 핵심 비동기 백그라운드 루프 (O(1) Memory & Non-blocking Thread)
    /// </summary>
    private async Task RunPeriodicTimerAsync(CancellationToken token)
    {
      //고성능 타이머 객체
      using var timer = new PeriodicTimer(TIMER_INTERVAL);

      try
      {
        // 첫 실행 시 즉시 알림을 한 번 띄우고 시작.
        _notificationService.ShowNotification("📢 알림 서비스 시작", $"지금부터 {TIMER_INTERVAL}분마다 알림을 발송합니다.");

        // 1분마다 타이머가 신호를 줄 때까지 스레드를 완전히 OS에 반환하고 비동기 대기.
        while (await timer.WaitForNextTickAsync(token))
        {
          // 알림 인프라 호출 (UI와 완벽히 격리된 비즈니스 로직 수행)
          _notificationService.ShowNotification(
              "📢 정기 알림",
              $"현재 시간은 {System.DateTime.Now:HH:mm:ss} 입니다."
          );
        }
      }
      catch (OperationCanceledException)
      {
        _notificationService.ShowNotification("🛑 서비스 중지", SERVICE_PAUSED_MESSAGE);
      }
    }
  }
}