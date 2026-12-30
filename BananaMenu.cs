using BepInEx;
using BepInEx.Configuration;
using Photon.Pun;
using UnityEngine;

namespace BananaMenu
{
    [BepInPlugin("local.banana.menu", "Banana Menu", "0.1.0")]
    public sealed class BananaMenuPlugin : BaseUnityPlugin
    {
        private ConfigEntry<bool> _showClock;
        private ConfigEntry<bool> _compactUi;
        private ConfigEntry<float> _savedX;
        private ConfigEntry<float> _savedY;
        private PerformanceOptimizer _performance;
        private bool _visible;
        private int _page;
        private bool _tagGunEnabled;
        private bool _confirmTagAll;
        private int _confirmKickActor = -1;
        private Vector2 _playerScroll;
        private NetPlayer[] _playerSnapshot = new NetPlayer[0];
        private float _nextPlayerSnapshotTime;
        private float _nextClockUpdateTime;
        private string _clockText = "--:--:--";
        private bool _loggedGuiVisible;
        private Rect _window = new Rect(24f, 90f, 520f, 440f);

        private void Awake()
        {
            _showClock = Config.Bind("Display", "ShowClock", true, "Show the local session clock in the menu.");
            _compactUi = Config.Bind("Display", "Compact", false, "Use compact spacing in the menu.");
            _savedX = Config.Bind("Window", "X", 24f, "Saved horizontal position of the menu.");
            _savedY = Config.Bind("Window", "Y", 90f, "Saved vertical position of the menu.");
            _window.x = _savedX.Value;
            _window.y = _savedY.Value;
            Logger.LogInfo("Banana Menu loaded. Press F8 or H to open or close the menu.");
        }

