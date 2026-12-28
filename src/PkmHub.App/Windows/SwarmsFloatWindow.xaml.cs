using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using PkmHub.App.Discord;

namespace PkmHub.App.Windows;

/// <summary>
/// The Event's callouts in a small floating window, fed by the same model as
/// the Event tab, so both show the same list at the same moment.
/// </summary>
public partial class SwarmsFloatWindow : Window
{
    private readonly SwarmsViewModel _swarms;

    public SwarmsFloatWindow(SwarmsViewModel swarms)
    {
        ArgumentNullException.ThrowIfNull(swarms);
        _swarms = swarms;
        InitializeComponent();
        DataContext = swarms;

        // Back where the player left it, if that is still on a screen.
        if (swarms.FloatPlacement is { } placed && IsOnScreen(placed))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = placed.Left;
            Top = placed.Top;
            Width = Math.Max(MinWidth, placed.Width);
            Height = Math.Max(MinHeight, placed.Height);
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        LocationChanged += (_, _) => Remember();
        SizeChanged += (_, _) => Remember();
    }

    /// <summary>Set before closing on quit: the window comes back at the next launch.</summary>
    public bool ClosingWithApp { get; set; }

    private void Remember()
    {
        if (IsLoaded && WindowState == WindowState.Normal)
        {
            _swarms.FloatPlacement = new Rect(Left, Top, ActualWidth, ActualHeight);
        }
    }

    private void OnBarDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            // Returns once the button is let go: the place is written then.
            DragMove();
            Remember();
            _swarms.SaveFloat();
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnCornerDrag(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
    }

    private void OnCornerDone(object sender, DragCompletedEventArgs e)
    {
        Remember();
        _swarms.SaveFloat();
    }

    protected override void OnClosed(EventArgs e)
    {
        Remember();

        // Closed by the player only: closed with the application, it is
        // open again at the next launch.
        if (!ClosingWithApp && !(Application.Current is App { IsQuitting: true }) && !Dispatcher.HasShutdownStarted)
        {
            _swarms.FloatOpen = false;
        }

        _swarms.SaveFloat();

        base.OnClosed(e);
    }

    /// <summary>At least a corner of the bar within the screens, to be grabbed again.</summary>
    private static bool IsOnScreen(Rect placed) =>
        placed.Width > 0
        && placed.Height > 0
        && placed.Left + 80 > SystemParameters.VirtualScreenLeft
        && placed.Left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 80
        && placed.Top >= SystemParameters.VirtualScreenTop - 10
        && placed.Top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 40;
}
