using VoidBloat.Core.Reg;

namespace VoidBloat.Core.Tweaks;

/// <summary>
/// The built-in tweak catalogue. Every entry documents what it does and what it costs, and is a set of
/// reversible registry changes. Tweaks are split by <see cref="RiskLevel"/>:
///   Safe     – low risk, recommended for most people;
///   Moderate – real trade-offs, read the consequences;
///   Advanced – can break features (e.g. sign-in, printing, search); for experienced users.
/// None of these touch Windows Defender, the firewall, SmartScreen, UAC or Windows security updates.
/// Deliberately excluded: placebo "FPS tweaks" without measurable effect, and "disable all updates".
/// </summary>
public static class TweakCatalog
{
    private const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    private const string GameBar = @"Software\Microsoft\GameBar";
    private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string ExplorerAdvanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string WindowsUpdatePolicy = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
    private const string Accessibility = @"Control Panel\Accessibility";

    private const TweakCategory Pri = TweakCategory.Privacy, Perf = TweakCategory.Performance, Gam = TweakCategory.Gaming,
        Ui = TweakCategory.Interface, Net = TweakCategory.Network, Svc = TweakCategory.Services, Upd = TweakCategory.Updates;
    private const RiskLevel Safe = RiskLevel.Safe, Mod = RiskLevel.Moderate, Adv = RiskLevel.Advanced;

    public static IReadOnlyList<Tweak> All { get; } = Build();

    public static Tweak? Find(string id) => All.FirstOrDefault(t => t.Id == id);

    private static RegistryChange Cu(string key, string name, RegValue v) => new(RegHive.CurrentUser, key, name, v);
    private static RegistryChange Lm(string key, string name, RegValue v) => new(RegHive.LocalMachine, key, name, v);
    private static RegValue D(int v) => RegValue.DWord(v);
    private static RegValue S(string v) => RegValue.Str(v);

