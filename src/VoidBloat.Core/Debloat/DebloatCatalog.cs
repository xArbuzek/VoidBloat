using System.Text.RegularExpressions;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.Core.Debloat;

/// <summary>
/// Allow-list of removable preinstalled apps plus a hard protected list.
/// VoidBloat never offers anything that is not in <see cref="All"/>, and refuses anything matching <see cref="IsProtected"/>.
/// </summary>
public static class DebloatCatalog
{
    private static readonly string[] ProtectedPatterns =
    {
        "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.DesktopAppInstaller", "Microsoft.SecHealthUI",
        "Microsoft.Windows.*", "MicrosoftWindows.*", "Windows.*", "Microsoft.UI.Xaml*", "Microsoft.VCLibs*", "Microsoft.NET.*",
        "Microsoft.WindowsAppRuntime*", "WindowsAppRuntime*", "Microsoft.AAD.BrokerPlugin", "Microsoft.AccountsControl",
        "Microsoft.LockApp", "Microsoft.Edge*", "Microsoft.MicrosoftEdge*", "Microsoft.WebpImageExtension",
        "Microsoft.VP9VideoExtensions", "Microsoft.HEIFImageExtension", "Microsoft.WebMediaExtensions",
        "NVIDIACorp.*", "RealtekSemiconductorCorp.*", "AdvancedMicroDevicesInc*", "AMDRadeonSoftware*", "IntelGraphicsExperience*",
    };

    public static IReadOnlyList<DebloatApp> All { get; } = Build();

    public static bool IsProtected(string packageName) => ProtectedPatterns.Any(p => WildcardMatch(p, packageName));

    /// <summary>Returns the catalogue entry for an installed package name, or null if it is unknown or protected.</summary>
    public static DebloatApp? Find(string packageName) =>
        IsProtected(packageName) ? null : All.FirstOrDefault(a => WildcardMatch(a.PackagePattern, packageName));

