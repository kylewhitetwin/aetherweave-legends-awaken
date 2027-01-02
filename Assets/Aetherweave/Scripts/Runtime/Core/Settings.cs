using Unity.Scripting.LifecycleManagement;
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

namespace Aetherweave
{
    /// <summary>
    /// Device settings (not part of the save, so a restored backup keeps this phone's choices).
    /// Sound volumes stay in <see cref="AudioManager"/>.
    /// </summary>
    public static partial class Settings
    {
        const string P = "aw.set.";
        [AutoStaticsCleanup] static bool loaded, large, fps30, vibration = true, tapFx = true, notifications = true, ultVideos = true, headBob, lodgeWeather = true, stageBattle = true, storyMap = true, chibiBattle = true, reduceMotion, storyAuto;
        [AutoStaticsCleanup] static int storySpeed = 1;
        [AutoStaticsCleanup] static bool phoneView;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            large = PlayerPrefs.GetInt(P + "largeText", 0) == 1;
            fps30 = PlayerPrefs.GetInt(P + "fps30", 0) == 1;
            vibration = PlayerPrefs.GetInt(P + "vibration", 1) == 1;
            tapFx = PlayerPrefs.GetInt(P + "tapFx", 1) == 1;
            notifications = PlayerPrefs.GetInt(P + "notifications", 1) == 1;
            ultVideos = PlayerPrefs.GetInt(P + "ultVideos", 1) == 1;
            reduceMotion = PlayerPrefs.GetInt(P + "reduceMotion", 0) == 1;
            storyAuto = PlayerPrefs.GetInt(P + "storyAuto", 0) == 1;
            storySpeed = Mathf.Clamp(PlayerPrefs.GetInt(P + "storySpeed", 1), 0, 3);
            stageBattle = PlayerPrefs.GetInt(P + "stageBattle", 1) == 1;
            storyMap = PlayerPrefs.GetInt(P + "storyMap", 1) == 1;
            phoneView = PlayerPrefs.GetInt(P + "phoneView", 0) == 1;
            chibiBattle = PlayerPrefs.GetInt(P + "chibiBattle", 1) == 1;
            headBob = PlayerPrefs.GetInt(P + "headBob", 0) == 1;
            lodgeWeather = PlayerPrefs.GetInt(P + "lodgeWeather", 1) == 1;
            lodgeQuality = Mathf.Clamp(PlayerPrefs.GetInt(P + "lodgeQuality", 1), 0, 2);
            autoQuality = PlayerPrefs.GetInt(P + "autoQuality", 1) == 1;
            summonIntros = Mathf.Clamp(PlayerPrefs.GetInt(P + "summonIntros", 0), 0, 2);
        }

        static void Set(string key, bool v) { PlayerPrefs.SetInt(P + key, v ? 1 : 0); PlayerPrefs.Save(); Apply(); }

