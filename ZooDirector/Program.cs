using Avalonia;
using Avalonia.Controls.ApplicationLifetimes; //назначить главное окно и определить, когда приложение завершится.
using Avalonia.Themes.Fluent; //оформление кнопок и других элементов окна.

namespace ZooDirector;

internal static class Program
{
    [STAThread] //необходим для некоторых оконных механизмов Windows, например системных диалогов и буфера обмена.
    public static void Main(string[] args) => AppBuilder.Configure<ZooApp>()
        .UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime(args);
}

public sealed class ZooApp : Application
{
    public override void Initialize()
    {
        Name = "Директор зоопарка";
        Styles.Add(new FluentTheme());
    }
    //Этот метод создаёт главное окно игры после начальной настройки Avalonia.
    public override void OnFrameworkInitializationCompleted() //Avalonia вызывает этот метод, когда её начальная настройка завершена.
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) //приложение запущено в режиме обычной настольной программы?
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