    private static RegistryChange ServiceOff(string service) => new(
        RegHive.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\{service}", "Start", D(4), RequireExistingKey: true);

    private static Tweak T(string id, string name, string description, string consequences,
        TweakCategory category, RiskLevel risk, params RegistryChange[] changes) =>
        new(id, name, description, consequences, category, risk, changes);

    private static List<Tweak> Build() => new()
    {
        // ───────────────────────── Privacy & telemetry ─────────────────────────
        T("privacy.advertising-id", "Disable advertising ID",
            "Stops Windows from giving apps a per-user advertising identifier used to personalise ads.",
            "Ads inside apps become less relevant. Nothing stops working.", Pri, Safe,
            Cu(@"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", D(0))),

        T("privacy.tailored-experiences", "Disable tailored experiences",
            "Prevents Windows from using your diagnostic data to show personalised tips and recommendations.",
            "You will see more generic tips and suggestions.", Pri, Safe,
            Cu(@"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", D(0))),

        T("privacy.app-launch-tracking", "Disable app launch tracking",
            "Stops Windows from tracking which apps you launch in order to improve Start and search results.",
            "The 'Most used' ordering in Start may become less accurate.", Pri, Safe,
            Cu(ExplorerAdvanced, "Start_TrackProgs", D(0))),

        T("privacy.suggested-content", "Disable suggested content and silent app installs",
            "Turns off promoted suggestions in Start and Settings, and stops Windows from silently installing sponsored apps.",
            "No more promotional suggestions. Already installed sponsored apps are not removed (use Debloat for that).", Pri, Safe,
            Cu(ContentDelivery, "SubscribedContent-338388Enabled", D(0)),
            Cu(ContentDelivery, "SubscribedContent-338389Enabled", D(0)),
            Cu(ContentDelivery, "SubscribedContent-338393Enabled", D(0)),
            Cu(ContentDelivery, "SubscribedContent-353694Enabled", D(0)),
            Cu(ContentDelivery, "SubscribedContent-353696Enabled", D(0))),

        T("privacy.consumer-features", "Disable Windows consumer features",
            "Policy that stops Windows from automatically installing promoted apps and showing consumer-oriented content.",
            "Promoted apps are no longer pushed to new user profiles. Requires administrator.", Pri, Safe,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", D(1))),

        T("privacy.lockscreen-ads", "Disable lock-screen tips and ads",
            "Removes 'fun facts', tips and promotional overlays from the lock screen.",
            "The lock screen only shows your chosen picture or slideshow.", Pri, Safe,
            Cu(ContentDelivery, "RotatingLockScreenOverlayEnabled", D(0)),
            Cu(ContentDelivery, "SubscribedContent-338387Enabled", D(0))),

        T("privacy.welcome-prompts", "Disable post-update welcome and 'finish setting up' prompts",
            "Stops the full-screen 'Let's finish setting up your device' and 'Welcome' pages shown after updates.",
            "You will not be nudged to enable Microsoft services after updates.", Pri, Safe,
            Cu(ContentDelivery, "SubscribedContent-310093Enabled", D(0)),
            Cu(@"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", D(0))),

        T("privacy.web-search", "Disable web results in Start search",
            "Start search will only search your PC instead of also sending your queries to Bing.",
            "Start search no longer shows web suggestions.", Pri, Safe,
            Cu(@"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", D(1))),

        T("privacy.cloud-search", "Stop Windows Search using cloud content and location",
            "Policy that prevents Windows Search from querying cloud accounts (Microsoft account, Outlook, OneDrive content) and using your location.",
            "Search results come from this PC only. Requires administrator.", Pri, Safe,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCloudSearch", D(0)),
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowSearchToUseLocation", D(0))),

        T("privacy.feedback-frequency", "Stop feedback prompts",
            "Sets how often Windows asks for feedback to 'never'.",
            "You will no longer see 'How do you like Windows?' pop-ups.", Pri, Safe,
            Cu(@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", D(0))),

        T("privacy.inking-typing", "Disable inking and typing personalization",
            "Stops Windows from collecting your typing and handwriting patterns and contacts to build a personal dictionary.",
            "Autocorrect and predictions rely less on your personal vocabulary.", Pri, Safe,
            Cu(@"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", D(1)),
            Cu(@"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", D(1)),
            Cu(@"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", D(0)),
            Cu(@"Software\Microsoft\Personalization\Settings", "AcceptedPrivacyPolicy", D(0))),

        T("privacy.language-list", "Hide language list from websites",
            "Stops websites from reading your list of installed languages through Windows.",
            "Some sites may no longer auto-select your preferred language. Browser settings still apply.", Pri, Safe,
            Cu(@"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", D(1))),

        T("privacy.speech-online", "Disable online speech recognition",
            "Stops Windows from sending your voice to Microsoft's cloud for speech recognition.",
            "Voice typing and Cortana-style features that need the cloud stop working. Offline dictation still works.", Pri, Safe,
            Cu(@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", D(0))),

        T("privacy.dev-telemetry", "Opt out of PowerShell 7 and .NET CLI telemetry",
            "Sets the official opt-out environment variables for your account so developer tools stop sending usage data.",
            "Applies to new processes after you sign out and back in. No functional impact.", Pri, Safe,
            Cu("Environment", "POWERSHELL_TELEMETRY_OPTOUT", S("1")),
            Cu("Environment", "DOTNET_CLI_TELEMETRY_OPTOUT", S("1"))),

        T("privacy.remote-assistance", "Disable Remote Assistance invitations",
            "Blocks Windows Remote Assistance from accepting incoming help requests (reduces remote attack surface).",
            "You cannot ask someone to remote into this PC through Remote Assistance. Requires administrator.", Pri, Safe,
            Lm(@"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", D(0))),

        T("privacy.activity-history", "Disable activity history",
            "Stops Windows from collecting and syncing your activity history (apps, files, websites) to Microsoft.",
            "Timeline-style 'resume where you left off' features no longer work. Requires administrator.", Pri, Safe,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", D(0)),
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", D(0)),
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", D(0))),

        T("privacy.telemetry-policy", "Reduce diagnostic data to the minimum",
            "Sets the diagnostic data policy to 0. On Windows Home and Pro, Windows treats this as the 'Required' minimum; only Enterprise/Education can reach 'Security'.",
            "Microsoft receives less diagnostic data. Some Insider and feedback features may be unavailable. Requires administrator.", Pri, Mod,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", D(0))),

        T("privacy.location", "Turn off location access system-wide",
            "Denies the global location permission so no app or service can read your location.",
            "Maps, Weather, 'Find my device' and automatic time-zone detection stop using location. You can turn it back on in Settings. Requires administrator.", Pri, Mod,
            Lm(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", S("Deny"))),

        T("privacy.error-reporting", "Disable Windows Error Reporting",
            "Stops Windows from collecting and sending crash reports to Microsoft.",
            "You lose automatic 'solution found' suggestions, and crash data is no longer available to help diagnose problems. Requires administrator.", Pri, Mod,
            Lm(@"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", D(1))),

        T("privacy.recall", "Disable Recall snapshots (Copilot+ PCs)",
            "Policy that turns off the periodic screenshots Windows Recall saves for its searchable timeline.",
            "Recall cannot save snapshots. Has no effect on PCs without Recall. Requires administrator.", Pri, Mod,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", D(1))),

        // ───────────────────────── Performance ─────────────────────────
        T("perf.transparency", "Disable transparency effects",
            "Turns off acrylic/Mica transparency in Windows shell surfaces, which saves some GPU work.",
            "Windows looks flatter. The saving is small on modern hardware but can help on weak GPUs.", Perf, Safe,
            Cu(Personalize, "EnableTransparency", D(0))),

        T("perf.animations", "Disable window and taskbar animations",
            "Removes minimise/maximise and taskbar animations so the interface responds instantly.",
            "The interface feels snappier but less fluid. Sign out and back in to fully apply.", Perf, Safe,
            Cu(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", S("0")),
            Cu(ExplorerAdvanced, "TaskbarAnimations", D(0))),

        T("perf.startup-delay", "Remove the startup-app launch delay",
            "Windows deliberately waits a few seconds after sign-in before launching startup apps. This removes that delay.",
            "Startup apps begin loading immediately, which can make the desktop feel busy for the first moments after sign-in.", Perf, Safe,
            Cu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", D(0))),

        T("perf.menu-delay", "Faster menu display",
            "Reduces the delay before cascading menus open from 400 ms to 100 ms.",
            "Menus open faster; very fast mouse movement may open submenus unintentionally. Sign out and back in to apply.", Perf, Safe,
            Cu(@"Control Panel\Desktop", "MenuShowDelay", S("100"))),

        T("perf.background-apps", "Stop apps running in the background",
            "Policy that forces Store apps not to run in the background, saving CPU, RAM and battery.",
            "Apps will not update live tiles, sync or show notifications until you open them. Requires administrator.", Perf, Mod,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", D(2))),

        T("perf.fast-startup", "Disable Fast Startup",
            "Fast Startup hibernates the kernel on shutdown. Disabling it makes 'Shut down' a full shutdown.",
            "Boot can be a few seconds slower, but updates, driver changes, dual boot and some hardware problems behave more reliably. Requires administrator.", Perf, Mod,
            Lm(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", D(0))),

        T("perf.shutdown-timeouts", "Shorter shutdown timeouts",
            "Lowers how long Windows waits for apps, hung apps and services to close during shutdown (to about 2 seconds).",
            "Shutdown is faster, but an app that is slow to save may be closed before it finishes. Requires administrator.", Perf, Mod,
            Cu(@"Control Panel\Desktop", "WaitToKillAppTimeout", S("2000")),
            Cu(@"Control Panel\Desktop", "HungAppTimeout", S("2000")),
            Lm(@"SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", S("2000"))),

        T("perf.power-throttling", "Disable power throttling",
            "Stops Windows from limiting CPU speed for background processes to save power.",
            "Background tasks run at full speed, which can improve some workloads but costs battery life and adds heat on laptops. Requires administrator.", Perf, Adv,
            Lm(@"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", D(1))),

        // ───────────────────────── Gaming ─────────────────────────
        T("gaming.game-mode", "Make sure Game Mode is enabled",
            "Game Mode asks Windows to prioritise the foreground game and to avoid installing drivers or showing update notifications while you play.",
            "Benefits depend on the game and hardware; do not expect a guaranteed FPS increase.", Gam, Safe,
            Cu(GameBar, "AutoGameModeEnabled", D(1)),
            Cu(GameBar, "AllowAutoGameMode", D(1))),

        T("gaming.game-dvr", "Disable background game recording (Game DVR)",
            "Turns off Xbox Game Bar background capture, which can add GPU and disk overhead on some systems.",
            "Win+Alt+R / 'record that' no longer works. Manual screen capture tools are unaffected.", Gam, Safe,
            Cu(@"System\GameConfigStore", "GameDVR_Enabled", D(0)),
            Cu(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", D(0))),

        T("gaming.game-bar-controller", "Stop the controller button from opening Game Bar",
            "Prevents the Xbox button on a controller from launching Xbox Game Bar.",
            "The Xbox button no longer opens Game Bar. Game Bar can still be opened with Win+G.", Gam, Safe,
            Cu(GameBar, "UseNexusForGameBarEnabled", D(0))),

        T("gaming.pointer-precision", "Disable pointer acceleration",
            "Turns off 'Enhance pointer precision' so mouse movement is 1:1 with hand movement, which gives consistent aim in shooters.",
            "The cursor feels slower on quick flicks on the desktop until you adjust the pointer speed. Sign out and back in to apply.", Gam, Safe,
            Cu(@"Control Panel\Mouse", "MouseSpeed", S("0")),
            Cu(@"Control Panel\Mouse", "MouseThreshold1", S("0")),
            Cu(@"Control Panel\Mouse", "MouseThreshold2", S("0"))),

        T("gaming.sticky-keys", "Disable Sticky/Filter/Toggle Keys shortcut pop-ups",
            "Stops the accessibility dialogs that appear when you press Shift 5 times or hold keys, which can minimise a game.",
            "The keyboard shortcuts for these accessibility features no longer trigger. The features can still be enabled in Settings.", Gam, Safe,
            Cu(Accessibility + @"\StickyKeys", "Flags", S("506")),
            Cu(Accessibility + @"\Keyboard Response", "Flags", S("122")),
            Cu(Accessibility + @"\ToggleKeys", "Flags", S("58"))),

        T("gaming.hags", "Enable hardware-accelerated GPU scheduling",
            "Lets the GPU manage its own video memory scheduling instead of Windows. Needs a supported GPU and driver.",
            "Benefit varies from none to small; some games or drivers become less stable. Restart required. If you see glitches, undo it.", Gam, Adv,
            Lm(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", D(2))),

        // ───────────────────────── Interface & behavior ─────────────────────────
        T("ui.file-extensions", "Show file extensions",
            "Always shows extensions such as .exe or .pdf in File Explorer. Also helps spot disguised malware like 'invoice.pdf.exe'.",
            "File names look longer. Rename carefully so you do not change an extension by accident.", Ui, Safe,
            Cu(ExplorerAdvanced, "HideFileExt", D(0))),

        T("ui.hidden-files", "Show hidden files and folders",
            "Makes hidden files and folders visible in File Explorer.",
            "You will see system-related folders such as AppData. Protected operating-system files stay hidden.", Ui, Safe,
            Cu(ExplorerAdvanced, "Hidden", D(1))),

        T("ui.explorer-this-pc", "Open File Explorer to 'This PC'",
            "File Explorer starts at your drives instead of Home / Quick access.",
            "Recent and pinned items are one click further away.", Ui, Safe,
            Cu(ExplorerAdvanced, "LaunchTo", D(1))),

        T("ui.hide-search-box", "Hide the taskbar search box",
            "Removes the search box or icon from the taskbar. Search still opens with Win+S or by typing in Start.",
            "One less button on the taskbar.", Ui, Safe,
            Cu(@"Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", D(0))),

        T("ui.hide-task-view", "Hide the Task View button",
            "Removes the Task View button from the taskbar. Win+Tab still works.",
            "One less button on the taskbar.", Ui, Safe,
            Cu(ExplorerAdvanced, "ShowTaskViewButton", D(0))),

        T("ui.start-recommendations", "Hide recommendations in Start",
            "Hides the 'Recommended' content (recent files and suggestions) and account notifications in the Windows 11 Start menu.",
            "Start shows less. Has no effect on Windows 10 or older Windows 11 builds.", Ui, Safe,
            Cu(ExplorerAdvanced, "Start_IrisRecommendations", D(0)),
            Cu(ExplorerAdvanced, "Start_AccountNotifications", D(0))),

        T("ui.dark-mode", "Use dark mode for apps and Windows",
            "Switches Windows and supporting apps to the dark theme.",
            "A purely visual change; you can switch back any time.", Ui, Safe,
            Cu(Personalize, "AppsUseLightTheme", D(0)),
            Cu(Personalize, "SystemUsesLightTheme", D(0))),

        T("ui.disable-autoplay", "Disable AutoPlay",
            "Stops Windows from automatically opening or running content when you plug in a USB drive or insert media.",
            "You open removable drives manually. Reduces the risk of USB-borne malware.", Ui, Safe,
            Cu(@"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay", D(1))),

        T("ui.long-paths", "Enable long file paths",
            "Lets Win32 apps that support it use paths longer than 260 characters.",
            "No downside for apps that do not support it. Requires administrator.", Ui, Safe,
            Lm(@"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", D(1))),

        // ───────────────────────── Network ─────────────────────────
        T("network.prefer-ipv4", "Prefer IPv4 over IPv6",
            "Changes the address-selection order so IPv4 is tried before IPv6. IPv6 stays enabled.",
            "Can fix slow connections on networks with broken IPv6. Microsoft recommends leaving IPv6 enabled, which this does. Restart required. Requires administrator.", Net, Mod,
            Lm(@"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", D(32))),

        // ───────────────────────── Services (Start = Disabled, applied after restart) ─────────────────────────
        T("services.diagtrack", "Disable 'Connected User Experiences and Telemetry' service",
            "Disables the DiagTrack service that collects and uploads diagnostic data.",
            "Takes effect after a restart. Windows Error Reporting and some feedback tools may stop reporting. Requires administrator.", Svc, Mod,
            ServiceOff("DiagTrack")),

        T("services.dmwappush", "Disable WAP Push Message Routing service",
            "Disables a telemetry-related service that routes push messages (used by some diagnostics and mobile features).",
            "Takes effect after a restart. Only matters for devices with mobile data features. Requires administrator.", Svc, Mod,
            ServiceOff("dmwappushservice")),

        T("services.maps", "Disable Downloaded Maps Manager",
            "Disables the service that updates offline maps in the background.",
            "Offline maps are no longer updated. Takes effect after a restart. Requires administrator.", Svc, Safe,
            ServiceOff("MapsBroker")),

        T("services.retail-demo", "Disable Retail Demo service",
            "Disables the service used by store demo PCs.",
            "No effect on normal PCs. Takes effect after a restart. Requires administrator.", Svc, Safe,
            ServiceOff("RetailDemo")),

        T("services.fax", "Disable Fax service",
            "Disables the legacy Fax service (only present when the Fax feature is installed).",
            "You cannot send or receive faxes. Takes effect after a restart. Requires administrator.", Svc, Safe,
            ServiceOff("Fax")),

        T("services.xbox-live", "Disable Xbox Live services",
            "Disables Xbox Live Auth Manager, Game Save and Networking services.",
            "Xbox / Game Pass sign-in, cloud saves and many Microsoft Store games (e.g. Minecraft launcher) stop working. Only for PCs that never use them. Takes effect after a restart. Requires administrator.", Svc, Adv,
            ServiceOff("XblAuthManager"), ServiceOff("XblGameSave"), ServiceOff("XboxNetApiSvc")),

        T("services.print-spooler", "Disable Print Spooler",
            "Disables the service that manages printing. Reduces attack surface on PCs that never print.",
            "All printing stops, including 'Microsoft Print to PDF'. Takes effect after a restart. Requires administrator.", Svc, Adv,
            ServiceOff("Spooler")),

        T("services.windows-search", "Disable Windows Search indexing",
            "Disables the indexer that powers fast search in Start and File Explorer. Can reduce disk and CPU use on weak hardware.",
            "Start and Explorer search become slow or incomplete, and Outlook search may break. Takes effect after a restart. Requires administrator.", Svc, Adv,
            ServiceOff("WSearch")),

        // ───────────────────────── Windows Update ─────────────────────────
        T("updates.delivery-optimization", "Stop sharing updates with other PCs",
            "Sets Delivery Optimization to download from Microsoft only, so your PC does not upload updates to other computers.",
            "Saves upload bandwidth. Updates still download normally. Requires administrator.", Upd, Safe,
            Lm(@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", D(0))),

        T("updates.no-auto-reboot", "No automatic restart while you are signed in",
            "Prevents Windows from restarting by itself to finish updates while someone is signed in.",
            "Updates stay pending until you restart; restart regularly so they actually get installed. Requires administrator.", Upd, Safe,
            Lm(WindowsUpdatePolicy + @"\AU", "NoAutoRebootWithLoggedOnUsers", D(1))),

        T("updates.exclude-drivers", "Exclude drivers from Windows Update quality updates",
            "Stops Windows Update from automatically replacing hardware drivers. Useful if a generic driver overwrote your GPU or chipset driver.",
            "You must update drivers yourself (manufacturer websites). Security updates are still delivered. Requires administrator.", Upd, Mod,
            Lm(WindowsUpdatePolicy, "ExcludeWUDriversInQualityUpdate", D(1))),

        T("updates.delay-feature-updates", "Security-focused update schedule",
            "Delays feature updates by 365 days and quality (security) updates by 4 days, so faulty patches are usually caught before they reach you.",
            "New Windows features arrive up to a year later and security patches 4 days later than normal. Ignored on PCs managed by an organisation. Requires administrator.", Upd, Mod,
            Lm(WindowsUpdatePolicy, "DeferFeatureUpdates", D(1)),
            Lm(WindowsUpdatePolicy, "DeferFeatureUpdatesPeriodInDays", D(365)),
            Lm(WindowsUpdatePolicy, "DeferQualityUpdates", D(1)),
            Lm(WindowsUpdatePolicy, "DeferQualityUpdatesPeriodInDays", D(4))),
    };
}