        /// <summary>Large text: small text grows on every platform (applies to screens as they open).</summary>
        public static bool LargeText { get { Load(); return large; } set { Load(); large = value; Set("largeText", value); } }
        /// <summary>Battery saver: 30 frames a second instead of 60.</summary>
        public static bool BatterySaver { get { Load(); return fps30; } set { Load(); fps30 = value; Set("fps30", value); } }
        /// <summary>On a computer: the game inside a phone-shaped screen, to see how a phone shows it (ScreenFit.PhoneView).</summary>
        public static bool PhoneView { get { Load(); return phoneView; } set { Load(); phoneView = value; Set("phoneView", value); } }
        public static bool Vibration { get { Load(); return vibration; } set { Load(); vibration = value; Set("vibration", value); } }
        public static bool TapEffect { get { Load(); return tapFx; } set { Load(); tapFx = value; Set("tapFx", value); } }
        /// <summary>Ultimate videos in battle, one per hero (off: the drawn cut-in plays instead).</summary>
        /// <summary>Owner, 21 Dec: softens battle flashes and screen cracks, screen shake, camera moves and hit freezes.</summary>
        public static bool ReduceMotion { get { Load(); return reduceMotion; } set { Load(); reduceMotion = value; Set("reduceMotion", value); } }
        /// <summary>Owner, 21 Dec: story scenes move on by themselves after each line (the Auto chip in the text box).</summary>
        public static bool StoryAuto { get { Load(); return storyAuto; } set { Load(); storyAuto = value; Set("storyAuto", value); } }
        /// <summary>Story text speed: 0 Slow, 1 Normal, 2 Fast, 3 Instant.</summary>
        public static int StorySpeed { get { Load(); return storySpeed; } set { Load(); storySpeed = Mathf.Clamp(value, 0, 3); PlayerPrefs.SetInt(P + "storySpeed", storySpeed); PlayerPrefs.Save(); } }
        public static string StorySpeedName(int s) { return s <= 0 ? "Slow" : s == 1 ? "Normal" : s == 2 ? "Fast" : "Instant"; }
        /// <summary>Off for everybody for now (Kyle, 1 Jan 2027): every hero gets the emblem, the sweep of his art and the finisher. True brings the videos, their setting and their gallery page back.</summary>
        public static readonly bool UltimateVideosReady = false;
        public static bool UltimateVideos { get { Load(); return ultVideos && UltimateVideosReady; } set { Load(); ultVideos = value; Set("ultVideos", value); } }
        /// <summary>Battle view (owner, 27 Dec 2026): every fight on the HD-2D stage (default), or the flat 2D battle for slow phones.</summary>
        public static bool StageBattle { get { Load(); return stageBattle; } set { Load(); stageBattle = value; Set("stageBattle", value); } }
        /// <summary>Story view (owner, 27 Dec 2026): the Story button opens the 3D map (default), or the mission list for slow phones.</summary>
        public static bool StoryMap { get { Load(); return storyMap; } set { Load(); storyMap = value; Set("storyMap", value); } }
        /// <summary>Battle style (owner, 22 Dec 2026): heroes with a chibi set fight as their chibi (default); off = cards.</summary>
        public static bool ChibiBattle { get { Load(); return chibiBattle; } set { Load(); chibiBattle = value; Set("chibiBattle", value); } }
        /// <summary>3D Lodge: the view bobs a little as you walk (off by default, for comfort).</summary>
        /// <summary>3D Lodge graphics: 0 Low, 1 Medium (default), 2 High. Sets building detail, shadows and how much life the city has.</summary>
        public static int LodgeQuality { get { Load(); return autoQuality ? DeviceTier.Level : lodgeQuality; } set { Load(); lodgeQuality = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt(P + "lodgeQuality", lodgeQuality); AutoQuality = false; } }
        /// <summary>On (the default): the 3D Lodge, war room, event map and 3D battles use DeviceTier.Level. Off once a level is picked by hand.</summary>
        public static bool AutoQuality { get { Load(); return autoQuality; } set { Load(); autoQuality = value; PlayerPrefs.SetInt(P + "autoQuality", value ? 1 : 0); PlayerPrefs.Save(); } }
        [AutoStaticsCleanup] static bool autoQuality = true;
        [AutoStaticsCleanup] static int lodgeQuality = 1;
        /// <summary>Summon intros: 0 Always (default), 1 New heroes only, 2 Off (5-stars get the still splash instead).</summary>
        public static int SummonIntros { get { Load(); return summonIntros; } set { Load(); summonIntros = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt(P + "summonIntros", summonIntros); PlayerPrefs.Save(); } }
        [AutoStaticsCleanup] static int summonIntros;
        /// <summary>Rain, storms and morning mist in the 3D Lodge (on by default).</summary>
        public static bool LodgeWeather { get { Load(); return lodgeWeather; } set { Load(); lodgeWeather = value; Set("lodgeWeather", value); } }
        public static bool HeadBob { get { Load(); return headBob; } set { Load(); headBob = value; Set("headBob", value); } }
        public static bool Notifications { get { Load(); return notifications; } set { Load(); notifications = value; Set("notifications", value); PhoneNotify.Init(); } }

        /// <summary>Pushes the settings into the running game.</summary>
        public static void Apply()
        {
            Load();
            Application.targetFrameRate = fps30 ? 30 : 60;
            TapFX.Enabled = tapFx;
        }
    }

    /// <summary>Short vibrations on Android: a tick for buttons, a bump for hits, a strong buzz for 5-stars.</summary>
    public static partial class Haptics
    {
        [AutoStaticsCleanup] static float last;

        public static void Tick() { Pulse(10, 50, 0.04f); }
        public static void Hit(bool crit) { Pulse(crit ? 35 : 16, crit ? 200 : 90, 0.07f); }
        public static void Ultimate() { Pulse(70, 220, 0f); }
        public static void Big() { Pulse(140, 255, 0f); }

        static void Pulse(long ms, int amplitude, float minGap)
        {
            if (!Settings.Vibration || Application.platform != RuntimePlatform.Android) return;
            if (Time.unscaledTime - last < minGap) return; // a sweep hitting five enemies buzzes once
            last = Time.unscaledTime;
#if UNITY_ANDROID
            try
            {
                if (vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                }
                if (sdk >= 26)
                {
                    using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, Mathf.Clamp(amplitude, 1, 255)))
                        vibrator.Call("vibrate", oneShot);
                }
                else vibrator.Call("vibrate", ms);
            }
            catch (Exception)
            {
                // fall back to Unity's fixed-length buzz for the strong ones (this call also adds the VIBRATE permission)
                if (ms >= 60) Handheld.Vibrate();
            }
#endif
        }
#if UNITY_ANDROID
        [AutoStaticsCleanup] static AndroidJavaObject vibrator;
        [AutoStaticsCleanup] static int sdk;
