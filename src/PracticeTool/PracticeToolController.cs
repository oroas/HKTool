
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HKPracticeTool
{
    public class PracticeToolController : MonoBehaviour
    {
        private bool _menuOpen = false;
        private bool _isLoading = false;
        private bool _uiBuilt = false;

        private float _prevTimeScale = 1f;
        private bool _prevCursorVisible = false;
        private CursorLockMode _prevCursorLock = CursorLockMode.None;

        private bool _hasPendingWarp = false;
        private string _pendingScene = null;
        private Vector2 _pendingNormalizedPos = new Vector2(0.5f, 0.5f);

        private GameObject _canvasGo;
        private Canvas _canvas;
        private RectTransform _panelRt;
        private RectTransform _mapViewportRt;
        private RectTransform _mapContentRt;
        private Text _titleText;
        private Text _hoverText;
        private Text _statusText;
        private Text _coordsText;

        private GameObject _mapViewGo;
        private GameObject _listViewGo;
        private RectTransform _listContentRt;
        private int _selectedTab = 0;

        private Font _hkFont;
        private Material _hkFontMat;
        private Sprite _whiteSprite;

        private float _mapZoom = 1.0f;
        private Vector2 _mapPan = Vector2.zero;
        private bool _isDraggingMap = false;
        private Vector2 _lastMousePos;

        private List<MapRoomNode> _worldMapRooms = new List<MapRoomNode>();
        private readonly List<GameObject> _spawnedMapButtons = new List<GameObject>();
        private readonly List<GameObject> _spawnedListButtons = new List<GameObject>();
        private bool _worldMapPopulated = false;

        private static readonly List<RegionGroup> SPECIAL_REGIONS = BuildSpecialRegions();

        private void Awake()
        {
            Logger.Log("[PTController] Awake");
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Logger.Log("[PTController] Start");
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            TryInitNativeUI();
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_canvasGo != null) Destroy(_canvasGo);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ToggleMenu();
            }

            if (_menuOpen)
            {
                HandleMapNavigation();
            }
        }

        private void ToggleMenu()
        {
            if (!_uiBuilt)
            {
                TryInitNativeUI();
            }

            _menuOpen = !_menuOpen;

            if (_menuOpen)
            {
                _prevTimeScale = Time.timeScale;
                _prevCursorVisible = Cursor.visible;
                _prevCursorLock = Cursor.lockState;

                Time.timeScale = 0f;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;

                if (_canvasGo != null)
                {
                    _canvasGo.SetActive(true);
                    if (!_worldMapPopulated)
                    {
                        PopulateWorldMap();
                    }
                    HighlightCurrentRoom();
                }
                Logger.Log("[PTController] Menu opened");
            }
            else
            {
                Time.timeScale = _prevTimeScale > 0f ? _prevTimeScale : 1f;
                Cursor.visible = _prevCursorVisible;
                Cursor.lockState = _prevCursorLock;

                if (_canvasGo != null)
                {
                    _canvasGo.SetActive(false);
                }
                Logger.Log("[PTController] Menu closed");
            }
        }

        private void TryInitNativeUI()
        {
            if (_uiBuilt) return;

            try
            {
                GrabGameFontAndSprites();

                if (EventSystem.current == null)
                {
                    var esGo = new GameObject("HKPracticeTool_EventSystem");
                    DontDestroyOnLoad(esGo);
                    esGo.AddComponent<EventSystem>();
                    esGo.AddComponent<StandaloneInputModule>();
                }

                _canvasGo = new GameObject("HKPracticeTool_Canvas");
                DontDestroyOnLoad(_canvasGo);

                _canvas = _canvasGo.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 32000;

                var scaler = _canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                _canvasGo.AddComponent<GraphicRaycaster>();

                var dimmerGo = CreateUIObj("Dimmer", _canvasGo.transform);
                StretchFull(dimmerGo.GetComponent<RectTransform>());
                var dimmerImg = dimmerGo.AddComponent<Image>();
                dimmerImg.sprite = _whiteSprite;
                dimmerImg.color = new Color(0.02f, 0.02f, 0.04f, 0.78f);

                var winGo = CreateUIObj("MainPanel", _canvasGo.transform);
                _panelRt = winGo.GetComponent<RectTransform>();
                _panelRt.anchorMin = new Vector2(0.06f, 0.06f);
                _panelRt.anchorMax = new Vector2(0.94f, 0.94f);
                _panelRt.offsetMin = Vector2.zero;
                _panelRt.offsetMax = Vector2.zero;

                var winBg = winGo.AddComponent<Image>();
                winBg.sprite = _whiteSprite;
                winBg.color = new Color(0.05f, 0.05f, 0.08f, 0.95f);

                var winOutline = winGo.AddComponent<Outline>();
                winOutline.effectColor = new Color(0.75f, 0.68f, 0.52f, 0.55f);
                winOutline.effectDistance = new Vector2(2f, -2f);

                var headerGo = CreateUIObj("Header", _panelRt);
                var headerRt = headerGo.GetComponent<RectTransform>();
                headerRt.anchorMin = new Vector2(0f, 0.91f);
                headerRt.anchorMax = new Vector2(1f, 1f);
                headerRt.offsetMin = new Vector2(16f, 0f);
                headerRt.offsetMax = new Vector2(-16f, -8f);

                _titleText = CreateHKText("Title", headerRt, "HALLOWNEST PRACTICE MAP", 34, TextAnchor.MiddleLeft,
                    new Color(0.95f, 0.90f, 0.75f, 1f));
                StretchFull(_titleText.GetComponent<RectTransform>());

                var closeBtn = CreateHKButton("CloseBtn", headerRt, "CLOSE [ENTER]", 18,
                    new Color(0.16f, 0.12f, 0.14f, 0.95f),
                    delegate { if (_menuOpen) ToggleMenu(); });
                var closeRt = closeBtn.GetComponent<RectTransform>();
                closeRt.anchorMin = new Vector2(0.84f, 0.15f);
                closeRt.anchorMax = new Vector2(1f, 0.85f);
                closeRt.offsetMin = Vector2.zero;
                closeRt.offsetMax = Vector2.zero;

                var tabBarGo = CreateUIObj("TabBar", _panelRt);
                var tabBarRt = tabBarGo.GetComponent<RectTransform>();
                tabBarRt.anchorMin = new Vector2(0f, 0.84f);
                tabBarRt.anchorMax = new Vector2(1f, 0.91f);
                tabBarRt.offsetMin = new Vector2(16f, 2f);
                tabBarRt.offsetMax = new Vector2(-16f, -2f);

                var hlg = tabBarGo.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                CreateHKButton("Tab_WorldMap", tabBarRt, "WORLD MAP (CLICK TO TELEPORT)", 18,
                    new Color(0.18f, 0.16f, 0.22f, 1f),
                    delegate { SwitchTab(0); });

                for (int i = 0; i < SPECIAL_REGIONS.Count; i++)
                {
                    int tabIdx = i + 1;
                    CreateHKButton("Tab_" + SPECIAL_REGIONS[i].Name, tabBarRt, SPECIAL_REGIONS[i].Name.ToUpper(), 16,
                        new Color(0.12f, 0.12f, 0.17f, 1f),
                        delegate { SwitchTab(tabIdx); });
                }

                var bodyGo = CreateUIObj("Body", _panelRt);
                var bodyRt = bodyGo.GetComponent<RectTransform>();
                bodyRt.anchorMin = new Vector2(0f, 0.08f);
                bodyRt.anchorMax = new Vector2(1f, 0.83f);
                bodyRt.offsetMin = new Vector2(16f, 4f);
                bodyRt.offsetMax = new Vector2(-16f, -4f);

                _mapViewGo = CreateUIObj("MapView", bodyRt);
                StretchFull(_mapViewGo.GetComponent<RectTransform>());
                var mapBg = _mapViewGo.AddComponent<Image>();
                mapBg.sprite = _whiteSprite;
                mapBg.color = new Color(0.02f, 0.02f, 0.035f, 1f);
                _mapViewGo.AddComponent<RectMask2D>();
                _mapViewportRt = _mapViewGo.GetComponent<RectTransform>();

                var mapContentGo = CreateUIObj("MapContent", _mapViewportRt);
                _mapContentRt = mapContentGo.GetComponent<RectTransform>();
                _mapContentRt.anchorMin = new Vector2(0.5f, 0.5f);
                _mapContentRt.anchorMax = new Vector2(0.5f, 0.5f);
                _mapContentRt.sizeDelta = new Vector2(2400f, 1600f);
                _mapContentRt.anchoredPosition = Vector2.zero;

                var zoomInBtn = CreateHKButton("ZoomIn", _mapViewportRt, "+", 24,
                    new Color(0.14f, 0.14f, 0.20f, 0.9f),
                    delegate { SetMapZoom(_mapZoom * 1.25f); });
                var ziRt = zoomInBtn.GetComponent<RectTransform>();
                ziRt.anchorMin = new Vector2(0.95f, 0.88f);
                ziRt.anchorMax = new Vector2(0.99f, 0.97f);
                ziRt.offsetMin = Vector2.zero;
                ziRt.offsetMax = Vector2.zero;

                var zoomOutBtn = CreateHKButton("ZoomOut", _mapViewportRt, "-", 24,
                    new Color(0.14f, 0.14f, 0.20f, 0.9f),
                    delegate { SetMapZoom(_mapZoom / 1.25f); });
                var zoRt = zoomOutBtn.GetComponent<RectTransform>();
                zoRt.anchorMin = new Vector2(0.95f, 0.78f);
                zoRt.anchorMax = new Vector2(0.99f, 0.87f);
                zoRt.offsetMin = Vector2.zero;
                zoRt.offsetMax = Vector2.zero;

                var resetBtn = CreateHKButton("ResetView", _mapViewportRt, "FIT", 15,
                    new Color(0.14f, 0.14f, 0.20f, 0.9f),
                    delegate { _mapZoom = 1.0f; _mapPan = Vector2.zero; ApplyMapTransform(); });
                var rsRt = resetBtn.GetComponent<RectTransform>();
                rsRt.anchorMin = new Vector2(0.94f, 0.69f);
                rsRt.anchorMax = new Vector2(0.99f, 0.77f);
                rsRt.offsetMin = Vector2.zero;
                rsRt.offsetMax = Vector2.zero;

                _listViewGo = CreateUIObj("ListView", bodyRt);
                StretchFull(_listViewGo.GetComponent<RectTransform>());
                var listBg = _listViewGo.AddComponent<Image>();
                listBg.sprite = _whiteSprite;
                listBg.color = new Color(0.03f, 0.03f, 0.05f, 0.95f);

                var scroll = _listViewGo.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.scrollSensitivity = 35f;

                var viewportGo = CreateUIObj("Viewport", _listViewGo.transform);
                StretchFull(viewportGo.GetComponent<RectTransform>());
                viewportGo.AddComponent<RectMask2D>();

                var listContentGo = CreateUIObj("Content", viewportGo.transform);
                _listContentRt = listContentGo.GetComponent<RectTransform>();
                _listContentRt.anchorMin = new Vector2(0f, 1f);
                _listContentRt.anchorMax = new Vector2(1f, 1f);
                _listContentRt.pivot = new Vector2(0.5f, 1f);
                _listContentRt.sizeDelta = new Vector2(0f, 0f);

                var grid = listContentGo.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(360f, 44f);
                grid.spacing = new Vector2(10f, 10f);
                grid.padding = new RectOffset(16, 16, 16, 16);
                grid.constraint = GridLayoutGroup.Constraint.Flexible;

                var csf = listContentGo.AddComponent<ContentSizeFitter>();
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                scroll.viewport = viewportGo.GetComponent<RectTransform>();
                scroll.content = _listContentRt;

                _listViewGo.SetActive(false);

                var footerGo = CreateUIObj("Footer", _panelRt);
                var footerRt = footerGo.GetComponent<RectTransform>();
                footerRt.anchorMin = new Vector2(0f, 0f);
                footerRt.anchorMax = new Vector2(1f, 0.08f);
                footerRt.offsetMin = new Vector2(16f, 6f);
                footerRt.offsetMax = new Vector2(-16f, -2f);

                _hoverText = CreateHKText("HoverInfo", footerRt, "Hover a room to inspect | Drag to pan | Scroll to zoom | Click room to teleport", 19,
                    TextAnchor.MiddleLeft, new Color(0.85f, 0.82f, 0.72f, 1f));
                var hoverRt = _hoverText.GetComponent<RectTransform>();
                hoverRt.anchorMin = new Vector2(0f, 0f);
                hoverRt.anchorMax = new Vector2(0.65f, 1f);
                hoverRt.offsetMin = Vector2.zero;
                hoverRt.offsetMax = Vector2.zero;

                _statusText = CreateHKText("StatusInfo", footerRt, "", 19,
                    TextAnchor.MiddleRight, new Color(0.95f, 0.80f, 0.40f, 1f));
                var statusRt = _statusText.GetComponent<RectTransform>();
                statusRt.anchorMin = new Vector2(0.65f, 0f);
                statusRt.anchorMax = new Vector2(1f, 1f);
                statusRt.offsetMin = Vector2.zero;
                statusRt.offsetMax = Vector2.zero;

                _canvasGo.SetActive(_menuOpen);
                _uiBuilt = true;
                Logger.Log("[PTController] Native HK UnityEngine.UI canvas built.");
            }
            catch (Exception ex)
            {
                Logger.LogError("TryInitNativeUI failed", ex);
            }
        }

        private void GrabGameFontAndSprites()
        {
            var uiTexts = Resources.FindObjectsOfTypeAll<Text>();
            for (int i = 0; i < uiTexts.Length; i++)
            {
                if (uiTexts[i] != null && uiTexts[i].font != null)
                {
                    string fname = uiTexts[i].font.name;
                    if (fname.IndexOf("Trajan", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fname.IndexOf("Perpetua", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _hkFont = uiTexts[i].font;
                        _hkFontMat = uiTexts[i].material;
                        break;
                    }
                    if (_hkFont == null)
                    {
                        _hkFont = uiTexts[i].font;
                        _hkFontMat = uiTexts[i].material;
                    }
                }
            }

            if (_hkFont == null)
            {
                var fonts = Resources.FindObjectsOfTypeAll<Font>();
                if (fonts != null && fonts.Length > 0)
                {
                    _hkFont = fonts[0];
                }
            }

            if (_hkFont == null)
            {
                _hkFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            var tex = new Texture2D(4, 4);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        }

        private void PopulateWorldMap()
        {
            for (int i = 0; i < _spawnedMapButtons.Count; i++)
            {
                if (_spawnedMapButtons[i] != null) Destroy(_spawnedMapButtons[i]);
            }
            _spawnedMapButtons.Clear();
            _worldMapRooms.Clear();

            bool loadedFromGameMap = TryReadGameMapRooms();
            if (!loadedFromGameMap || _worldMapRooms.Count == 0)
            {
                BuildFallbackWorldMapRooms();
            }

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < _worldMapRooms.Count; i++)
            {
                var r = _worldMapRooms[i];
                if (r.MapPos.x < minX) minX = r.MapPos.x;
                if (r.MapPos.x > maxX) maxX = r.MapPos.x;
                if (r.MapPos.y < minY) minY = r.MapPos.y;
                if (r.MapPos.y > maxY) maxY = r.MapPos.y;
            }

            float spanX = Mathf.Max(1f, maxX - minX);
            float spanY = Mathf.Max(1f, maxY - minY);
            float targetW = 1450f;
            float targetH = 740f;
            float scale = Mathf.Min(targetW / spanX, targetH / spanY);
            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;

            for (int i = 0; i < _worldMapRooms.Count; i++)
            {
                var room = _worldMapRooms[i];
                float uiX = (room.MapPos.x - centerX) * scale;
                float uiY = (room.MapPos.y - centerY) * scale;
                float uiW = Mathf.Clamp(room.MapSize.x * scale, 18f, 110f);
                float uiH = Mathf.Clamp(room.MapSize.y * scale, 14f, 70f);

                CreateMapRoomButton(room, new Vector2(uiX, uiY), new Vector2(uiW, uiH));
            }

            _worldMapPopulated = true;
            SetStatus("Loaded " + _worldMapRooms.Count + " map rooms");
        }

        private bool TryReadGameMapRooms()
        {
            try
            {
                GameMap gmComp = null;
                if (GameManager.instance != null && GameManager.instance.gameMap != null)
                {
                    gmComp = GameManager.instance.gameMap.GetComponent<GameMap>();
                }
                if (gmComp == null)
                {
                    gmComp = FindObjectOfType<GameMap>();
                }
                if (gmComp == null) return false;

                var areaObjects = new KeyValuePair<GameObject, Color>[]
                {
                    new KeyValuePair<GameObject, Color>(gmComp.areaDirtmouth,      new Color(0.55f, 0.55f, 0.62f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaCrossroads,     new Color(0.45f, 0.55f, 0.72f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaGreenpath,      new Color(0.32f, 0.68f, 0.42f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaFogCanyon,      new Color(0.68f, 0.45f, 0.72f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaFungalWastes,   new Color(0.72f, 0.65f, 0.35f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaCity,           new Color(0.36f, 0.54f, 0.82f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaWaterways,      new Color(0.28f, 0.62f, 0.60f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaCrystalPeak,    new Color(0.82f, 0.46f, 0.72f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaRestingGrounds, new Color(0.72f, 0.68f, 0.52f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaDeepnest,       new Color(0.34f, 0.36f, 0.48f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaAncientBasin,   new Color(0.38f, 0.42f, 0.52f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaKingdomsEdge,   new Color(0.68f, 0.72f, 0.76f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaQueensGardens,  new Color(0.26f, 0.60f, 0.44f, 0.90f)),
                    new KeyValuePair<GameObject, Color>(gmComp.areaCliffs,         new Color(0.52f, 0.50f, 0.56f, 0.90f)),
                };

                var seenScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int a = 0; a < areaObjects.Length; a++)
                {
                    GameObject areaGo = areaObjects[a].Key;
                    Color areaCol = areaObjects[a].Value;
                    if (areaGo == null) continue;

                    Transform t = areaGo.transform;
                    for (int c = 0; c < t.childCount; c++)
                    {
                        Transform child = t.GetChild(c);
                        if (child == null) continue;
                        string sceneName = child.name;
                        if (string.IsNullOrEmpty(sceneName) || sceneName.StartsWith("Area") || sceneName.Contains("Text"))
                            continue;
                        if (seenScenes.Contains(sceneName))
                            continue;

                        Vector2 size = new Vector2(1.2f, 0.8f);
                        SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                        if (sr != null && sr.bounds.size.x > 0.01f && sr.bounds.size.y > 0.01f)
                        {
                            size = new Vector2(sr.bounds.size.x, sr.bounds.size.y);
                        }

                        Vector3 pos = child.position;
                        seenScenes.Add(sceneName);
                        _worldMapRooms.Add(new MapRoomNode
                        {
                            SceneName = sceneName,
                            DisplayName = sceneName,
                            AreaName = areaGo.name,
                            MapPos = new Vector2(pos.x, pos.y),
                            MapSize = size,
                            AreaColor = areaCol
                        });
                    }
                }

                Logger.Log("[PTController] Read " + _worldMapRooms.Count + " rooms from GameMap.");
                return _worldMapRooms.Count > 0;
            }
            catch (Exception ex)
            {
                Logger.LogError("TryReadGameMapRooms failed", ex);
                return false;
            }
        }

        private void BuildFallbackWorldMapRooms()
        {
            AddFallbackArea("Howling Cliffs", new Color(0.52f, 0.50f, 0.56f, 0.9f), -12f, 10f, new string[] {
                "Cliffs_01", "Cliffs_02", "Cliffs_03", "Cliffs_04", "Cliffs_05", "Cliffs_06"
            });
            AddFallbackArea("Dirtmouth", new Color(0.55f, 0.55f, 0.62f, 0.9f), -4f, 10f, new string[] {
                "Town", "Tutorial_01"
            });
            AddFallbackArea("Crystal Peak", new Color(0.82f, 0.46f, 0.72f, 0.9f), 5f, 10f, new string[] {
                "Mines_01", "Mines_02", "Mines_03", "Mines_05", "Mines_10", "Mines_16", "Mines_18", "Mines_20", "Mines_29", "Mines_34"
            });
            AddFallbackArea("Greenpath", new Color(0.32f, 0.68f, 0.42f, 0.9f), -12f, 5f, new string[] {
                "Fungus1_01", "Fungus1_02", "Fungus1_03", "Fungus1_04", "Fungus1_06", "Fungus1_07", "Fungus1_09", "Fungus1_21", "Fungus1_31"
            });
            AddFallbackArea("Forgotten Crossroads", new Color(0.45f, 0.55f, 0.72f, 0.9f), -3f, 5f, new string[] {
                "Crossroads_01", "Crossroads_03", "Crossroads_04", "Crossroads_05", "Crossroads_07", "Crossroads_08", "Crossroads_09", "Crossroads_10", "Crossroads_12", "Crossroads_14", "Crossroads_ShamanTemple"
            });
            AddFallbackArea("Resting Grounds", new Color(0.72f, 0.68f, 0.52f, 0.9f), 6f, 5f, new string[] {
                "RestingGrounds_02", "RestingGrounds_04", "RestingGrounds_05", "RestingGrounds_06", "RestingGrounds_07", "RestingGrounds_08", "RestingGrounds_10"
            });
            AddFallbackArea("Queen's Gardens", new Color(0.26f, 0.60f, 0.44f, 0.9f), -14f, 0f, new string[] {
                "Fungus3_04", "Fungus3_10", "Fungus3_22", "Fungus3_23", "Fungus3_34", "Fungus3_40", "Fungus3_48"
            });
            AddFallbackArea("Fog Canyon", new Color(0.68f, 0.45f, 0.72f, 0.9f), -8f, 1f, new string[] {
                "Fungus3_01", "Fungus3_02", "Fungus3_25", "Fungus3_26", "Fungus3_27", "Fungus3_44"
            });
            AddFallbackArea("Fungal Wastes", new Color(0.72f, 0.65f, 0.35f, 0.9f), -3f, -1f, new string[] {
                "Fungus2_01", "Fungus2_03", "Fungus2_06", "Fungus2_12", "Fungus2_14", "Fungus2_15", "Fungus2_21", "Fungus2_26"
            });
            AddFallbackArea("City of Tears", new Color(0.36f, 0.54f, 0.82f, 0.9f), 4f, 0f, new string[] {
                "Ruins1_01", "Ruins1_03", "Ruins1_04", "Ruins1_05", "Ruins1_23", "Ruins1_24", "Ruins1_25", "Ruins1_28", "Ruins2_01", "Ruins2_04", "Ruins2_09", "Ruins2_10b"
            });
            AddFallbackArea("Kingdom's Edge", new Color(0.68f, 0.72f, 0.76f, 0.9f), 11f, -2f, new string[] {
                "Deepnest_East_01", "Deepnest_East_02", "Deepnest_East_03", "Deepnest_East_07", "Deepnest_East_08", "Deepnest_East_10", "Deepnest_East_12", "Deepnest_East_16"
            });
            AddFallbackArea("Deepnest", new Color(0.34f, 0.36f, 0.48f, 0.9f), -10f, -6f, new string[] {
                "Deepnest_01", "Deepnest_02", "Deepnest_03", "Deepnest_09", "Deepnest_10", "Deepnest_14", "Deepnest_26", "Deepnest_30", "Deepnest_39"
            });
            AddFallbackArea("Royal Waterways", new Color(0.28f, 0.62f, 0.60f, 0.9f), 3f, -5f, new string[] {
                "Waterways_01", "Waterways_02", "Waterways_04", "Waterways_05", "Waterways_08", "Waterways_14"
            });
            AddFallbackArea("Ancient Basin", new Color(0.38f, 0.42f, 0.52f, 0.9f), 3f, -10f, new string[] {
                "Abyss_01", "Abyss_02", "Abyss_03", "Abyss_04", "Abyss_06_Core", "Abyss_09", "Abyss_18", "Abyss_19"
            });
            AddFallbackArea("The Hive", new Color(0.84f, 0.68f, 0.24f, 0.9f), 11f, -8f, new string[] {
                "Hive_01", "Hive_02", "Hive_03", "Hive_05"
            });
        }

        private void AddFallbackArea(string areaName, Color col, float baseX, float baseY, string[] scenes)
        {
            int cols = 4;
            for (int i = 0; i < scenes.Length; i++)
            {
                int gx = i % cols;
                int gy = i / cols;
                _worldMapRooms.Add(new MapRoomNode
                {
                    SceneName = scenes[i],
                    DisplayName = scenes[i],
                    AreaName = areaName,
                    MapPos = new Vector2(baseX + gx * 1.4f, baseY - gy * 1.0f),
                    MapSize = new Vector2(1.2f, 0.8f),
                    AreaColor = col
                });
            }
        }

        private void CreateMapRoomButton(MapRoomNode room, Vector2 pos, Vector2 size)
        {
            var go = CreateUIObj("MapRoom_" + room.SceneName, _mapContentRt);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var img = go.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = room.AreaColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = room.AreaColor;
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(1f, 0.85f, 0.35f, 1f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            room.ButtonImage = img;
            room.ButtonRt = rt;

            MapRoomNode captured = room;
            btn.onClick.AddListener(delegate
            {
                Vector2 norm = new Vector2(0.5f, 0.5f);
                Vector2 localPt;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Input.mousePosition, null, out localPt))
                {
                    float u = Mathf.Clamp01((localPt.x / Mathf.Max(1f, rt.rect.width)) + 0.5f);
                    float v = Mathf.Clamp01((localPt.y / Mathf.Max(1f, rt.rect.height)) + 0.5f);
                    norm = new Vector2(u, v);
                }
                TeleportToScene(captured.SceneName, norm);
            });

            var trigger = go.AddComponent<EventTrigger>();
            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(delegate
            {
                if (_hoverText != null)
                {
                    _hoverText.text = captured.AreaName + "  —  " + captured.SceneName;
                }
            });
            trigger.triggers.Add(enterEntry);

            _spawnedMapButtons.Add(go);
        }

        private void HighlightCurrentRoom()
        {
            string active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            for (int i = 0; i < _worldMapRooms.Count; i++)
            {
                var r = _worldMapRooms[i];
                if (r.ButtonImage == null) continue;
                bool isCurrent = string.Equals(r.SceneName, active, StringComparison.OrdinalIgnoreCase);
                r.ButtonImage.color = isCurrent ? new Color(1f, 0.90f, 0.30f, 1f) : r.AreaColor;
            }
            if (_coordsText != null)
            {
                _coordsText.text = active;
            }
        }

        private void SwitchTab(int tabIdx)
        {
            _selectedTab = tabIdx;
            if (tabIdx == 0)
            {
                _mapViewGo.SetActive(true);
                _listViewGo.SetActive(false);
                if (!_worldMapPopulated) PopulateWorldMap();
            }
            else
            {
                _mapViewGo.SetActive(false);
                _listViewGo.SetActive(true);
                PopulateSpecialList(SPECIAL_REGIONS[tabIdx - 1]);
            }
        }

        private void PopulateSpecialList(RegionGroup region)
        {
            for (int i = 0; i < _spawnedListButtons.Count; i++)
            {
                if (_spawnedListButtons[i] != null) Destroy(_spawnedListButtons[i]);
            }
            _spawnedListButtons.Clear();

            for (int i = 0; i < region.Rooms.Count; i++)
            {
                RoomEntry entry = region.Rooms[i];
                var btn = CreateHKButton("Room_" + entry.SceneName, _listContentRt, entry.DisplayName, 18,
                    new Color(0.11f, 0.11f, 0.16f, 0.95f),
                    delegate { TeleportToScene(entry.SceneName, new Vector2(0.5f, 0.5f)); });
                _spawnedListButtons.Add(btn.gameObject);
            }
        }

        private void HandleMapNavigation()
        {
            if (_mapViewGo == null || !_mapViewGo.activeInHierarchy) return;

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float factor = scroll > 0f ? 1.15f : 0.87f;
                SetMapZoom(_mapZoom * factor);
            }

            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                _isDraggingMap = true;
                _lastMousePos = Input.mousePosition;
            }
            else if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
            {
                _isDraggingMap = false;
            }

            if (_isDraggingMap)
            {
                Vector2 cur = Input.mousePosition;
                Vector2 delta = cur - _lastMousePos;
                _lastMousePos = cur;
                _mapPan += delta;
                ApplyMapTransform();
            }
        }

        private void SetMapZoom(float z)
        {
            _mapZoom = Mathf.Clamp(z, 0.5f, 4.5f);
            ApplyMapTransform();
        }

        private void ApplyMapTransform()
        {
            if (_mapContentRt == null) return;
            _mapContentRt.localScale = new Vector3(_mapZoom, _mapZoom, 1f);
            _mapContentRt.anchoredPosition = _mapPan;
        }

        private void TeleportToScene(string sceneName, Vector2 normalizedRoomPos)
        {
            if (_isLoading || string.IsNullOrEmpty(sceneName)) return;

            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Logger.Log("[PTController] Teleport requested: " + sceneName + " (current=" + currentScene + ")");

            if (_menuOpen) ToggleMenu();

            if (string.Equals(currentScene, sceneName, StringComparison.OrdinalIgnoreCase))
            {
                WarpInCurrentScene(normalizedRoomPos);
                SetStatus("Warped within " + sceneName);
                return;
            }

            if (GameManager.instance != null)
            {
                if (GameManager.instance.IsInSceneTransition)
                {
                    Logger.Log("[PTController] Teleport ignored: GameManager is already in scene transition.");
                    SetStatus("Already transitioning...");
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
                    SetStatus("Teleport failed: " + ex.Message);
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

        private GameObject CreateUIObj(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private Text CreateHKText(string name, Transform parent, string text, int fontSize, TextAnchor align, Color col)
        {
            var go = CreateUIObj(name, parent);
            var t = go.AddComponent<Text>();
            t.font = _hkFont;
            if (_hkFontMat != null) t.material = _hkFontMat;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateHKButton(string name, Transform parent, string label, int fontSize, Color bgColor, UnityAction onClick)
        {
            var go = CreateUIObj(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = bgColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.75f, 0.68f, 0.52f, 0.35f);
            outline.effectDistance = new Vector2(1f, -1f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = new Color(0.30f, 0.26f, 0.16f, 1f);
            cb.pressedColor = new Color(0.55f, 0.45f, 0.20f, 1f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            btn.onClick.AddListener(onClick);

            var txt = CreateHKText("Label", go.transform, label, fontSize, TextAnchor.MiddleCenter,
                new Color(0.92f, 0.88f, 0.78f, 1f));
            StretchFull(txt.GetComponent<RectTransform>());

            return btn;
        }

        private void SetStatus(string msg)
        {
            if (_statusText != null) _statusText.text = msg;
            Logger.Log("[PTController] " + msg);
        }

        private static List<RegionGroup> BuildSpecialRegions()
        {
            return new List<RegionGroup>
            {
                new RegionGroup("White Palace", new List<RoomEntry>
                {
                    new RoomEntry("White_Palace_01",     "White Palace: Entrance"),
                    new RoomEntry("White_Palace_02",     "White Palace: Tower"),
                    new RoomEntry("White_Palace_03_hub", "White Palace: Hub"),
                    new RoomEntry("White_Palace_04",     "White Palace: Atrium"),
                    new RoomEntry("White_Palace_05",     "White Palace: Saw Room"),
                    new RoomEntry("White_Palace_06",     "White Palace: Right Wing"),
                    new RoomEntry("White_Palace_08",     "White Palace: Throne"),
                    new RoomEntry("White_Palace_09",     "White Palace: Workshop"),
                    new RoomEntry("White_Palace_14",     "Path of Pain: Entrance"),
                    new RoomEntry("White_Palace_15",     "Path of Pain: Central"),
                    new RoomEntry("White_Palace_16",     "Path of Pain: Saw Pits"),
                    new RoomEntry("White_Palace_17",     "Path of Pain: End"),
                }),
                new RegionGroup("Colosseum", new List<RoomEntry>
                {
                    new RoomEntry("Room_Colosseum_01",       "Colosseum: Entrance"),
                    new RoomEntry("Room_Colosseum_02",       "Colosseum: Trial 1"),
                    new RoomEntry("Room_Colosseum_03",       "Colosseum: Trial 2"),
                    new RoomEntry("Room_Colosseum_Gold",     "Colosseum: Trial 3"),
                }),
                new RegionGroup("Godhome", new List<RoomEntry>
                {
                    new RoomEntry("GG_Atrium",           "Godhome: Atrium"),
                    new RoomEntry("GG_Hall_of_Gods",     "GG: Hall of Gods"),
                    new RoomEntry("GG_Hollow_Knight",    "GG: Hollow Knight"),
                    new RoomEntry("GG_Pure_Vessel",      "GG: Pure Vessel"),
                    new RoomEntry("GG_Radiance",         "GG: Absolute Radiance"),
                    new RoomEntry("GG_Nightmare_King",   "GG: Nightmare King Grimm"),
                    new RoomEntry("GG_Hornet_1",         "GG: Hornet Protector"),
                    new RoomEntry("GG_Hornet_2",         "GG: Hornet Sentinel"),
                    new RoomEntry("GG_Mantis_Lords",     "GG: Mantis Lords"),
                    new RoomEntry("GG_Watcher_Knights",  "GG: Watcher Knights"),
                    new RoomEntry("GG_Soul_Master",      "GG: Soul Master"),
                    new RoomEntry("GG_False_Knight",     "GG: False Knight"),
                    new RoomEntry("GG_Broken_Vessel",    "GG: Broken Vessel"),
                    new RoomEntry("GG_Lost_Kin",         "GG: Lost Kin"),
                    new RoomEntry("GG_Grimm",            "GG: Troupe Master Grimm"),
                    new RoomEntry("GG_Nailsage_Sly",     "GG: Nailsage Sly"),
                    new RoomEntry("GG_Paintmaster_Sheo", "GG: Paintmaster Sheo"),
                    new RoomEntry("GG_Oro_Mato",         "GG: Oro & Mato"),
                }),
            };
        }
    }

    public class MapRoomNode
    {
        public string SceneName;
        public string DisplayName;
        public string AreaName;
        public Vector2 MapPos;
        public Vector2 MapSize;
        public Color AreaColor;
        public Image ButtonImage;
        public RectTransform ButtonRt;
    }

    public class RegionGroup
    {
        public string Name;
        public List<RoomEntry> Rooms;
        public RegionGroup(string name, List<RoomEntry> rooms)
        {
            Name = name;
            Rooms = rooms;
        }
    }

    public class RoomEntry
    {
        public string SceneName;
        public string DisplayName;
        public RoomEntry(string sceneName, string displayName)
        {
            SceneName = sceneName;
            DisplayName = displayName;
        }
    }
}
