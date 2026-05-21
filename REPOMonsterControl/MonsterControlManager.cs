using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Photon.Pun;
using UnityEngine;

namespace REPOMonsterControl
{
    public class MonsterControlManager : MonoBehaviour
    {
        public static MonsterControlManager Instance { get; private set; }

        public List<EnemyParent> Enemies { get; } = new List<EnemyParent>();
        public List<PlayerAvatar> Players { get; } = new List<PlayerAvatar>();
        public int SelectedEnemyIndex { get; set; } = -1;
        public int SelectedPlayerIndex { get; set; } = -1;
        public bool Visible { get; set; }

        public enum Command { None, Chase, Roam }
        public Command ActiveCommand { get; private set; } = Command.None;

        public EnemyParent SelectedEnemy =>
            SelectedEnemyIndex >= 0 && SelectedEnemyIndex < Enemies.Count ? Enemies[SelectedEnemyIndex] : null;
        public PlayerAvatar SelectedPlayer =>
            SelectedPlayerIndex >= 0 && SelectedPlayerIndex < Players.Count ? Players[SelectedPlayerIndex] : null;

        private Rect _windowRect = new Rect(20, 20, 300, 520);
        private Vector2 _enemyScroll, _playerScroll;
        private string _status = "Ready";
        private static readonly string[] _cmdLabels = { "–", "CHASING", "ROAM" };
        private GUIStyle _selectedStyle, _normalStyle;
        private bool _stylesInit;

        private FieldInfo _fieldPlayerTarget;

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            _fieldPlayerTarget = typeof(EnemyParent).GetField("_playerTarget", flags);
            Plugin.Log.LogInfo("[MCM] MonsterControlManager created and ready!");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Plugin.Log.LogWarning("[MCM] MonsterControlManager destroyed - will recreate next frame");
        }

        private static Texture2D _solidTex;
        private static GUIStyle  _nightStyle;

        private void OnGUI()
        {
            if (Plugin.InPossession)
            {
                DrawNightVision();
                return;
            }
            if (!Visible) return;
            InitStyles();
            _windowRect = GUILayout.Window(0xDEAD, _windowRect, DrawWindow, "Monster Control  [F9]");
        }

        private static void DrawNightVision()
        {
            if (_solidTex == null)
            {
                _solidTex = new Texture2D(1, 1);
                _solidTex.SetPixel(0, 0, Color.white);
                _solidTex.Apply();
            }
            if (_nightStyle == null)
            {
                _nightStyle = new GUIStyle(GUI.skin.label);
                _nightStyle.normal.textColor = new Color(0f, 1f, 0.2f, 1f);
                _nightStyle.fontSize = 15;
            }

            // Green night-vision tint
            GUI.color = new Color(0f, 0.85f, 0.1f, 0.18f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _solidTex);
            GUI.color = Color.white;

            // HUD
            GUI.Label(new Rect(10, 10, 600, 24), "[ GHOST CAM ]  WASD=fly  Mouse=look  E=attack nearest  F8/ESC=exit", _nightStyle);
        }