    public static bool WildcardMatch(string pattern, string text) =>
        Regex.IsMatch(text, "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);

    private static DebloatApp A(string pattern, string name, string category, RiskLevel risk, string description, string consequences) =>
        new(name, pattern, category, risk, description, consequences);

    private static List<DebloatApp> Build()
    {
        const string ms = "Microsoft apps", comm = "Communication", media = "Media", xbox = "Xbox & gaming",
                     legacy = "Legacy & 3D", promo = "Promotional & third-party";
        const RiskLevel S = RiskLevel.Safe, M = RiskLevel.Moderate, X = RiskLevel.Advanced;

        return new List<DebloatApp>
        {
            A("Microsoft.BingNews", "News", ms, S, "News feed app.", "None. Use a browser or another news app."),
            A("Microsoft.BingWeather", "Weather", ms, S, "Weather app (also feeds some widgets).", "The Weather app and its widget data source disappear."),
            A("Microsoft.GetHelp", "Get Help", ms, S, "Microsoft support contact app.", "None. Support is still available on the web."),
            A("Microsoft.Getstarted", "Tips", ms, S, "Windows tips and onboarding.", "None."),
            A("Microsoft.MicrosoftOfficeHub", "Microsoft 365 (Office) hub", ms, S, "Launcher/ad hub for Microsoft 365.", "Installed Office apps keep working."),
            A("Microsoft.MicrosoftSolitaireCollection", "Solitaire Collection", ms, S, "Ad-supported card games.", "Game progress stored locally is lost."),
            A("Microsoft.WindowsFeedbackHub", "Feedback Hub", ms, S, "Send feedback to Microsoft / Insider program.", "You cannot send feedback or use some Insider features."),
            A("Microsoft.WindowsMaps", "Maps", ms, S, "Offline maps app.", "Offline maps downloaded in the app become unavailable."),
            A("Microsoft.People", "People", ms, S, "Contacts app.", "Contact integration in Mail/Calendar may stop working."),
            A("Microsoft.Todos", "Microsoft To Do", ms, S, "Task list app.", "Your tasks stay in your Microsoft account; use the web version."),
            A("Microsoft.PowerAutomateDesktop", "Power Automate", ms, M, "Desktop automation tool.", "Any flows you created locally stop running."),
            A("Microsoft.MicrosoftStickyNotes", "Sticky Notes", ms, M, "Sticky notes on the desktop.", "Local notes are removed with the app. Back them up or sync them first."),
            A("Microsoft.WindowsAlarms", "Clock (alarms, timers)", ms, M, "Alarms, timers and focus sessions.", "No built-in alarms or timers anymore."),
            A("Microsoft.WindowsSoundRecorder", "Sound Recorder", ms, S, "Simple audio recorder.", "Existing recordings are kept in Documents."),
            A("Microsoft.549981C3F5F10", "Cortana", ms, S, "Legacy voice assistant app.", "None on current Windows builds."),
            A("Microsoft.Copilot", "Microsoft Copilot app", ms, S, "AI assistant app.", "The Copilot app is gone; the web version still works."),

            A("Microsoft.SkypeApp", "Skype", comm, S, "Consumer Skype app.", "Chat history stays in your Microsoft account."),
            A("MicrosoftTeams", "Microsoft Teams (built-in chat)", comm, S, "Consumer Teams chat integration.", "The taskbar Chat button stops working."),
            A("MSTeams", "Microsoft Teams (new)", comm, M, "New Teams client preinstalled by Windows.", "Work or school Teams users should reinstall it from Microsoft."),
            A("microsoft.windowscommunicationsapps", "Mail and Calendar", comm, M, "Legacy Mail and Calendar apps.", "Use another mail client first so you do not lose access to your mail."),
            A("Microsoft.OutlookForWindows", "Outlook (new)", comm, M, "New Outlook for Windows.", "Classic Outlook from Microsoft 365 is not affected."),
            A("Microsoft.YourPhone", "Phone Link", comm, S, "Connects your phone to your PC.", "Notification/photo mirroring from your phone stops."),

            A("Microsoft.ZuneVideo", "Movies & TV", media, S, "Video player and store.", "Use another video player such as VLC."),
            A("Microsoft.ZuneMusic", "Media Player", media, M, "Default music player on current Windows (formerly Groove).", "Windows loses its default audio player; install another one first."),
            A("Clipchamp.Clipchamp", "Clipchamp", media, S, "Video editor.", "No built-in video editor."),

            A("Microsoft.XboxGamingOverlay", "Xbox Game Bar", xbox, M, "Overlay opened with Win+G.", "Win+G overlay and game capture stop working."),
            A("Microsoft.XboxGameOverlay", "Xbox Game Overlay", xbox, M, "Part of Game Bar.", "Part of Game Bar stops working."),
            A("Microsoft.XboxSpeechToTextOverlay", "Xbox speech-to-text overlay", xbox, S, "Voice-to-text for Xbox chat.", "None unless you use Xbox voice chat transcription."),
            A("Microsoft.Xbox.TCUI", "Xbox Live in-game UI", xbox, M, "UI used by some games for Xbox Live features.", "Some games lose Xbox sign-in dialogs."),
            A("Microsoft.GamingApp", "Xbox app", xbox, M, "Xbox / Game Pass PC app.", "You cannot install Game Pass games until you reinstall it."),
            A("Microsoft.XboxIdentityProvider", "Xbox Identity Provider", xbox, X, "Handles Xbox sign-in for games and apps.", "Many Microsoft Store and Game Pass games (e.g. Minecraft launcher) can no longer sign in. Remove only if you never use them."),

            A("Microsoft.MixedReality.Portal", "Mixed Reality Portal", legacy, S, "Windows Mixed Reality headset app.", "Windows Mixed Reality headsets stop working."),
            A("Microsoft.Microsoft3DViewer", "3D Viewer", legacy, S, "3D model viewer.", "No built-in .glb/.fbx viewer."),
            A("Microsoft.Print3D", "Print 3D", legacy, S, "3D printing app.", "None for most people."),
            A("Microsoft.3DBuilder", "3D Builder", legacy, S, "Legacy 3D modelling app.", "None for most people."),
            A("Microsoft.OneConnect", "Mobile Plans", legacy, S, "Mobile plans app.", "Only matters for cellular PCs."),
            A("Microsoft.Wallet", "Microsoft Pay", legacy, S, "Legacy wallet app.", "None."),
            A("Microsoft.Messaging", "Messaging", legacy, S, "Legacy SMS app.", "None."),

            A("king.com.*", "Candy Crush games", promo, S, "Sponsored games installed by Windows.", "Game progress tied to King account is kept online."),
            A("SpotifyAB.SpotifyMusic", "Spotify", promo, S, "Spotify Store app.", "Reinstall or use the web player when needed."),
            A("Disney.37853FC22B2CE", "Disney+", promo, S, "Streaming app.", "Use the website or reinstall."),
            A("AmazonVideo.PrimeVideo", "Prime Video", promo, S, "Streaming app.", "Use the website or reinstall."),
            A("4DF9E0F8.Netflix", "Netflix", promo, S, "Streaming app.", "Use the website or reinstall; offline downloads are lost."),
            A("BytedancePte.Ltd.TikTok", "TikTok", promo, S, "Social app.", "None."),
            A("Facebook.*", "Facebook / Instagram apps", promo, S, "Social apps.", "None."),
            A("7EE7776C.LinkedInforWindows", "LinkedIn", promo, S, "Social app.", "None."),
            A("*Duolingo*", "Duolingo", promo, S, "Language learning app.", "Progress is stored in your Duolingo account."),
        };
    }
}
