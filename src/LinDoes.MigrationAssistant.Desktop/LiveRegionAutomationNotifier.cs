using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Threading;

namespace LinDoes.MigrationAssistant.Desktop;

internal sealed class LiveRegionAutomationNotifier
{
    private readonly Action<AutomationPeer> raiseLiveRegionChanged;

    public LiveRegionAutomationNotifier() : this(
        static peer => peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged))
    {
    }

    internal LiveRegionAutomationNotifier(Action<AutomationPeer> raiseLiveRegionChanged) =>
        this.raiseLiveRegionChanged = raiseLiveRegionChanged ?? throw new ArgumentNullException(nameof(raiseLiveRegionChanged));

    internal event Action<FrameworkElement>? NotificationRaised;

    public async Task NotifyAsync(FrameworkElement liveRegion)
    {
        ArgumentNullException.ThrowIfNull(liveRegion);
        await liveRegion.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.DataBind);
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(liveRegion)
            ?? new FrameworkElementAutomationPeer(liveRegion);
        raiseLiveRegionChanged(peer);
        NotificationRaised?.Invoke(liveRegion);
    }
}