        private void DrawWindow(int _)
        {
            GUILayout.Label("ENEMIES  (click to select)");
            _enemyScroll = GUILayout.BeginScrollView(_enemyScroll, GUILayout.Height(140));
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e == null) continue;
                if (GUILayout.Button(e.name, SelectedEnemyIndex == i ? _selectedStyle : _normalStyle))
                    SelectedEnemyIndex = i;
            }
            if (Enemies.Count == 0) GUILayout.Label("  (no enemies - load a level first)");
            GUILayout.EndScrollView();

            GUILayout.Space(6);
            GUILayout.Label("TARGET PLAYER");
            _playerScroll = GUILayout.BeginScrollView(_playerScroll, GUILayout.Height(100));
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (p == null) continue;
                var ppv = p.GetComponent<PhotonView>();
                string pLabel = ppv?.Owner?.NickName ?? p.name;
                if (GUILayout.Button(pLabel, SelectedPlayerIndex == i ? _selectedStyle : _normalStyle))
                    SelectedPlayerIndex = i;
            }
            if (Players.Count == 0) GUILayout.Label("  (no players found)");
            GUILayout.EndScrollView();

            GUILayout.Space(8);
            // Active command indicator
            bool hasCmd = ActiveCommand != Command.None;
            GUI.color = hasCmd ? Color.green : Color.gray;
            GUILayout.Label($"● Active: {_cmdLabels[(int)ActiveCommand]}  (持续发送中)");
            GUI.color = Color.white;

            GUILayout.Label("ACTIONS");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Chase [F1]"))   ForceChase();
            if (GUILayout.Button("Attack [F2]"))  ForceAttack();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Roam [F3]"))  ForceRoam();
            if (GUILayout.Button("Teleport [F4]")) TeleportToPlayer();
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Stop (release control)")) StopCommand();

            GUILayout.Space(8);
            GUI.color = Color.cyan;
            if (GUILayout.Button("Possess Monster [F8]  (ESC to exit)"))
                Plugin.Log.LogInfo("[MCM] Possess button clicked - press F8");
            GUI.color = Color.white;

            GUILayout.Space(6);
            if (GUILayout.Button("Refresh lists")) { RefreshLists(); _status = "Refreshed"; }

            GUILayout.Space(8);
            GUILayout.Label("Status: " + _status);
            GUILayout.Label("Enemy:  " + (SelectedEnemy?.name ?? "none"));
            GUILayout.Label("Target: " + (SelectedPlayer?.name ?? "none"));
            GUILayout.Space(4);
            GUILayout.Label("F1=Chase  F2=Attack  F3=Roam  F4=Teleport");
            GUI.DragWindow();
        }

        public void RefreshLists()
        {
            Enemies.Clear();
            Players.Clear();
            foreach (var e in FindObjectsOfType<EnemyParent>()) if (e != null) Enemies.Add(e);
            foreach (var p in FindObjectsOfType<PlayerAvatar>()) if (p != null) Players.Add(p);
            Plugin.Log.LogInfo($"[MCM] Refreshed: {Enemies.Count} enemies, {Players.Count} players");
            if (SelectedEnemyIndex  >= Enemies.Count) SelectedEnemyIndex  = -1;
            if (SelectedPlayerIndex >= Players.Count) SelectedPlayerIndex = -1;

            var enemy = SelectedEnemy ?? (Enemies.Count > 0 ? Enemies[0] : null);
            if (enemy != null) LogEnemyRPCs(enemy);
        }

        private void LogEnemyRPCs(EnemyParent enemy)
        {
            var punRpcAttr = typeof(Photon.Pun.PunRPC);
            var seen = new System.Collections.Generic.HashSet<string>();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var comp in enemy.GetComponentsInChildren<MonoBehaviour>())
            {
                foreach (var method in comp.GetType().GetMethods(flags))
                {
                    if (method.GetCustomAttributes(punRpcAttr, false).Length > 0 && seen.Add(method.Name))
                    {
                        var parms = string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name));
                        Plugin.Log.LogInfo($"[RPC-LIST] {comp.GetType().Name}.{method.Name}({parms})");
                    }
                }
            }
        }

        public void ForceChase()
        {
            var enemy  = SelectedEnemy;
            var player = SelectedPlayer;
            if (enemy == null || player == null) { _status = "Select enemy + player"; return; }
            ActiveCommand = Command.Chase;
            _status = "Chase → " + player.name;
            MoveEnemyToward(enemy, player, offset: 2f);
        }

        // F2: drop monster directly on player — host proximity AI triggers attack, then returns naturally
        public void ForceAttack()
        {
            var enemy  = SelectedEnemy;
            var player = SelectedPlayer;
            if (enemy == null || player == null) { _status = "Select enemy + player"; return; }
            var pos = player.transform.position;
            var rot = Quaternion.LookRotation(-player.transform.forward);
            TryRPCAll(enemy, "SetPositionRPC", pos, rot);
            ActiveCommand = Command.None;
            _status = "Attack → " + player.name;
            Plugin.Log.LogInfo($"[CMD] Attack: dropped {enemy.name} on {player.name}");
        }

        public void ForceRoam()
        {
            ActiveCommand = Command.None; // stop resending — host AI retakes naturally
            _status = "Released (roaming)";
        }

        public void StopCommand()
        {
            ActiveCommand = Command.None;
            _status = "Released";
        }

        // Called by Plugin every 2s
        public void ResendCommand()
        {
            var enemy  = SelectedEnemy;
            var player = SelectedPlayer;
            if (ActiveCommand == Command.Chase && enemy != null && player != null)
                MoveEnemyToward(enemy, player, offset: 2f);
        }

        public void TeleportToPlayer()
        {
            var enemy  = SelectedEnemy;
            var player = SelectedPlayer;
            if (enemy == null || player == null) return;
            MoveEnemyToward(enemy, player, offset: 2f);
        }

        // PhysGrabObject.SetPositionRPC has no MasterOnlyRPC check — executes on host
        private void MoveEnemyToward(EnemyParent enemy, PlayerAvatar player, float offset)
        {
            var rawTarget = player.transform.position + player.transform.forward * offset;
            UnityEngine.AI.NavMeshHit nmHit;
            var target = UnityEngine.AI.NavMesh.SamplePosition(rawTarget, out nmHit, 5f, UnityEngine.AI.NavMesh.AllAreas)
                ? nmHit.position : rawTarget;
            var rot = Quaternion.LookRotation(player.transform.position - target);
            TryRPCAll(enemy, "SetPositionRPC", target, rot);
            _status = "→ " + player.name;
            Plugin.Log.LogInfo($"[CMD] MoveToward {enemy.name} → {player.name} @ {target}");
        }

        // Try the RPC on every PhotonView in the hierarchy — different enemies put
        // their AI scripts (and thus RPC handlers) on different child objects.
        private void TryRPCAll(EnemyParent enemy, string name, params object[] args)
        {
            bool hit = false;
            foreach (var pv in enemy.GetComponentsInChildren<PhotonView>())
                hit |= TryRPCOnView(pv, name, args);
            if (!hit) Plugin.Log.LogInfo($"[RPC] {name} — no handler found on any view");
        }

        private bool TryRPCOnView(PhotonView pv, string name, params object[] args)
        {
            try
            {
                if (args.Length == 0) pv.RPC(name, RpcTarget.All);
                else                  pv.RPC(name, RpcTarget.All, args);
                return true;
            }
            catch { return false; }
        }

        private void InitStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;
            _normalStyle   = new GUIStyle(GUI.skin.button);
            _selectedStyle = new GUIStyle(GUI.skin.button);
            _selectedStyle.normal.textColor  = Color.yellow;
            _selectedStyle.normal.background = MakeTex(2, 2, new Color(0.25f, 0.25f, 0f, 0.8f));
        }

        private static Texture2D MakeTex(int w, int h, Color col)
        {
            var pix = new Color[w * h];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            var t = new Texture2D(w, h);
            t.SetPixels(pix); t.Apply();
            return t;
        }
    }
}