#endif
    }

    /// <summary>
    /// Backups as a transfer code: the save as compressed text, starting "AW1-".
    /// The player copies it somewhere safe (notes, email to themselves) and pastes it back to restore,
    /// on this phone after reinstalling or on a new one.
    /// </summary>
    public static class Backup
    {
        const string Prefix = "AW1-";

        public static string Export()
        {
            var json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(Game.Save));
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionMode.Compress)) gz.Write(json, 0, json.Length);
                return Prefix + Convert.ToBase64String(ms.ToArray());
            }
        }

        /// <summary>Also keeps a copy in the game's own folder (handy on PC; removed with the app on phones).</summary>
        public static string WriteFile(string code)
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "aetherweave-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture) + ".txt");
                File.WriteAllText(path, code);
                return path;
            }
            catch (Exception) { return null; }
        }

        /// <summary>Reads a transfer code. Returns null and an error message when it isn't a valid backup.</summary>
        public static SaveData Decode(string code, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(code)) { error = "The clipboard is empty. Copy your backup code first."; return null; }
            var sb = new StringBuilder();
            foreach (char ch in code) if (!char.IsWhiteSpace(ch)) sb.Append(ch);
            code = sb.ToString();
            int at = code.IndexOf(Prefix, StringComparison.Ordinal);
            if (at < 0) { error = "That isn't an Aetherweave backup code. Codes start with " + Prefix; return null; }
            code = code.Substring(at + Prefix.Length);
            try
            {
                var bytes = Convert.FromBase64String(code);
                using (var input = new MemoryStream(bytes))
                using (var gz = new GZipStream(input, CompressionMode.Decompress))
                using (var reader = new StreamReader(gz, Encoding.UTF8))
                {
                    var s = JsonUtility.FromJson<SaveData>(reader.ReadToEnd());
                    if (s == null || s.heroes == null || s.heroes.Count == 0) { error = "The backup code is damaged or incomplete."; return null; }
                    // an older save format would start a new game on load and lose both saves
                    if (!Game.IsCurrentFormat(s)) { error = "That backup is from an older version of the game and can't be restored."; return null; }
                    return s;
                }
            }
            catch (Exception) { error = "The backup code is damaged or incomplete. Copy the whole code and try again."; return null; }
        }

        public static string Summary(SaveData s)
        {
            return "<b>" + s.playerName + "</b>  ·  " + s.heroes.Count + " heroes  ·  " + s.gems.ToString("N0") + " Aether Gems  ·  started " + s.created;
        }
    }

    /// <summary>
    /// Local phone notifications (Android, Unity's Mobile Notifications package): stamina full, a new day,
    /// and an event ending tomorrow. Scheduled when the game goes to the background; cleared when it comes back.
    /// </summary>
    public static class PhoneNotify
    {
        const string Channel = "aw_reminders";
        const string AskedKey = "aw.notify.asked";

        static bool OnAndroid { get { return Application.platform == RuntimePlatform.Android; } }

        public static void Init()
        {
            if (!OnAndroid) return;
#if UNITY_ANDROID
            try
            {
                AndroidNotificationCenter.Initialize();
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
                {
                    Id = Channel,
                    Name = "Reminders",
                    Importance = Importance.Default,
                    Description = "Stamina full, the daily reset and events ending soon",
                });
                if (Settings.Notifications && PlayerPrefs.GetInt(AskedKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(AskedKey, 1); PlayerPrefs.Save();
                    new PermissionRequest(); // Android 13+ asks the player once
                }
                AndroidNotificationCenter.CancelAllNotifications();
            }
            catch (Exception e) { Debug.LogWarning("Aetherweave: notifications unavailable. " + e.Message); }
#endif
        }

        public static void Clear()
        {
            if (!OnAndroid) return;
#if UNITY_ANDROID
            try { AndroidNotificationCenter.CancelAllNotifications(); } catch (Exception) { }
#endif
        }

        /// <summary>Called when the game is put away.</summary>
        public static void ScheduleAll()
        {
            if (!OnAndroid || Game.Save == null) return;
            Clear();
            if (!Settings.Notifications) return;
            var now = DateTime.Now;
            int full = Account.SecondsToFull;
            if (full > 60) Send("Stamina is full", "Your " + Account.MaxStamina + " stamina is ready. Time for another battle, Weaver.", now.AddSeconds(full));
            Send("A new dawn in Tonatitlan", "Your " + LoginUI.Title.ToLowerInvariant() + " and dungeon run are ready.", now.Date.AddDays(1).AddMinutes(5));
            var ev = Game.DB.ActiveEvent;
            DateTime end;
            if (ev != null && !string.IsNullOrEmpty(ev.endDate) && DateTime.TryParse(ev.endDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out end))
            {
                // the event runs to the end of its last day: remind at 6 pm the evening before that day
                var warn = end.Date.AddHours(-6);
                if (warn > now.AddMinutes(10)) Send(ev.displayName + " ends tomorrow", "Spend your " + ev.currencyName + "s in the event store before it closes.", warn);
            }
        }

        static void Send(string title, string text, DateTime when)
        {
#if UNITY_ANDROID
            try
            {
                var n = new AndroidNotification { Title = title, Text = text, FireTime = when };
                AndroidNotificationCenter.SendNotification(n, Channel);
            }
            catch (Exception) { }
#endif
        }
    }
}
