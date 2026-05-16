using System.Windows;
using System.Windows.Threading;

namespace TempControl.Views;

public partial class RunDialogWindow : Window
{
    public string FileName { get; private set; } = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
    public int IntervalSeconds { get; private set; } = 60;

    private readonly DispatcherTimer _countdown = new();
    private int _remaining = 15;

    public RunDialogWindow()
    {
        InitializeComponent();
        FileNameBox.Text = FileName;
        IntervalBox.Text = IntervalSeconds.ToString();
        UpdateCountdownText();

        _countdown.Interval = TimeSpan.FromSeconds(1);
        _countdown.Tick += OnCountdownTick;
        _countdown.Start();
    }

    private void OnCountdownTick(object? sender, EventArgs e)
    {
        _remaining--;
        UpdateCountdownText();
        if (_remaining <= 0)
            AutoStart();
    }

    private void UpdateCountdownText()
        => CountdownText.Text = $"Auto-starts with default name in {_remaining}s";

    private void AutoStart()
    {
        _countdown.Stop();
        // Use datetime name if field is empty
        if (string.IsNullOrWhiteSpace(FileNameBox.Text))
            FileNameBox.Text = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        Commit();
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        _countdown.Stop();
        Commit();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _countdown.Stop();
        DialogResult = false;
    }

    private void Commit()
    {
        FileName = string.IsNullOrWhiteSpace(FileNameBox.Text)
            ? DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")
            : FileNameBox.Text.Trim();

        IntervalSeconds = int.TryParse(IntervalBox.Text, out var iv) && iv > 0 ? iv : 60;
        DialogResult = true;
    }
}