        private void Start()
        {
            _performance = new PerformanceOptimizer(Config);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.H))
            {
                _visible = !_visible;
                Logger.LogInfo("Menu hotkey detected. Visible=" + _visible);
                if (!_visible) SaveSettings();
            }
            if (_performance != null) _performance.Tick();
            if (_visible && _showClock.Value && Time.unscaledTime >= _nextClockUpdateTime)
            {
                _clockText = System.DateTime.Now.ToString("HH:mm:ss");
                _nextClockUpdateTime = Time.unscaledTime + 1f;
            }
            UpdateTagGun();
        }

        private void OnDestroy()
        {
            if (_performance != null) _performance.RestoreOnShutdown();
        }

        private void OnGUI()
        {
            if (!_visible) return;
            if (!_loggedGuiVisible)
            {
                Logger.LogInfo("Menu GUI drawing started.");
                _loggedGuiVisible = true;
            }
            try
            {
                _window = GUI.Window(871204, _window, DrawWindow, "BANANA MENU  |  private session tools");
                _savedX.Value = _window.x;
                _savedY.Value = _window.y;
            }
            catch (System.Exception exception)
            {
                Logger.LogError("Menu GUI failed: " + exception);
                _visible = false;
            }
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_page == 0, "Session", GUI.skin.button)) _page = 0;
            if (GUILayout.Toggle(_page == 1, "Moderation", GUI.skin.button)) _page = 1;
            if (GUILayout.Toggle(_page == 2, "Display", GUI.skin.button)) _page = 2;
            if (GUILayout.Toggle(_page == 3, "Performance", GUI.skin.button)) _page = 3;
            if (GUILayout.Toggle(_page == 4, "About", GUI.skin.button)) _page = 4;
            if (GUILayout.Button("Close", GUILayout.Width(55f)))
            {
                _visible = false;
                SaveSettings();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(_compactUi.Value ? 4f : 10f);

            if (_page == 0)
            {
                DrawSessionStatus();
                GUILayout.Space(_compactUi.Value ? 2f : 8f);
                GUILayout.Label("F8 opens or hides this panel.");
                GUILayout.Label("Mouse: " + (Cursor.lockState == CursorLockMode.Locked ? "locked" : "unlocked"));
                GUILayout.Label("If locked, press Esc to unlock it, then click menu controls.");
            }
            else if (_page == 1)
            {
                DrawModeration();
            }
            else if (_page == 2)
            {
                _showClock.Value = GUILayout.Toggle(_showClock.Value, "Show local clock");
                _compactUi.Value = GUILayout.Toggle(_compactUi.Value, "Compact layout");
                if (_showClock.Value) GUILayout.Label("Local time: " + _clockText);
                GUILayout.Space(_compactUi.Value ? 2f : 8f);
                if (GUILayout.Button("Reset panel position"))
                {
                    _window.x = 24f;
                    _window.y = 90f;
                    _window.width = 520f;
                    _window.height = 440f;
                }
                if (GUILayout.Button("Save settings")) SaveSettings();
            }
            else if (_page == 3)
            {
                DrawPerformance();
            }
            else
            {
                GUILayout.Label("Banana Menu 0.1.0");
                GUILayout.Label("BepInEx menu for private Gorilla Tag sessions.");
                GUILayout.Label("Moderation actions require a private room and master status.");
                GUILayout.Label("No crash or client-disruption feature is included.");
            }

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }

        private void SaveSettings()
        {
            _savedX.Value = _window.x;
            _savedY.Value = _window.y;
            Config.Save();
        }

        private void DrawSessionStatus()
        {
            NetworkSystem session = NetworkSystem.Instance;
            GUILayout.Label("Session status");
            if (session == null)
            {
                GUILayout.Label("Waiting for Gorilla Tag network system...");
                return;
            }

            GUILayout.Label("Connection: " + (session.IsOnline ? "Online" : "Offline"));
            GUILayout.Label("Room: " + (session.InRoom ? (session.RoomName ?? "(unnamed)") : "Not in a room"));
            GUILayout.Label("Mode: " + (string.IsNullOrEmpty(session.GameModeString) ? "-" : session.GameModeString));
            GUILayout.Label("Room type: " + (session.SessionIsPrivate ? "Private" : "Public / not private"));
            GUILayout.Label("Players: " + (session.AllNetPlayers == null ? 0 : session.AllNetPlayers.Length));
        }

        private void DrawModeration()
        {
            NetworkSystem session;
            GorillaTagManager tagManager;
            bool canModerate = TryGetPrivateHost(out session, out tagManager);
            GUILayout.Label("Private room moderation");
            if (!canModerate)
            {
                _tagGunEnabled = false;
                _confirmTagAll = false;
                _confirmKickActor = -1;
                GUILayout.Label("Join a private room as its master to use these actions.");
                return;
            }

            GUILayout.Label("Host permission: active");
            bool tagMode = IsInfectionMode(tagManager);
            if (tagMode)
            {
                _tagGunEnabled = GUILayout.Toggle(_tagGunEnabled, "PC Tag Gun (center reticle + left click)");
                if (_tagGunEnabled) GUILayout.Label("Hide this menu before clicking a player.");
                if (GUILayout.Button("Tag all players")) _confirmTagAll = true;
                if (_confirmTagAll)
                {
                    GUILayout.Label("Confirm tagging every player in this private room?");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Confirm"))
                    {
                        TagAllPlayers(session, tagManager);
                        _confirmTagAll = false;
                    }
                    if (GUILayout.Button("Cancel")) _confirmTagAll = false;
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                _tagGunEnabled = false;
                GUILayout.Label("Tag actions are available in Infection mode.");
            }

            GUILayout.Space(6f);
            GUILayout.Label("Players");
            _playerScroll = GUILayout.BeginScrollView(_playerScroll, GUILayout.Height(125f));
            NetPlayer[] players = GetPlayerSnapshot(session);
            if (players != null)
            {
                foreach (NetPlayer player in players)
                {
                    if (player == null || player.IsNull || player.IsLocal) continue;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(player.NickName ?? "Unknown player");
                    if (GUILayout.Button("Kick", GUILayout.Width(60f))) _confirmKickActor = player.ActorNumber;
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();

            if (_confirmKickActor >= 0)
            {
                NetPlayer selected = FindPlayer(session, _confirmKickActor);
                if (selected == null)
                {
                    _confirmKickActor = -1;
                }
                else
                {
                    GUILayout.Label("Kick " + (selected.NickName ?? "this player") + " from the room?");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Confirm kick"))
                    {
                        if (TryGetPrivateHost(out session, out tagManager))
                            PhotonNetwork.CloseConnection(selected.GetPlayerRef());
                        _confirmKickActor = -1;
                    }
                    if (GUILayout.Button("Cancel")) _confirmKickActor = -1;
                    GUILayout.EndHorizontal();
                }
            }
        }

        private void UpdateTagGun()
        {
            if (!_tagGunEnabled || _visible || !Input.GetMouseButtonDown(0)) return;
            NetworkSystem session;
            GorillaTagManager tagManager;
            if (!TryGetPrivateHost(out session, out tagManager) || !IsInfectionMode(tagManager))
            {
                _tagGunEnabled = false;
                return;
            }
            Camera aimCamera = Camera.main;
            if (aimCamera == null) return;
            RaycastHit hit;
            Ray ray = aimCamera.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f));
            if (!Physics.Raycast(ray, out hit, 100f)) return;
            VRRig rig = hit.collider.GetComponentInParent<VRRig>();
            if (rig == null) return;
            NetPlayer target = rig.Creator;
            if (target == null || target.IsNull || target.IsLocal || tagManager.IsInfected(target)) return;
            tagManager.AddInfectedPlayer(target, true);
        }

        private static bool TryGetPrivateHost(out NetworkSystem session, out GorillaTagManager tagManager)
        {
            session = NetworkSystem.Instance;
            tagManager = null;
            if (session == null || !session.InRoom || !session.SessionIsPrivate || !session.IsMasterClient) return false;
            GorillaGameManager gameManager = GorillaGameManager.instance;
            tagManager = gameManager as GorillaTagManager;
            return true;
        }

        private static bool IsInfectionMode(GorillaTagManager tagManager)
        {
            if (tagManager == null) return false;
            GorillaGameModes.GameModeType type = tagManager.GameType();
            return type == GorillaGameModes.GameModeType.Infection || type == GorillaGameModes.GameModeType.InfectionCompetitive;
        }

        private static void TagAllPlayers(NetworkSystem session, GorillaTagManager tagManager)
        {
            if (!TryGetPrivateHost(out session, out tagManager) || !IsInfectionMode(tagManager)) return;
            NetPlayer[] players = session.AllNetPlayers;
            if (players == null) return;
            foreach (NetPlayer player in players)
            {
                if (player != null && !player.IsNull && !tagManager.IsInfected(player))
                    tagManager.AddInfectedPlayer(player, true);
            }
        }

        private static NetPlayer FindPlayer(NetworkSystem session, int actorNumber)
        {
            NetPlayer[] players = session.AllNetPlayers;
            if (players == null) return null;
            foreach (NetPlayer player in players)
                if (player != null && !player.IsNull && !player.IsLocal && player.ActorNumber == actorNumber) return player;
            return null;
        }

        private NetPlayer[] GetPlayerSnapshot(NetworkSystem session)
        {
            if (Time.unscaledTime >= _nextPlayerSnapshotTime)
            {
                NetPlayer[] current = session.AllNetPlayers;
                _playerSnapshot = current ?? new NetPlayer[0];
                _nextPlayerSnapshotTime = Time.unscaledTime + 0.5f;
            }
            return _playerSnapshot;
        }

        private void DrawPerformance()
        {
            if (_performance == null)
            {
                GUILayout.Label("Performance monitor is starting...");
                return;
            }

            GUILayout.Label("Live performance");
            GUILayout.Label("FPS: " + (_performance.FramesPerSecond > 0 ? _performance.FramesPerSecond.ToString() : "measuring..."));
            GUILayout.Label("Frame time: " + (_performance.FrameTimeMilliseconds > 0f ? _performance.FrameTimeMilliseconds.ToString("0.0") + " ms" : "measuring..."));
            GUILayout.Space(6f);
            bool enabled = GUILayout.Toggle(_performance.Enabled, "Enable PC performance profile");
            if (enabled != _performance.Enabled)
            {
                _performance.SetEnabled(enabled);
                Config.Save();
            }
            GUILayout.Label("Profile lowers shadows, anti-aliasing and LOD cost; it restores the prior values when disabled.");
            GUILayout.Label("Turn it off before using VR.");
        }
    }
}
