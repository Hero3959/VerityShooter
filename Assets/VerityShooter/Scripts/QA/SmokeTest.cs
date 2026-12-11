using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Entities;

namespace VerityShooter.QA
{
    /// <summary>Headless smoke test: verifies world, run, boss, settings and save/load.</summary>
    public class SmokeTest : MonoBehaviour
    {
        private static readonly string[] Args = System.Environment.GetCommandLineArgs();

        public static bool Requested
        {
            get
            {
                for (int i = 0; i < Args.Length; i++)
                    if (string.Equals(Args[i], "-veritysmoke", System.StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }

        public void Begin(GameRoot game) { StartCoroutine(Run(game)); }

        private IEnumerator Run(GameRoot game)
        {
            int failures = 0;
            Debug.Log("[SMOKE] Booted. World=" + (game.World != null) + " UI=" + (game.UI != null) + " State=" + game.State);
            if (game.World == null) failures++;
            if (game.UI == null) failures++;

            yield return new WaitForEndOfFrame();
            Capture("smoke_menu.png");
            yield return new WaitForSeconds(1.5f);

            game.StartNewRun();
            yield return new WaitForSeconds(3f);

            int alive = game.Spawner != null ? game.Spawner.AliveCount : -1;
            Debug.Log("[SMOKE] Run state=" + game.State + " player=" + (game.Player != null) + " alive=" + alive);
            if (game.State != GameState.Playing) failures++;
            if (game.Player == null) failures++;
            if (alive <= 0) failures++;

            yield return new WaitForEndOfFrame();
            Capture("smoke_run.png");

            VerityEntity target = game.Spawner.Spawn(GameContent.GetEntity(EntityKind.Yellow),
                game.Player.transform.position + game.Player.transform.forward * 5f + Vector3.up * 1.2f);
            yield return new WaitForSeconds(0.4f);
            if (target != null) target.TakeDamage(new DamageInfo(9999f, target.transform.position, Vector3.forward, null, true));
            yield return new WaitForSeconds(0.7f);
            Debug.Log("[SMOKE] Kill test kills=" + game.Session.Kills + " score=" + game.Session.Score);
            if (game.Session.Kills < 1 || game.Session.Score < 100) failures++;

            game.World.Secret.Interact(game.Player);
            yield return null;
            if (!game.Session.SecretFound) failures++;

            game.PauseGame();
            yield return null;
            if (game.State != GameState.Paused) failures += 10;
            yield return new WaitForSecondsRealtime(0.4f);
            game.ResumeGame();
            yield return null;
            if (game.State != GameState.Playing) failures++;

            for (int i = game.Session.Kills; i < GameSession.KillsToBoss; i++) game.Session.RegisterKill(100, false);
            yield return new WaitForSeconds(0.3f);
            if (!game.Session.BossUnlocked) failures++;

            game.StartBoss();
            yield return new WaitForSeconds(3f);
            Debug.Log("[SMOKE] Boss=" + (game.Boss != null) + " hp=" + (game.Boss != null ? game.Boss.Health.ToString("0") : "n/a"));
            if (game.Boss == null || !game.Boss.IsAlive) failures++;

            yield return new WaitForEndOfFrame();
            Capture("smoke_boss.png");

            if (game.Boss != null)
                game.Boss.TakeDamage(new DamageInfo(120f, game.Boss.transform.position, Vector3.forward, null, true));
            yield return new WaitForSeconds(0.5f);

            game.OnBossDefeated();
            yield return new WaitForSeconds(0.8f);
            game.ReturnToMenu();
            yield return new WaitForSeconds(1f);
            if (game.State != GameState.MainMenu) failures++;

            // Settings functional test
            GameSettings snapshot = game.Settings.Clone();
            game.UI.OpenSettingsFromMenu();
            yield return new WaitForEndOfFrame();
            Capture("smoke_settings.png");

            Slider master = FindSlider("Общая громкость");
            if (master != null)
            {
                float oldValue = master.value;
                string hit = DispatchClick(SliderPoint(master, oldValue > 0.55f ? 0.08f : 0.92f));
                yield return null;
                bool changed = Mathf.Abs(master.value - oldValue) > 0.03f;
                bool wired = Mathf.Abs(game.Settings.masterVolume - master.value) < 0.01f;
                if (hit == null || !changed || !wired) failures++;
                master.value = oldValue;
                yield return null;
            }
            else failures++;

            Toggle vsync = FindToggle("VsyncToggle");
            if (vsync != null)
            {
                bool old = game.Settings.vsync;
                string hit = DispatchClick(TogglePoint(vsync));
                yield return null;
                if (hit == null || game.Settings.vsync == old) failures++;
                if (game.Settings.vsync != old) { DispatchClick(TogglePoint(vsync)); yield return null; }
            }
            else failures++;

            Button quality = FindButton("Quality0");
            if (quality != null)
            {
                int old = game.Settings.quality;
                if (old == 0) { game.Settings.quality = 1; game.ApplySettings(); }
                string hit = DispatchClick(RectPoint(quality.GetComponent<RectTransform>(), 0.5f, 0.5f));
                yield return null;
                if (hit == null || game.Settings.quality != 0) failures++;
                game.Settings.quality = old;
                game.ApplySettings();
            }
            else failures++;

            Button fps = FindButton("FpsCap");
            if (fps != null)
            {
                int old = game.Settings.fpsLimit;
                string hit = DispatchClick(RectPoint(fps.GetComponent<RectTransform>(), 0.5f, 0.5f));
                yield return null;
                if (hit == null || game.Settings.fpsLimit == old) failures++;
                game.Settings.fpsLimit = old;
                game.ApplySettings();
            }
            else failures++;

            Button reset = FindButton("Reset");
            if (reset != null)
            {
                string hit = DispatchClick(RectPoint(reset.GetComponent<RectTransform>(), 0.5f, 0.5f));
                yield return null;
                GameSettings def = new GameSettings();
                bool ok = Mathf.Abs(game.Settings.masterVolume - def.masterVolume) < 0.001f && game.Settings.quality == def.quality;
                if (hit == null || !ok) failures++;
            }
            else failures++;

            game.UI.CloseSettings();
            CopySettings(snapshot, game.Settings);
            game.ApplySettings();
            SaveSystem.SaveSettings(game.Settings);
            SaveSystem.SaveSettings(game.Settings);
            GameSettings reloaded = SaveSystem.LoadSettings();
            if (reloaded == null || Mathf.Abs(reloaded.masterVolume - game.Settings.masterVolume) > 0.001f) failures++;

            Debug.Log("[SMOKE] RESULT " + (failures == 0 ? "PASS" : "FAIL(" + failures + ")"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit(failures == 0 ? 0 : 2);
        }

        private static void Capture(string fileName)
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            ScreenCapture.CaptureScreenshot(path);
        }

        private static Slider FindSlider(string name)
        {
            foreach (Slider s in UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (s != null && s.name == name) return s;
            return null;
        }

        private static Toggle FindToggle(string name)
        {
            foreach (Toggle t in UnityEngine.Object.FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.name == name) return t;
            return null;
        }

        private static Button FindButton(string name)
        {
            foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b != null && b.name == name) return b;
            return null;
        }

        private static Vector2 SliderPoint(Slider slider, float ux) { return RectPoint(slider.GetComponent<RectTransform>(), ux, 0.5f); }
        private static Vector2 TogglePoint(Toggle toggle) { return RectPoint(toggle.GetComponent<RectTransform>(), 0.03f, 0.5f); }

        private static Vector2 RectPoint(RectTransform rt, float ux, float uy)
        {
            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);
            return RectTransformUtility.WorldToScreenPoint(null,
                Vector3.Lerp(Vector3.Lerp(c[0], c[3], ux), Vector3.Lerp(c[1], c[2], ux), uy));
        }

        private static string DispatchClick(Vector2 p)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return null;
            PointerEventData d = new PointerEventData(es) { position = p, button = PointerEventData.InputButton.Left };
            List<RaycastResult> results = new List<RaycastResult>();
            es.RaycastAll(d, results);
            if (results.Count == 0) return null;
            GameObject hit = results[0].gameObject;
            d.pointerPress = hit;
            ExecuteEvents.ExecuteHierarchy(hit, d, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit, d, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hit, d, ExecuteEvents.pointerClickHandler);
            return hit.name;
        }

        private static void CopySettings(GameSettings from, GameSettings to)
        {
            to.mouseSensitivity = from.mouseSensitivity;
            to.verticalSensitivity = from.verticalSensitivity;
            to.invertY = from.invertY;
            to.masterVolume = from.masterVolume;
            to.musicVolume = from.musicVolume;
            to.sfxVolume = from.sfxVolume;
            to.fieldOfView = from.fieldOfView;
            to.quality = from.quality;
            to.headBob = from.headBob;
            to.showFps = from.showFps;
            to.resolutionWidth = from.resolutionWidth;
            to.resolutionHeight = from.resolutionHeight;
            to.fullscreenMode = from.fullscreenMode;
            to.vsync = from.vsync;
            to.fpsLimit = from.fpsLimit;
        }
    }
}