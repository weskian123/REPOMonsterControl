using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace REPOMonsterControl
{
    [BepInPlugin("com.weskian.repomonstercontrol", "REPO Monster Control", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        // ── Win32 keyboard ────────────────────────────────────────────────────
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);
        private static bool IsKeyDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

        private const int VK_F7  = 0x76, VK_F8 = 0x77, VK_F9 = 0x78;
        private const int VK_F1  = 0x70, VK_F2 = 0x71, VK_F3 = 0x72, VK_F4 = 0x73;
        private const int VK_W   = 0x57, VK_A  = 0x41, VK_S  = 0x53, VK_D  = 0x44;
        private const int VK_ESC = 0x1B, VK_E  = 0x45, VK_ALT = 0x12;
        private static bool _f7Prev, _f8Prev, _f9Prev, _f1Prev, _f2Prev, _f3Prev, _f4Prev, _ePrev;

        // ── Spectate state ────────────────────────────────────────────────────
        private static bool       _inSpectate;
        private static MethodInfo _miUpdateState;
        private static MethodInfo _miPlayerSwitch;

        // ── Ghost cam state ───────────────────────────────────────────────────
        internal static bool InPossession => _inPossession;
        private static bool      _inPossession;
        private static Camera    _monsterCam;
        private static float     _yaw, _pitch;
        private static bool      _skipMouseFrame;
        private static Transform _frozenPlayerTransform;  // player body frozen while in ghost cam
        private static Vector3   _frozenPlayerPos;
        private static Rigidbody _frozenPlayerRb;

        // ── Heartbeat ─────────────────────────────────────────────────────────
        private static float _heartbeat;
        private static int   _tick;
        private static float _cmdResendTimer;

        // ── Awake ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            Log = Logger;
            new Harmony("com.weskian.repomonstercontrol").PatchAll();
            InjectPlayerLoop();
            Log.LogInfo("REPO Monster Control v11.0 loaded!");
        }

        // ── PlayerLoop injection ──────────────────────────────────────────────
        struct LoopMarker { }
        struct LateLoopMarker { }

        private static void InjectPlayerLoop()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                ref var phase = ref loop.subSystemList[i];
                if (phase.type == typeof(UnityEngine.PlayerLoop.Update))
                {
                    var subs = phase.subSystemList?.ToList() ?? new List<PlayerLoopSystem>();
                    subs.Add(new PlayerLoopSystem { type = typeof(LoopMarker), updateDelegate = StaticUpdate });
                    phase.subSystemList = subs.ToArray();
                }
                if (phase.type == typeof(UnityEngine.PlayerLoop.PostLateUpdate))
                {
                    var subs = phase.subSystemList?.ToList() ?? new List<PlayerLoopSystem>();
                    subs.Insert(0, new PlayerLoopSystem { type = typeof(LateLoopMarker), updateDelegate = StaticLateUpdate });
                    phase.subSystemList = subs.ToArray();
                }
            }
            PlayerLoop.SetPlayerLoop(loop);
            Log.LogInfo("[Plugin] PlayerLoop OK!");
        }

        // ── Update ────────────────────────────────────────────────────────────
        private static void StaticUpdate()
        {
            _heartbeat += Time.deltaTime;
            if (_heartbeat >= 10f) { _heartbeat = 0f; Log.LogInfo($"[Plugin] Heartbeat #{++_tick}"); }

            if (MonsterControlManager.Instance == null)
            {
                var go = new GameObject("_REPOMonsterControl");
                go.AddComponent<MonsterControlManager>();
                Object.DontDestroyOnLoad(go);
            }

            bool f7  = IsKeyDown(VK_F7);
            bool f8  = IsKeyDown(VK_F8);
            bool f9  = IsKeyDown(VK_F9);
            bool f1  = IsKeyDown(VK_F1);
            bool f2  = IsKeyDown(VK_F2);
            bool f3  = IsKeyDown(VK_F3);
            bool f4  = IsKeyDown(VK_F4);
            bool esc = IsKeyDown(VK_ESC);

            if (f7 && !_f7Prev)
            {
                if (!_inSpectate) EnterSpectate();
                else              CycleSpectate();
            }
            if (esc && _inSpectate) ExitSpectate();

            if (f8 && !_f8Prev)
            {
                if (_inSpectate)   ExitSpectate();   // F8 also exits spectate
                if (_inPossession) ExitPossession();
                else               EnterPossession();
            }
            if (esc && _inPossession) ExitPossession();

            if (_inPossession) HandlePossessionMovement();

            // F9 and commands always available, even inside ghost cam
            if (f9 && !_f9Prev)
            {
                var mgr = MonsterControlManager.Instance;
                if (mgr != null) { mgr.Visible = !mgr.Visible; if (mgr.Visible) mgr.RefreshLists(); }
            }
            var mc = MonsterControlManager.Instance;
            if (mc != null)
            {
                if (f1 && !_f1Prev) mc.ForceChase();
                if (f2 && !_f2Prev) mc.ForceAttack();
                if (f3 && !_f3Prev) mc.ForceRoam();
                if (f4 && !_f4Prev) mc.TeleportToPlayer();
            }

            // Manage cursor: Alt = unlock to click panel; ghost cam unlocks when panel open
            bool altHeld   = IsKeyDown(VK_ALT);
            bool panelOpen = MonsterControlManager.Instance?.Visible ?? false;
            if (_inPossession)
            {
                Cursor.lockState = panelOpen ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible   = panelOpen;
            }
            else if (panelOpen && altHeld)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible   = true;
            }

            _f7Prev = f7; _f8Prev = f8; _f9Prev = f9;
            _f1Prev = f1; _f2Prev = f2; _f3Prev = f3; _f4Prev = f4;

            // Resend active command every 2s (teleport-based chase)
            if (!_inPossession)
            {
                _cmdResendTimer += Time.deltaTime;
                if (_cmdResendTimer >= 2f)
                {
                    _cmdResendTimer = 0f;
                    MonsterControlManager.Instance?.ResendCommand();
                }
            }
        }

        // ── LateUpdate ────────────────────────────────────────────────────────
        private static void StaticLateUpdate() { } // ghost cam positions itself in Update

        // ── Spectate: watch teammate using game's built-in SpectateCamera ────
        private static void EnterSpectate()
        {
            if (SpectateCamera.instance != null) return;
            var local = PlayerAvatar.instance;
            if (local == null || local.spectatePoint == null || local.spectateCamera == null)
            {
                Log.LogWarning("[Spectate] Not ready (load a level first)");
                return;
            }
            var go = Object.Instantiate(local.spectateCamera);
            var cam = go.GetComponent<SpectateCamera>();
            if (cam == null) { Object.Destroy(go); return; }

            cam.SetDeath(local.spectatePoint);   // required init
            SetSpectating(local, true);

            // Skip the 4s death orbit → jump straight to Normal (third-person teammate view)
            CacheSpectateMethods();
            _miUpdateState?.Invoke(cam, new object[] { SpectateCamera.State.Normal });

            _inSpectate = true;
            Log.LogInfo("[Spectate] Entered — F7=next teammate  ESC=exit");
        }

        private static void CycleSpectate()
        {
            var cam = SpectateCamera.instance;
            if (cam == null) { _inSpectate = false; return; }
            CacheSpectateMethods();
            _miPlayerSwitch?.Invoke(cam, new object[] { true });
        }

        private static void ExitSpectate()
        {
            _inSpectate = false;
            SpectateCamera.instance?.StopSpectate();
            if (PlayerAvatar.instance != null) SetSpectating(PlayerAvatar.instance, false);
            Log.LogInfo("[Spectate] Exited");
        }

        private static void CacheSpectateMethods()
        {
            if (_miUpdateState != null) return;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            _miUpdateState  = typeof(SpectateCamera).GetMethod("UpdateState",  flags);
            _miPlayerSwitch = typeof(SpectateCamera).GetMethod("PlayerSwitch", flags);
        }

        private static void SetSpectating(PlayerAvatar avatar, bool value)
        {
            var f = typeof(PlayerAvatar).GetField("spectating",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            try { f?.SetValue(avatar, value); } catch { }
        }

        // ── Enter ghost cam ───────────────────────────────────────────────────
        private static void EnterPossession()
        {
            // Overlay camera starting at player's current view
            var playerCam = Camera.main ?? Object.FindObjectOfType<Camera>();
            var go = new GameObject("_GhostCam");
            Object.DontDestroyOnLoad(go);
            _monsterCam = go.AddComponent<Camera>();
            if (playerCam != null) _monsterCam.CopyFrom(playerCam);
            _monsterCam.depth         = 99;
            _monsterCam.nearClipPlane = 0.01f;
            _monsterCam.clearFlags    = CameraClearFlags.Skybox;
            _monsterCam.tag           = "Untagged";

            // Start at player camera position/rotation
            if (playerCam != null)
            {
                _monsterCam.transform.position = playerCam.transform.position;
                _yaw   = playerCam.transform.eulerAngles.y;
                _pitch = playerCam.transform.eulerAngles.x;
            }

            // Save local player position so we can freeze them while in ghost cam
            _frozenPlayerTransform = null;
            _frozenPlayerRb        = null;
            foreach (var p in Object.FindObjectsOfType<PlayerAvatar>())
            {
                var pv = p.GetComponent<PhotonView>();
                if (pv != null && pv.IsMine) { _frozenPlayerTransform = p.transform; break; }
            }
            if (_frozenPlayerTransform != null)
            {
                _frozenPlayerPos = _frozenPlayerTransform.position;
                _frozenPlayerRb  = _frozenPlayerTransform.GetComponentInChildren<Rigidbody>();
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
            _skipMouseFrame  = true;
            _inPossession    = true;

            var mgr = MonsterControlManager.Instance;
            if (mgr != null) mgr.Visible = false;
            Log.LogInfo("[Ghost] Ghost cam active — WASD=fly, E=attack nearest, F8/ESC=exit");
        }

        // ── Exit ghost cam ────────────────────────────────────────────────────
        private static void ExitPossession()
        {
            _inPossession          = false;
            _frozenPlayerTransform = null;
            _frozenPlayerRb        = null;

            if (_monsterCam != null)
            {
                Object.Destroy(_monsterCam.gameObject);
                _monsterCam = null;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;

            Log.LogInfo("[Ghost] Exited ghost cam");
        }

        // ── Ghost cam: free fly + E attacks nearest monster ───────────────────
        private static void HandlePossessionMovement()
        {
            if (_monsterCam == null) { ExitPossession(); return; }
            if (_skipMouseFrame) { _skipMouseFrame = false; return; }

            // Freeze local player so game WASD doesn't move them
            if (_frozenPlayerTransform != null)
            {
                if (_frozenPlayerRb != null)
                {
                    _frozenPlayerRb.velocity        = Vector3.zero;
                    _frozenPlayerRb.angularVelocity = Vector3.zero;
                    _frozenPlayerRb.position        = _frozenPlayerPos;
                }
                _frozenPlayerTransform.position = _frozenPlayerPos;
            }

            // Mouse look — skip when panel is open so camera doesn't spin while clicking
            bool panelOpen = MonsterControlManager.Instance?.Visible ?? false;
            if (!panelOpen)
            {
                _yaw   += Input.GetAxisRaw("Mouse X") * 2.5f;
                _pitch -= Input.GetAxisRaw("Mouse Y") * 2.5f;
                _pitch  = Mathf.Clamp(_pitch, -80f, 80f);
                _monsterCam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            // WASD flies in the direction the camera is facing (including pitch — look up = fly up)
            var fwd   = _monsterCam.transform.forward;
            var right = _monsterCam.transform.right;
            var move  = Vector3.zero;

            if (IsKeyDown(VK_W)) move += fwd;
            if (IsKeyDown(VK_S)) move -= fwd;
            if (IsKeyDown(VK_A)) move -= right;
            if (IsKeyDown(VK_D)) move += right;

            if (move.sqrMagnitude > 0.01f)
                _monsterCam.transform.position += move.normalized * 8f * Time.deltaTime;

            // E = trigger attack on nearest enemy to ghost cam
            bool eKey = IsKeyDown(VK_E);
            if (eKey && !_ePrev)
            {
                var enemies = MonsterControlManager.Instance?.Enemies;
                EnemyParent nearest = null;
                float bestDist = float.MaxValue;
                if (enemies != null)
                    foreach (var e in enemies)
                    {
                        if (e == null) continue;
                        float d = Vector3.Distance(_monsterCam.transform.position, e.transform.position);
                        if (d < bestDist) { bestDist = d; nearest = e; }
                    }

                if (nearest != null)
                {
                    var view = nearest.GetComponent<PhotonView>();
                    if (view != null)
                    {
                        try { view.RPC("StateSwitchRPC",      RpcTarget.All, 2);    } catch { }
                        try { view.RPC("AttackSetRPC",        RpcTarget.All, true); } catch { }
                        try { view.RPC("ChaseBiteTriggerRPC", RpcTarget.All);       } catch { }
                    }
                    Log.LogInfo($"[Ghost] Attack → {nearest.name} ({bestDist:F1}m away)");
                }
            }
            _ePrev = eKey;
        }
    }
}
