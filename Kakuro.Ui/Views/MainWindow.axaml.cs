using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Kakuro.Ui.Services;
using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Views;

public partial class MainWindow : Window
{
    // The size of a cell as set in CellView.
    private const double CellSize = 44;

    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        // The keys are handled before the controls get them, because Tab and the arrow keys have meanings of their own there.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        Opened += (_, _) => GridScroller.Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        _viewModel?.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = DataContext as MainViewModel;
        _viewModel?.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel?.DialogService = new DialogService(this);
        _viewModel?.FilePickerService = new FilePickerService(this);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_viewModel is null || e.KeyModifiers != KeyModifiers.None)
            return;

        // The boxes for the size need their keys for typing.
        if (FocusManager?.GetFocusedElement() is TextBox)
            return;

        switch (e.Key)
        {
            case Key.Left: _viewModel.MoveSelection(0, -1); break;
            case Key.Right: _viewModel.MoveSelection(0, 1); break;
            case Key.Up: _viewModel.MoveSelection(-1, 0); break;
            case Key.Down: _viewModel.MoveSelection(1, 0); break;
            case Key.B: _viewModel.ToggleSelectedCell(); break;
            case >= Key.D0 and <= Key.D9: _viewModel.TypeDigit(e.Key - Key.D0); break;
            case >= Key.NumPad0 and <= Key.NumPad9: _viewModel.TypeDigit(e.Key - Key.NumPad0); break;
            case Key.Back or Key.Delete: _viewModel.RemoveDigit(); break;
            case Key.Tab: _viewModel.EditNextSum(); break;
            case Key.Enter: _viewModel.Confirm(); break;
            case Key.Escape: _viewModel.CancelEdit(); break;
            default: return;
        }

        e.Handled = true;
    }

    private void OnCellsPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_viewModel is null || (e.Source as StyledElement)?.DataContext is not CellViewModel cell)
            return;

        _viewModel.SelectedCell = cell;
        GridScroller.Focus();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedCell))
            ScrollSelectedCellIntoView();
    }

    private void ScrollSelectedCellIntoView()
    {
        if (_viewModel?.SelectedCell is not { } cell)
            return;

        double left = cell.Column * CellSize;
        double top = cell.Row * CellSize;
        Vector offset = GridScroller.Offset;
        Size viewport = GridScroller.Viewport;

        double x = offset.X;
        if (left < offset.X)
            x = left;
        else if (left + CellSize > offset.X + viewport.Width)
            x = left + CellSize - viewport.Width;

        double y = offset.Y;
        if (top < offset.Y)
            y = top;
        else if (top + CellSize > offset.Y + viewport.Height)
            y = top + CellSize - viewport.Height;

        GridScroller.Offset = new Vector(x, y);
    }
}