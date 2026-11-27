using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HKPracticeTool
{
    public class PracticeToolController : MonoBehaviour
    {
        private bool _isLoading = false;
        private bool _hasPendingWarp = false;
        private string _pendingScene = null;
        private Vector2 _pendingNormalizedPos = new Vector2(0.5f, 0.5f);

        private float _cmdCheckTimer = 0f;
        private string _cmdPath;

        private void Awake()
        {
            Logger.Log("[PTController] Awake (headless terminal mode)");
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Logger.Log("[PTController] Start");
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            _cmdCheckTimer += Time.unscaledDeltaTime;
            if (_cmdCheckTimer >= 0.1f)
            {
                _cmdCheckTimer = 0f;
                CheckExternalCommand();
            }
        }

        private void CheckExternalCommand()
        {
            if (_cmdPath == null)
            {
                string dir = Path.GetDirectoryName(typeof(PracticeToolController).Assembly.Location);
                _cmdPath = Path.Combine(dir, "HKPracticeTool.cmd");
            }

            if (!File.Exists(_cmdPath)) return;

            try
            {
                string cmd = File.ReadAllText(_cmdPath).Trim();
                File.Delete(_cmdPath);

                if (cmd.StartsWith("warp ", StringComparison.OrdinalIgnoreCase))
                {
                    string sceneName = cmd.Substring(5).Trim();
                    TeleportToScene(sceneName, new Vector2(0.5f, 0.5f));
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("[PTController] CheckExternalCommand failed", ex);
            }
        }

        private void TeleportToScene(string sceneName, Vector2 normalizedRoomPos)
        {
            if (_isLoading || string.IsNullOrEmpty(sceneName)) return;

            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Logger.Log("[PTController] Teleport requested: " + sceneName + " (current=" + currentScene + ")");

            if (string.Equals(currentScene, sceneName, StringComparison.OrdinalIgnoreCase))
            {
                WarpInCurrentScene(normalizedRoomPos);
                return;
            }

            if (GameManager.instance != null)
            {
                if (GameManager.instance.IsInSceneTransition)
                {
                    Logger.Log("[PTController] Teleport ignored: GameManager is already in scene transition.");
                    return;
                }

                _isLoading = true;
                _hasPendingWarp = true;
                _pendingScene = sceneName;
                _pendingNormalizedPos = normalizedRoomPos;

                var info = new GameManager.SceneLoadInfo
                {
                    SceneName = sceneName,
                    EntryGateName = "left1",
                    EntryDelay = 0f,
                    Visualization = GameManager.SceneLoadVisualizations.Default,
                    AlwaysUnloadUnusedAssets = false,
                    WaitForSceneTransitionCameraFade = false,
                    PreventCameraFadeOut = true
                };

                try
                {
                    Logger.Log("[PTController] Calling BeginSceneTransition for " + sceneName +
                        " (gameState=" + GameManager.instance.gameState + ")");
                    GameManager.instance.BeginSceneTransition(info);
                    StartCoroutine(LoadingTimeoutGuard(sceneName));
                }
                catch (Exception ex)
                {
                    _isLoading = false;
                    _hasPendingWarp = false;
                    Logger.LogError("[PTController] BeginSceneTransition threw for " + sceneName, ex);
                }
            }
            else
            {
                StartCoroutine(FallbackLoadScene(sceneName));
            }
        }

        private IEnumerator LoadingTimeoutGuard(string sceneName)
        {
            float elapsed = 0f;
            while (_isLoading && elapsed < 8f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            if (_isLoading)
            {
                Logger.Log("[PTController] WARNING: Scene load timed out for " + sceneName + " - resetting _isLoading");
                _isLoading = false;
                _hasPendingWarp = false;
            }
        }

        private IEnumerator FallbackLoadScene(string sceneName)
        {
            _isLoading = true;
            var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op != null)
            {
                while (!op.isDone) yield return null;
            }
            _isLoading = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Logger.Log("[PTController] Scene loaded: " + scene.name);
            _isLoading = false;

            if (_hasPendingWarp && string.Equals(scene.name, _pendingScene, StringComparison.OrdinalIgnoreCase))
            {
                if (GameManager.instance != null && TransitionPoint.TransitionPoints != null && TransitionPoint.TransitionPoints.Count > 0)
                {
                    string currentGate = GameManager.instance.entryGateName;
                    bool foundGate = false;
                    for (int i = 0; i < TransitionPoint.TransitionPoints.Count; i++)
                    {
                        if (string.Equals(TransitionPoint.TransitionPoints[i].name, currentGate, StringComparison.Ordinal))
                        {
                            foundGate = true;
                            break;
                        }
                    }
                    if (!foundGate)
                    {
                        string fallbackGate = TransitionPoint.TransitionPoints[0].name;
                        GameManager.instance.entryGateName = fallbackGate;
                        Logger.Log("[PTController] Entry gate '" + currentGate + "' not found; using '" + fallbackGate + "'");
                    }
                }

                _hasPendingWarp = false;
                StartCoroutine(WarpAfterSceneReady(_pendingNormalizedPos));
            }
        }

        private IEnumerator WarpAfterSceneReady(Vector2 normalizedPos)
        {
            float waited = 0f;
            while (GameManager.instance != null && GameManager.instance.IsInSceneTransition && waited < 2.5f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;

            if (GameManager.instance != null && GameManager.instance.IsInSceneTransition)
            {
                Logger.Log("[PTController] WARNING: Transition still active after 2.5s, forcing fade-in and control recovery.");
                try
                {
                    GameManager.instance.FadeSceneIn();
                    if (GameCameras.instance != null && GameCameras.instance.cameraFadeFSM != null)
                        GameCameras.instance.cameraFadeFSM.SendEvent("FADE IN");
                    GameManager.instance.SetState(GlobalEnums.GameState.PLAYING);
                    if (HeroController.instance != null)
                        HeroController.instance.RegainControl();
                }
                catch (Exception ex)
                {
                    Logger.LogError("[PTController] Recovery failed", ex);
                }
            }

            if (HeroController.instance != null)
            {
                WarpInCurrentScene(normalizedPos);
            }
            else
            {
                Logger.Log("[PTController] WarpAfterSceneReady: HeroController.instance is null");
            }
        }

        private void WarpInCurrentScene(Vector2 normalizedPos)
        {
            if (HeroController.instance == null) return;

            Vector3 targetPos = HeroController.instance.transform.position;
            bool foundPos = false;

            if (GameManager.instance != null && GameManager.instance.tilemap != null)
            {
                float w = GameManager.instance.tilemap.width;
                float h = GameManager.instance.tilemap.height;
                if (w > 2f && h > 2f)
                {
                    float x = Mathf.Clamp(normalizedPos.x * w, 3f, w - 3f);
                    float y = Mathf.Clamp(normalizedPos.y * h, 3f, h - 3f);

                    int terrainMask = 1 << 8;
                    RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, y + 4f), Vector2.down, h, terrainMask);
                    if (hit.collider != null)
                    {
                        targetPos = new Vector3(hit.point.x, hit.point.y + 1.5f, 0f);
                        foundPos = true;
                    }
                    else
                    {
                        targetPos = new Vector3(x, y, 0f);
                        foundPos = true;
                    }
                }
            }

            if (!foundPos && TransitionPoint.TransitionPoints != null && TransitionPoint.TransitionPoints.Count > 0)
            {
                targetPos = TransitionPoint.TransitionPoints[0].transform.position;
                foundPos = true;
            }

            if (foundPos)
            {
                HeroController.instance.transform.position = targetPos;
                var rb = HeroController.instance.GetComponent<Rigidbody2D>();
                if (rb != null) rb.velocity = Vector2.zero;
                Logger.Log("[PTController] Hero positioned at " + targetPos);
            }
        }
    }
}
