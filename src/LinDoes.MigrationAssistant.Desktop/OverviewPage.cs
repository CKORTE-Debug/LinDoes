using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using LinDoes.MigrationAssistant.Application;

namespace LinDoes.MigrationAssistant.Desktop;

/// <summary>
/// Overview / migration summary page. Built in code rather than XAML so that it carries no markup
/// namespace declarations. All content is bound to <see cref="OverviewPageViewModel"/>.
/// </summary>
internal sealed class OverviewPage : UserControl
{
    private readonly OverviewPageViewModel viewModel;
    private readonly IReportExportTarget exportTarget;

    public OverviewPage(OverviewPageViewModel viewModel, IReportExportTarget? exportTarget = null)
    {
        this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        this.exportTarget = exportTarget ?? new FileDialogReportExportTarget();
        DataContext = viewModel;

        Heading = new TextBlock { Text = "Overview", FontSize = 28, FontWeight = FontWeights.SemiBold, Focusable = true };
        AutomationProperties.SetName(Heading, "Overview page");

        TextBlock description = new()
        {
            Text = "Read-only summary of the Games, Hardware, and Windows Readiness reports. This is an index into the evidence, not a score or a promise that migration will work.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0)
        };

        ScanAllButton = new Button { Content = "Scan all again", Padding = new Thickness(12, 4, 12, 4) };
        ScanAllButton.SetBinding(IsEnabledProperty, new Binding(nameof(OverviewPageViewModel.CanScanAll)) { Mode = BindingMode.OneWay });
        AutomationProperties.SetName(ScanAllButton, "Scan games, hardware, and Windows readiness again");
        ScanAllButton.Click += async (_, _) => await this.viewModel.ScanAllAsync();

        ExportButton = new Button { Content = "Export report…", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(8, 0, 0, 0) };
        ExportButton.SetBinding(IsEnabledProperty, new Binding(nameof(OverviewPageViewModel.CanExport)) { Mode = BindingMode.OneWay });
        AutomationProperties.SetName(ExportButton, "Export the report as a Markdown file");
        AutomationProperties.SetHelpText(ExportButton, "Saves only what these pages show, to a location you choose. Nothing is uploaded.");
        ExportButton.Click += (_, _) => this.viewModel.Export(this.exportTarget, DateTimeOffset.Now);

        StackPanel actions = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        actions.Children.Add(ScanAllButton);
        actions.Children.Add(ExportButton);

        Grid header = new();
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        StackPanel titles = new();
        titles.Children.Add(Heading);
        titles.Children.Add(description);
        header.Children.Add(titles);
        Grid.SetColumn(actions, 1);
        header.Children.Add(actions);

        ExportStatusLiveRegion = BoundText(nameof(OverviewPageViewModel.ExportStatusText));
        AutomationProperties.SetLiveSetting(ExportStatusLiveRegion, AutomationLiveSetting.Polite);
        AutomationProperties.SetName(ExportStatusLiveRegion, "Export status");

        HeadingStateLiveRegion = new TextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 4) };
        HeadingStateLiveRegion.SetBinding(TextBlock.TextProperty, new Binding(nameof(OverviewPageViewModel.HeadingText)) { Mode = BindingMode.OneWay });
        AutomationProperties.SetLiveSetting(HeadingStateLiveRegion, AutomationLiveSetting.Polite);
        AutomationProperties.SetName(HeadingStateLiveRegion, "Overview summary updates");

        StackPanel status = new() { Margin = new Thickness(0, 0, 0, 8) };
        status.Children.Add(BoundText(nameof(OverviewPageViewModel.GamesStatusText)));
        status.Children.Add(BoundText(nameof(OverviewPageViewModel.HardwareStatusText)));
        status.Children.Add(BoundText(nameof(OverviewPageViewModel.ReadinessStatusText)));

        AttentionList = CreateList("Important attention items", 260, CreateAttentionTemplate());
        AttentionList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(OverviewPageViewModel.AttentionItems)) { Mode = BindingMode.OneWay });

        CoverageHeading = SectionHeading("Coverage and source health");
        CoverageList = CreateList("Coverage and source health items", 260, CreateCoverageTemplate());
        CoverageList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(OverviewPageViewModel.CoverageItems)) { Mode = BindingMode.OneWay });

        SummaryCards = new ItemsControl { Focusable = false, ItemTemplate = CreateCardTemplate() };
        SummaryCards.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
        SummaryCards.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(OverviewPageViewModel.Cards)) { Mode = BindingMode.OneWay });
        AutomationProperties.SetName(SummaryCards, "Report summary cards");

        StackPanel body = new();
        body.Children.Add(ExportStatusLiveRegion);
        body.Children.Add(HeadingStateLiveRegion);
        body.Children.Add(status);
        body.Children.Add(SectionHeading("Important attention"));
        body.Children.Add(BoundText(nameof(OverviewPageViewModel.AttentionSummaryText)));
        body.Children.Add(AttentionList);
        body.Children.Add(CoverageHeading);
        body.Children.Add(BoundText(nameof(OverviewPageViewModel.CoverageSummaryText)));
        body.Children.Add(CoverageList);
        body.Children.Add(SectionHeading("Summary"));
        body.Children.Add(SummaryCards);

        ScrollViewer scroller = new()
        {
            Content = body,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Margin = new Thickness(0, 8, 0, 0)
        };

        DockPanel root = new() { Margin = new Thickness(20) };
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        root.Children.Add(scroller);
        Content = root;
    }

    public TextBlock Heading { get; }
    public TextBlock HeadingStateLiveRegion { get; }
    public TextBlock ExportStatusLiveRegion { get; }
    public TextBlock CoverageHeading { get; }
    public Button ScanAllButton { get; }
    public Button ExportButton { get; }
    public ListBox AttentionList { get; }
    public ListBox CoverageList { get; }
    public ItemsControl SummaryCards { get; }

    private static TextBlock BoundText(string path)
    {
        TextBlock text = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
        text.SetBinding(TextBlock.TextProperty, new Binding(path) { Mode = BindingMode.OneWay });
        return text;
    }

    private static TextBlock SectionHeading(string text)
    {
        TextBlock heading = new() { Text = text, FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 4), Focusable = true };
        AutomationProperties.SetName(heading, text);
        return heading;
    }

    private static ListBox CreateList(string automationName, double maxHeight, DataTemplate template)
    {
        ListBox list = new() { MaxHeight = maxHeight, ItemTemplate = template, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        ScrollViewer.SetCanContentScroll(list, true);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        KeyboardNavigation.SetTabNavigation(list, KeyboardNavigationMode.Continue);
        list.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
        Style container = new(typeof(ListBoxItem));
        container.Setters.Add(new Setter(AutomationProperties.NameProperty, new Binding("AutomationName") { Mode = BindingMode.OneWay }));
        list.ItemContainerStyle = container;
        AutomationProperties.SetName(list, automationName);
        return list;
    }

    private DataTemplate CreateAttentionTemplate()
    {
        FrameworkElementFactory button = new(typeof(Button));
        button.SetValue(HorizontalContentAlignmentProperty, HorizontalAlignment.Left);
        button.SetValue(PaddingProperty, new Thickness(8, 4, 8, 4));
        button.SetBinding(AutomationProperties.NameProperty, new Binding(nameof(OverviewAttentionItem.AutomationName)) { Mode = BindingMode.OneWay });
        button.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(AttentionItem_Click));
        FrameworkElementFactory text = new(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new Binding(nameof(OverviewAttentionItem.Text)) { Mode = BindingMode.OneWay });
        text.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        button.AppendChild(text);
        return new DataTemplate { VisualTree = button };
    }

    private static DataTemplate CreateCoverageTemplate()
    {
        FrameworkElementFactory text = new(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new Binding(nameof(OverviewCoverageItem.Text)) { Mode = BindingMode.OneWay });
        text.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        text.SetValue(MarginProperty, new Thickness(4, 2, 4, 2));
        return new DataTemplate { VisualTree = text };
    }

    private DataTemplate CreateCardTemplate()
    {
        FrameworkElementFactory button = new(typeof(Button));
        button.SetValue(WidthProperty, 240.0);
        button.SetValue(MarginProperty, new Thickness(0, 0, 8, 8));
        button.SetValue(PaddingProperty, new Thickness(10));
        button.SetValue(HorizontalContentAlignmentProperty, HorizontalAlignment.Left);
        button.SetValue(VerticalContentAlignmentProperty, VerticalAlignment.Top);
        button.SetBinding(AutomationProperties.NameProperty, new Binding(nameof(OverviewSummaryCard.AutomationName)) { Mode = BindingMode.OneWay });
        button.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(Card_Click));
        FrameworkElementFactory stack = new(typeof(StackPanel));
        FrameworkElementFactory title = new(typeof(TextBlock));
        title.SetBinding(TextBlock.TextProperty, new Binding(nameof(OverviewSummaryCard.Title)) { Mode = BindingMode.OneWay });
        title.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        title.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        FrameworkElementFactory lines = new(typeof(TextBlock));
        lines.SetBinding(TextBlock.TextProperty, new Binding(nameof(OverviewSummaryCard.Text)) { Mode = BindingMode.OneWay });
        lines.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        stack.AppendChild(title);
        stack.AppendChild(lines);
        button.AppendChild(stack);
        return new DataTemplate { VisualTree = button };
    }

    private void AttentionItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: OverviewAttentionItem item })
        {
            viewModel.RequestNavigation(item.Target);
        }
    }

    private void Card_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: OverviewSummaryCard card })
        {
            viewModel.RequestNavigation(card.Target);
        }
    }
}
