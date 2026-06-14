using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ActivateAlertWorker;
using ActivateAlertWorker.Services;
using ActivateAlertWorker.ViewModels;
using ActivateAlertWorker.Views;

namespace ActivateAlertWorker;

public class Program
{
  // WPF 같은 UI 프로그램을 구동할 때 메인 스레드를 
  // 싱글 스레드 아파트먼트(STA) 모델로 지정하는 필수 어트리뷰트.
  [STAThread]
  public static void Main(string[] args)
  {
    // 1. 호스트 빌더 생성 및 모든 의존성(부품) 조립
    var builder = Host.CreateApplicationBuilder(args);

    builder.Services.AddSingleton<INotificationService, WindowsNotificationService>();
    builder.Services.AddSingleton<MainViewModel>();
    builder.Services.AddSingleton<MainWindow>();
    builder.Services.AddSingleton<App>(); // App 객체 자체도 부품으로 등록

    var host = builder.Build();

    try
    {
      // 2. DI 컨테이너에서 완벽히 조립된 부품들 꺼내오기
      var app = host.Services.GetRequiredService<App>();
      var mainWindow = host.Services.GetRequiredService<MainWindow>();
      var viewModel = host.Services.GetRequiredService<MainViewModel>();

      // 3. 데이터 바인딩(뇌) 연결
      mainWindow.DataContext = viewModel;

      // 4. [스레드 안전성 확보] WPF 앱이 켜진 직후에 백그라운드 호스트 인프라 가동
      app.Activated += async (s, e) =>
      {
        await host.StartAsync();
      };

      // 5. WPF 어플리케이션 가동 (창이 닫힐 때까지 여기서 스레드가 대기함)
      app.Run(mainWindow);
    }
    catch (Exception ex)
    {
      MessageBox.Show($"어플리케이션 구동 실패: {ex.Message}", "오류", MessageBoxButton.OK);
    }
    finally
    {
      // 6. 프로그램 종료 시 안전하게 리소스 해제 (Graceful Shutdown)
      // 비동기 메서드를 동기 context(Main)에서 안전하게 닫기 위해 GetAwaiter()를 사용.
      try { host.StopAsync().GetAwaiter().GetResult(); } catch { }
      host.Dispose();
    }
  }
}