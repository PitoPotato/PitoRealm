using CommunityToolkit.WinUI.Notifications;

namespace PitoRealm.Desktop.Daily;

/// <summary>What a notification button does. The id travels through Windows and comes back on a click.</summary>
internal enum NotificationAction
{
    OpenCity,
    OpenStudy,
    OpenTimer,
    ResumeStudy,
    SaveAndEnd
}

/// <summary>
/// Windows toast notifications with buttons. Falls back to the tray balloon when toasts are unavailable, and always
/// uses the balloon for an isolated home (automated tests), which must not register anything for the current user.
/// </summary>
internal sealed class Notifier : IDisposable
{
    private const string ActionKey = "action";
    private readonly Action<string, string> balloon;
    private readonly Action<NotificationAction> activated;
    private bool toasts;

    /// <param name="activated">Runs on a background thread when the player clicks a toast or one of its buttons.</param>
    public Notifier(bool useToasts, Action<string, string> balloon, Action<NotificationAction> activated)
    {
        this.balloon = balloon;
        this.activated = activated;
        if (!useToasts)
            return;
        try
        {
            ToastNotificationManagerCompat.OnActivated += OnActivated;
            toasts = true;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            toasts = false;
        }
    }

    /// <summary>Windows starts PitoRealm with this argument when a toast is clicked while the app is closed.</summary>
    public const string ActivationArgument = "-ToastActivated";

    public static (string Label, NotificationAction Action) Button(string label, NotificationAction action) => (label, action);

    /// <param name="click">What a click on the toast body does.</param>
    public void Show(string title, string message, NotificationAction click, params (string Label, NotificationAction Action)[] buttons)
    {
        if (toasts)
        {
            try
            {
                var content = new ToastContentBuilder()
                    .AddArgument(ActionKey, click.ToString())
                    .AddText(title)
                    .AddText(message);
                foreach ((string label, NotificationAction action) in buttons.Take(5))
                    content.AddButton(new ToastButton().SetContent(label).AddArgument(ActionKey, action.ToString()));
                content.Show();
                return;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // Notifications can be blocked by policy or missing on stripped-down Windows editions.
                toasts = false;
            }
        }
        balloon(title, message);
    }

    private void OnActivated(ToastNotificationActivatedEventArgsCompat args)
    {
        try
        {
            if (ToastArguments.Parse(args.Argument).TryGetValue(ActionKey, out string? value) &&
                Enum.TryParse(value, out NotificationAction action))
                activated(action);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // An old toast from another version; there is nothing to act on.
        }
    }

    public void Dispose()
    {
        if (!toasts)
            return;
        toasts = false;
        try
        {
            ToastNotificationManagerCompat.OnActivated -= OnActivated;
            // Buttons such as Resume study only make sense while this run of the app is alive.
            ToastNotificationManagerCompat.History.Clear();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
        }
    }
}
