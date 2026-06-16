using ActivateAlertWorker.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using static ActivateAlertWorker.Helpers.TimeConverterHelper;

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

    // 1초마다 깎아내릴 내부 숫자(초) 변수
    private int _secondsLeft = 0;

    // UI에 바인딩되어 알림 상태를 표시할 속성
    [ObservableProperty]
    private string _statusMessage = SERVICE_PAUSED_MESSAGE;

    [ObservableProperty]
    private bool _isServiceRunning = false;

    //입력 받을 정수 값 (알람 간격)
    [ObservableProperty]
    private string _notificationInterval = "1";

    // 선택된 시간 단위 (기본값: "Minute")
    [ObservableProperty]
    private string _selectedTimeUnit = "Minute";

    // 포맷팅된 문자열
    [ObservableProperty]
    private string _currentTimeValue = "00:00:00";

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

      // 입력값 유효성 검증 규칙
      if (!int.TryParse(NotificationInterval, out int interval) || interval < 1 || interval > 60)
      {
        MessageBox.Show("주기는 1부터 60 사이의 정수만 입력할 수 있습니다.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
      }

      // 입력받은 단위에 맞는 TimeSpan 시간 객체 추출
      TimeSpan calculatedPeriod = CalculateTimeSpan(interval, SelectedTimeUnit);
      _secondsLeft = (int)calculatedPeriod.TotalSeconds;

      IsServiceRunning = true;
      StatusMessage = $"{SERVICE_RUNNING_MESSAGE} (주기: {NotificationInterval}{GetUnitKoreanName(SelectedTimeUnit)})";

      // 켜지자마자 첫 화면을 00:00:00 포맷으로 즉시 채워줍니다.
      UpdateTimer(_secondsLeft);
      
      _cts = new CancellationTokenSource();

      // 백그라운드 타이머 작업을 비동기(Async)로 실행.
      // 이때 UI 스레드는 조금도 차단(Blocking)되지 않고 자유롭게 유지.
      _timerTask = RunPeriodicTimerAsync(_secondsLeft, _cts.Token);
    }

    // UI의 "중지" 버튼과 연결될 명령(Command) : 작업이 완전히 종료될 때까지 대기 후 종료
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

    // UI의 "중지" 버튼과 연결될 명령(Command) : 즉시 종료
    [RelayCommand]
    public void StopServiceImmediately()
    {
      if (!IsServiceRunning) return;

      // 비동기 루프 취소 신호 발송
      _cts?.Cancel();
      _cts?.Dispose();
      _cts = null;
      IsServiceRunning = false;
      StatusMessage = SERVICE_PAUSED_MESSAGE;

      _timerTask = null;
    }

    /// <summary>
    /// 핵심 비동기 백그라운드 루프 (O(1) Memory & Non-blocking Thread)
    /// </summary>
    private async Task RunPeriodicTimerAsync(int period, CancellationToken token)
    {
      //고성능 타이머 객체
      using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

      try
      {
        // 첫 실행 시 즉시 알림을 한 번 띄우고 시작.
        _notificationService.ShowNotification(
          "📢 알림 서비스 시작",
          $"선택하신 주기({TimeSpan.FromSeconds(period).ToString("hh\\:mm\\:ss")})로 알림을 시작합니다.");

        // 1분마다 타이머가 신호를 줄 때까지 스레드를 완전히 OS에 반환하고 비동기 대기.
        while (await timer.WaitForNextTickAsync(token))
        {
          // 내부 숫자를 1초 차감.
          _secondsLeft--;

          // 깎인 숫자를 토대로 화면 00:00:00 갱신
          UpdateTimer(_secondsLeft);

          // 알림 인프라 호출
          if (_secondsLeft <= 0)
          {
            // OS 알림 팝업
            _notificationService.ShowNotification(
                "📢 정기 알림",
                $"현재 시간은 {DateTime.Now:HH:mm:ss} 입니다."
            );

            // 카운트다운 숫자를 다시 처음 설정했던 기준 정수(초)로 원상복구
            _secondsLeft = period;
            UpdateTimer(_secondsLeft);
          }
        }
      }
      catch (OperationCanceledException)
      {
        _notificationService.ShowNotification("🛑 서비스 중지", SERVICE_PAUSED_MESSAGE);
      }
    }

    private void UpdateTimer(int secondsLeft)
    {
      // 정수 초를 00:00:00 형식 문자열로 바꾸어 프로퍼티에 주입 ➡️ XAML 즉각 반영
      CurrentTimeValue = TimeSpan.FromSeconds(secondsLeft).ToString(@"hh\:mm\:ss");
    }
  }
}