using System.Windows;
using GameWheel.Core;

namespace GameWheelApp;

public partial class AppearanceWindow : Window
{
    public LayoutSettings Options { get; private set; }

    public AppearanceWindow(LauncherViewModel labels, LayoutSettings options)
    {
        InitializeComponent();
        DataContext = labels;
        Options = options;
        Loaded += (_, _) => Display(Options);
    }

    private void ResetOptions(object sender, RoutedEventArgs e) => Display(new LayoutSettings());

    private void Display(LayoutSettings value)
    {
        PanelSizeBox.SelectedIndex = (int)value.PanelSize;
        PositionBox.SelectedIndex = (int)value.Placement;
        IconSizeBox.SelectedIndex = (int)value.IconSize;
        TextSizeBox.SelectedIndex = (int)value.TextSize;
        BackgroundBox.SelectedIndex = (int)value.Background;
        ReachBox.SelectedIndex = (int)value.WheelReach;
        Contrast.IsChecked = value.HighContrast;
        Groups.IsChecked = value.Grouped;
        ConfirmBox.SelectedIndex = (int)value.Confirm;
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        Options = Options with
        {
            PanelSize = (Scale)PanelSizeBox.SelectedIndex,
            Placement = (PanelPlacement)PositionBox.SelectedIndex,
            IconSize = (Scale)IconSizeBox.SelectedIndex,
            TextSize = (Scale)TextSizeBox.SelectedIndex,
            Background = (OpacityLevel)BackgroundBox.SelectedIndex,
            WheelReach = (Scale)ReachBox.SelectedIndex,
            HighContrast = Contrast.IsChecked == true,
            Grouped = Groups.IsChecked == true,
            Confirm = (Confirmation)ConfirmBox.SelectedIndex
        };
        DialogResult = true;
    }
}
