// Persistent arcade shell and host for the twelve independent games.
using System;
using UnityEngine;

namespace MoeGames
{
    [DefaultExecutionOrder(-500)]
    public class App : MonoBehaviour
    {
        public static App I { get; private set; }
        public CamRig Rig { get; private set; }
        public MiniGame Current { get; private set; }

        ArcadeHub hub;
        ArcadePassport passport;
        Light sun;
        public int HubFocus => hub.Game - 1;
        const string SavePrefix = "MoeGames.Arcade.";
        string toast;
        float toastT;
        bool paused;
        float resumeScale;
        internal void SyncPause()
        {
            bool shouldPause = GuideBook.IsOpen || TouchPad.RotationRequired;
            if (paused == shouldPause) return;
            paused = shouldPause;
            if (paused) { resumeScale = Time.timeScale; Time.timeScale = 0; }
            else { Time.timeScale = resumeScale; In.ConsumeFrame(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (I || FindAnyObjectByType<App>()) return;
            new GameObject("MoeApp").AddComponent<App>();
        }

        void Awake()
        {
            if (I && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Rig = CamRig.Create();
            TouchPad.Ensure();
            if (Application.isMobilePlatform)
            {
                // Phones: lighter rendering.
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.antiAliasing = 0;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            DontDestroyOnLoad(Rig.gameObject);
            SetupLight();
            passport = new ArcadePassport(PlayerPrefs.GetInt(SavePrefix + "Finished"), PlayerPrefs.GetInt(SavePrefix + "Won"),
                PlayerPrefs.GetInt(SavePrefix + "Day"), PlayerPrefs.GetInt(SavePrefix + "Daily"), DateTime.Today);
            hub = new ArcadeHub(passport);
            EnterHub();
        }

        void SetupLight()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (!sun)
            {
                var go = new GameObject("MoeSun");
                DontDestroyOnLoad(go);
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            ResetLight();
        }

        /// <summary>Default lighting; games may tweak <see cref="Sun"/> and ambient and it is restored on exit.</summary>
        public void ResetLight()
        {
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
            RenderSettings.fog = false;
        }

        public Light Sun => sun;

        // ── hub ──

        void EnterHub()
        {
            Rig.Background(ArcadeHub.Ink);
            Sfx.Scope = null;
            Sfx.MusicByName("hub_music");
        }

        internal void RecordResult(int game, bool won)
        {
            passport.SetDate(DateTime.Today);
            bool hadDaily = passport.HasDaily(game);
            if (!passport.Record(game, won)) return;
            PlayerPrefs.SetInt(SavePrefix + "Finished", passport.Finished);
            PlayerPrefs.SetInt(SavePrefix + "Won", passport.Won);
            PlayerPrefs.SetInt(SavePrefix + "Day", passport.Day);
            PlayerPrefs.SetInt(SavePrefix + "Daily", passport.DailyFinished);
            PlayerPrefs.Save();
            if (!hadDaily && passport.HasDaily(game)) Toast($"每日挑戰　{passport.DailyScore} / 3");
            else Toast(won ? "取得首勝印章" : "取得完賽印章");
        }

        public void Launch(int number)
        {
            var info = Catalog.Get(number);
            if (info == null) return;
            if (info.Type == null) { Toast($"《{info.Title}》製作中"); return; }
            if (Current) return;
            hub.Focus(number);
            In.ConsumeFrame();
            Gui.Swallow();
            toastT = 0;
            Sfx.StopMusic();
            ResetLight();
            Rig.Viewport(new Rect(0, 0, 1, 1));
            Time.timeScale = 1f;
            var go = new GameObject("Game" + number);
            var g = (MiniGame)go.AddComponent(info.Type);
            Current = g;
            g.Boot(info);
        }

        public void ReturnToHub()
        {
            if (!Current) return;
            Current.gameObject.SetActive(false);
            Destroy(Current.gameObject);
            In.ConsumeFrame();
            Gui.Swallow();
            Current = null;
            Fx.Clear();
            Popups.Clear();
            Sfx.StopMusic();
            Time.timeScale = 1f;
            ResetLight();
            Rig.Viewport(new Rect(0, 0, 1, 1));
            Rig.Cam.orthographic = false;
            EnterHub();
        }

        public void Toast(string s) { toast = s; toastT = 2f; }

        void Update()
        {
            SyncPause();
            Gui.TrackPointer();
            GuideBook.Tick();
            if (In.Blocked) return;
            Popups.Tick(Time.deltaTime);
            if (toastT > 0) toastT -= Time.unscaledDeltaTime;
            if (Current) return;
            passport.SetDate(DateTime.Today);
            hub.Update(this);
        }

        void OnGUI()
        {
            GUI.depth = -100;
            Gui.Begin();
            if (Current)
            {
                Popups.Draw(Rig.Cam);
                if (Current.AtResult && Gui.Button(new Rect(16, 12, 124, 42), "返回大廳", 17, ArcadeHub.Ink))
                    ReturnToHub();
            }
            else hub.Draw(this);
            if (toastT > 0 && !GuideBook.IsOpen)
            {
                float w = Gui.Measure(toast, 18).x + 34;
                Gui.Panel(new Rect(16, 62, w, 40), ArcadeHub.Ink, ArcadeHub.Lime);
                Gui.Label(toast, 33, 82, 18, ArcadeHub.Lime, 0, .5f);
            }
            if (!TouchPad.RotationRequired) GuideBook.Draw();
            TouchPad.Draw();
        }
    }
}
