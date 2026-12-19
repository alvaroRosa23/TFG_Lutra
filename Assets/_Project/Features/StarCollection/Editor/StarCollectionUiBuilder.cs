#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.ScriptableObjects;
using Lutra.Features.SafeZone;
using Lutra.Minigames;
using Lutra.UI.Components;

namespace Lutra.Features.StarCollection.EditorTools
{
    /// <summary>
    /// Monta la interfaz de la colección de estrellas con el arte propio del proyecto y copiando el
    /// estilo de lo que ya hay en cada escena:
    ///
    /// · <b>Lutra > StarFisher > Montar libro de colección</b> (con StarFisher.unity abierta): botón del
    ///   libro en el HUD (dibujo Libros) y el panel del libro, con una sección por rareza y casillas de
    ///   foto + nombre (candado <c>bloqueado</c> + "Sin descubrir" si no se ha pescado). Al tocar una
    ///   estrella se abre la tarjeta de captura (StarFisherView.ShowCollectionCard).
    /// · <b>Lutra > Zona Segura > Montar telescopio y constelación</b> (con Main.unity abierta): zona
    ///   táctil sobre el telescopio dibujado en el fondo (dentro de RoomContent) y el panel del cielo
    ///   donde se ve la constelación Lutra.
    ///
    /// Se pueden volver a ejecutar: si ya está montado, no duplica nada. Se deshace con Ctrl+Z.
    /// (Está dentro de LutraCore, por eso va entero en #if UNITY_EDITOR.)
    /// </summary>
    public static class StarCollectionUiBuilder
    {
        private const string LockSpritePath       = "Assets/Sprites/Minigames/bloqueado.png";
        private const string BookSpritePath       = "Assets/Sprites/Refugio_seguro/Objetos/Libros.png";
        private const string StarSpritePath       = "Assets/Sprites/Minigames/Star_fisher/star.png";
        private const string SkyBackgroundPath    = "Assets/Sprites/Minigames/Star_fisher/starfisher_background.png";
        private const string CatalogPath          = "Assets/_Project/Core/Data/ScriptableObjects/StarFIsher/StarCatalog.asset";

        // Telescopio en el arte de la habitación (3240 × 1920; RoomContent tiene el origen en el centro)
        private static readonly Vector2 TelescopeCenter = new Vector2(793f, -220f);
        private static readonly Vector2 TelescopeSize   = new Vector2(430f, 750f);
        private static readonly Vector2 LensOffset      = new Vector2(168f, 145f);

        // ── StarFisher: libro ──────────────────────────────────────────

        [MenuItem("Lutra/StarFisher/Montar libro de colección")]
        private static void BuildStarFisherBook()
        {
            var controller = Object.FindAnyObjectByType<StarFisherController>(FindObjectsInactive.Include);
            var view       = Object.FindAnyObjectByType<StarFisherView>(FindObjectsInactive.Include);
            if (controller == null || view == null)
            {
                EditorUtility.DisplayDialog("StarFisher", "Abre StarFisher.unity: no hay StarFisherController / StarFisherView.", "OK");
                return;
            }

            var lockSprite = _loadSprite(LockSpritePath);
            var bookSprite = _loadSprite(BookSpritePath);
            if (lockSprite == null || bookSprite == null)
            {
                EditorUtility.DisplayDialog("StarFisher", $"Faltan sprites: {LockSpritePath} o {BookSpritePath}.", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Montar libro de colección");
            int undoGroup = Undo.GetCurrentGroup();

            var viewSo       = new SerializedObject(view);
            var controllerSo = new SerializedObject(controller);
            var canvas       = view.GetComponentInParent<Canvas>(true);
            var canvasRt     = (RectTransform)canvas.transform;

            // Estilos que ya usa la escena
            var exitPanel   = viewSo.FindProperty("_exitConfirmPanel").objectReferenceValue as GameObject;
            var backdrop    = exitPanel != null ? exitPanel.GetComponent<Image>() : null;
            var box         = exitPanel != null ? exitPanel.transform.Find("Box")?.GetComponent<Image>() : null;
            var styleButton = viewSo.FindProperty("_exitCancelButton").objectReferenceValue as Button;
            var nameStyle   = viewSo.FindProperty("_revealName").objectReferenceValue as TextMeshProUGUI;
            var textStyle   = viewSo.FindProperty("_revealDescription").objectReferenceValue as TextMeshProUGUI;
            var hud         = viewSo.FindProperty("_hud").objectReferenceValue as CanvasGroup;
            var catalog     = controllerSo.FindProperty("_catalog").objectReferenceValue as StarCatalog;
            if (catalog == null) catalog = AssetDatabase.LoadAssetAtPath<StarCatalog>(CatalogPath);

            Color pageColor = box != null ? box.color : Color.white;
            // Texto claro sobre página oscura y al revés
            Color inkColor  = pageColor.grayscale < 0.5f ? new Color(0.96f, 0.95f, 0.88f) : new Color(0.15f, 0.17f, 0.2f);

            // 1. Botón del libro (en el HUD: se oculta con él), arriba a la derecha
            var bookButton = viewSo.FindProperty("_bookButton").objectReferenceValue as Button;
            if (bookButton == null)
            {
                Transform parent = hud != null ? hud.transform : canvasRt;
                var rt = _createRect("BookButton", parent);
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(150f, 150f);
                rt.anchoredPosition = new Vector2(-130f, -290f);   // debajo del contador de lanzamientos
                var img = Undo.AddComponent<Image>(rt.gameObject);
                img.sprite = bookSprite;
                img.preserveAspect = true;
                bookButton = Undo.AddComponent<Button>(rt.gameObject);
                bookButton.targetGraphic = img;
                viewSo.FindProperty("_bookButton").objectReferenceValue = bookButton;
                viewSo.ApplyModifiedProperties();
            }

            // 2. Libro
            var book = controllerSo.FindProperty("_book").objectReferenceValue as StarCollectionBookController;
            if (book == null) book = canvas.GetComponentInChildren<StarCollectionBookController>(true);
            if (book == null)
            {
                book = _buildBook(canvasRt, catalog, lockSprite, backdrop, box, styleButton, nameStyle, inkColor, pageColor);
                controllerSo.Update();
                controllerSo.FindProperty("_book").objectReferenceValue = book;
                controllerSo.ApplyModifiedProperties();
            }

            // El libro por encima de todo salvo el diálogo de salida
            var bookRt = book.transform;
            Undo.SetSiblingIndex(bookRt, canvasRt.childCount - 1, "StarBook");
            if (exitPanel != null && exitPanel.transform.parent == canvasRt)
                Undo.SetSiblingIndex(exitPanel.transform, canvasRt.childCount - 1, "ExitConfirmPanel");

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = book.gameObject;
            Debug.Log("[StarCollectionUiBuilder] Libro de colección montado en StarFisher. Guarda la escena.");
        }

        private static StarCollectionBookController _buildBook(RectTransform canvasRt, StarCatalog catalog, Sprite lockSprite,
            Image backdropStyle, Image boxStyle, Button buttonStyle, TextMeshProUGUI titleStyle, Color ink, Color page)
        {
            var root = _createRect("StarBook", canvasRt);
            _stretch(root);
            var bookView = Undo.AddComponent<StarCollectionBookView>(root.gameObject);
            var bookCtrl = Undo.AddComponent<StarCollectionBookController>(root.gameObject);

            // Fondo oscuro (como el del diálogo de salida) que tapa la partida
            var panel = _createRect("Panel", root);
            _stretch(panel);
            var panelImg = Undo.AddComponent<Image>(panel.gameObject);
            _copyImage(backdropStyle, panelImg, new Color(0.02f, 0.03f, 0.08f, 0.85f));
            panelImg.raycastTarget = true;

            // Página (como la caja del diálogo)
            var pageRt = _createRect("Page", panel);
            pageRt.anchorMin = Vector2.zero;
            pageRt.anchorMax = Vector2.one;
            pageRt.offsetMin = new Vector2(50f, 120f);
            pageRt.offsetMax = new Vector2(-50f, -170f);
            var pageImg = Undo.AddComponent<Image>(pageRt.gameObject);
            _copyImage(boxStyle, pageImg, page);

            var title = _createLabel("Title", pageRt, titleStyle, "Colección de estrellas", 60f, ink);
            _anchorTop(title.rectTransform, -40f, 80f, 40f);

            var counter = _createLabel("Counter", pageRt, titleStyle, "0/30 descubiertas", 38f, ink);
            _anchorTop(counter.rectTransform, -125f, 56f, 40f);
            var counterColor = ink; counterColor.a = 0.75f; counter.color = counterColor;

            // Lista con scroll
            var scrollRt = _createRect("ScrollView", pageRt);
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(20f, 180f);
            scrollRt.offsetMax = new Vector2(-20f, -200f);
            var viewport = _createRect("Viewport", scrollRt);
            _stretch(viewport);
            Undo.AddComponent<RectMask2D>(viewport.gameObject);
            var viewportImg = Undo.AddComponent<Image>(viewport.gameObject);  // recibe el arrastre
            viewportImg.color = new Color(1f, 1f, 1f, 0f);

            var content = _createRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot     = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var contentLayout = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
            contentLayout.padding = new RectOffset(10, 10, 10, 30);
            contentLayout.spacing = 36f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            var fitter = Undo.AddComponent<ContentSizeFitter>(content.gameObject);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = Undo.AddComponent<ScrollRect>(scrollRt.gameObject);
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 20f;

            // Cerrar
            var close = _createButton("CloseButton", pageRt, buttonStyle, "Cerrar");
            var closeRt = (RectTransform)close.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(0.5f, 0f);
            closeRt.pivot = new Vector2(0.5f, 0f);
            closeRt.sizeDelta = new Vector2(420f, 110f);
            closeRt.anchoredPosition = new Vector2(0f, 45f);

            // Plantillas (desactivadas, fuera de la lista)
            var section = _createRect("SectionTemplate", panel);
            section.anchorMin = section.anchorMax = new Vector2(0.5f, 0.5f);
            section.sizeDelta = new Vector2(860f, 400f);
            var sectionLayout = Undo.AddComponent<VerticalLayoutGroup>(section.gameObject);
            sectionLayout.spacing = 14f;
            sectionLayout.childControlWidth = true;
            sectionLayout.childControlHeight = true;
            sectionLayout.childForceExpandWidth = true;
            sectionLayout.childForceExpandHeight = false;

            var header = _createLabel("Header", section, titleStyle, "COMÚN 0/12", 42f, ink);
            header.alignment = TextAlignmentOptions.Left;
            var headerLayout = Undo.AddComponent<LayoutElement>(header.gameObject);
            headerLayout.preferredHeight = 60f;

            var grid = _createRect("Grid", section);
            var gridLayout = Undo.AddComponent<GridLayoutGroup>(grid.gameObject);
            gridLayout.cellSize = new Vector2(250f, 300f);
            gridLayout.spacing = new Vector2(22f, 22f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            section.gameObject.SetActive(false);

            var entry = _buildEntryTemplate(panel, boxStyle, lockSprite, titleStyle, ink, page);

            // Referencias de la vista y el controlador
            var so = new SerializedObject(bookView);
            so.FindProperty("_root").objectReferenceValue            = panel.gameObject;
            so.FindProperty("_closeButton").objectReferenceValue     = close;
            so.FindProperty("_counterLabel").objectReferenceValue    = counter;
            so.FindProperty("_listContainer").objectReferenceValue   = content;
            so.FindProperty("_entryPrefab").objectReferenceValue     = entry;
            so.FindProperty("_sectionTemplate").objectReferenceValue = section;
            so.FindProperty("_filterRarityButtons").arraySize = 0;
            so.ApplyModifiedProperties();

            var ctrlSo = new SerializedObject(bookCtrl);
            ctrlSo.FindProperty("_view").objectReferenceValue    = bookView;
            ctrlSo.FindProperty("_catalog").objectReferenceValue = catalog;
            ctrlSo.ApplyModifiedProperties();

            panel.gameObject.SetActive(false);
            return bookCtrl;
        }

        private static StarBookEntryView _buildEntryTemplate(RectTransform parent, Image boxStyle, Sprite lockSprite,
            TextMeshProUGUI textStyle, Color ink, Color page)
        {
            var card = _createRect("EntryTemplate", parent);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(250f, 300f);
            var cardImg = Undo.AddComponent<Image>(card.gameObject);
            // Un poco más oscura que la página para que se distinga
            Color.RGBToHSV(page, out float h, out float s, out float v);
            var cardColor = Color.HSVToRGB(h, s, Mathf.Clamp01(v * 0.9f)); cardColor.a = page.a;
            _copyImage(boxStyle, cardImg, cardColor);
            cardImg.raycastTarget = true;
            var group = Undo.AddComponent<CanvasGroup>(card.gameObject);

            var stripe = _createRect("RarityStripe", card);
            stripe.anchorMin = new Vector2(0.2f, 1f);
            stripe.anchorMax = new Vector2(0.8f, 1f);
            stripe.pivot = new Vector2(0.5f, 1f);
            stripe.sizeDelta = new Vector2(0f, 10f);
            stripe.anchoredPosition = new Vector2(0f, -14f);
            var stripeImg = Undo.AddComponent<Image>(stripe.gameObject);
            stripeImg.raycastTarget = false;

            var icon = _createRect("Icon", card);
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1f);
            icon.pivot = new Vector2(0.5f, 1f);
            icon.sizeDelta = new Vector2(170f, 170f);
            icon.anchoredPosition = new Vector2(0f, -36f);
            var iconImg = Undo.AddComponent<Image>(icon.gameObject);
            iconImg.sprite = lockSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var name = _createLabel("Name", card, textStyle, "Sin descubrir", 34f, ink);
            name.enableAutoSizing = true;
            name.fontSizeMin = 20f;
            name.fontSizeMax = 34f;
            var nameRt = name.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 0f);
            nameRt.anchorMax = new Vector2(1f, 0f);
            nameRt.pivot = new Vector2(0.5f, 0f);
            nameRt.sizeDelta = new Vector2(-24f, 80f);
            nameRt.anchoredPosition = new Vector2(0f, 12f);

            var entry = Undo.AddComponent<StarBookEntryView>(card.gameObject);
            var so = new SerializedObject(entry);
            so.FindProperty("_icon").objectReferenceValue         = iconImg;
            so.FindProperty("_rarityStripe").objectReferenceValue = stripeImg;
            so.FindProperty("_nameLabel").objectReferenceValue    = name;
            so.FindProperty("_lockedSprite").objectReferenceValue = lockSprite;
            so.FindProperty("_group").objectReferenceValue        = group;
            so.ApplyModifiedProperties();

            card.gameObject.SetActive(false);
            return entry;
        }

        // ── Zona Segura: telescopio y constelación ─────────────────────

        [MenuItem("Lutra/Zona Segura/Montar telescopio y constelación")]
        private static void BuildTelescope()
        {
            var view       = Object.FindAnyObjectByType<SafeZoneView>(FindObjectsInactive.Include);
            var controller = Object.FindAnyObjectByType<SafeZoneController>(FindObjectsInactive.Include);
            if (view == null || controller == null)
            {
                EditorUtility.DisplayDialog("Zona Segura", "Abre Main.unity: no hay SafeZoneView / SafeZoneController.", "OK");
                return;
            }

            var viewSo = new SerializedObject(view);
            var room   = viewSo.FindProperty("_room").objectReferenceValue as SafeZoneRoom;
            var content = room != null ? new SerializedObject(room).FindProperty("_content").objectReferenceValue as RectTransform : null;
            if (content == null)
            {
                EditorUtility.DisplayDialog("Zona Segura", "Monta antes la habitación (Lutra > Zona Segura > Montar habitación panorámica).", "OK");
                return;
            }

            var starSprite = _loadSprite(StarSpritePath);
            var skySprite  = _loadSprite(SkyBackgroundPath);
            var catalog    = AssetDatabase.LoadAssetAtPath<StarCatalog>(CatalogPath);

            Undo.SetCurrentGroupName("Montar telescopio y constelación");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Zona táctil del telescopio, justo encima del fondo (debajo de los huecos de objetos)
            var telescope = viewSo.FindProperty("_telescope").objectReferenceValue as TelescopeHotspot;
            if (telescope == null)
            {
                var rt = _createRect("Telescope", content);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = TelescopeSize;
                rt.anchoredPosition = TelescopeCenter;
                int lastBackground = 0;
                for (int i = 0; i < content.childCount; i++)
                    if (content.GetChild(i).name.StartsWith("Background_")) lastBackground = i;
                Undo.SetSiblingIndex(rt, lastBackground + 1, "Telescope");

                var hit = Undo.AddComponent<Image>(rt.gameObject);
                hit.color = new Color(1f, 1f, 1f, 0f);

                var sparkleRt = _createRect("Sparkle", rt);
                sparkleRt.anchorMin = sparkleRt.anchorMax = new Vector2(0.5f, 0.5f);
                sparkleRt.sizeDelta = new Vector2(110f, 110f);
                sparkleRt.anchoredPosition = LensOffset;
                var sparkle = Undo.AddComponent<Image>(sparkleRt.gameObject);
                sparkle.sprite = starSprite;
                sparkle.preserveAspect = true;
                sparkle.color = new Color(1f, 0.95f, 0.7f, 1f);
                sparkle.raycastTarget = false;

                telescope = Undo.AddComponent<TelescopeHotspot>(rt.gameObject);
                var tSo = new SerializedObject(telescope);
                tSo.FindProperty("_hitArea").objectReferenceValue = hit;
                tSo.FindProperty("_sparkle").objectReferenceValue = sparkle;
                tSo.ApplyModifiedProperties();

                viewSo.FindProperty("_telescope").objectReferenceValue = telescope;
                viewSo.ApplyModifiedProperties();
            }

            // 2. Cielo de la constelación (por encima de toda la pantalla, también de la barra inferior)
            var controllerSo = new SerializedObject(controller);
            var sky = controllerSo.FindProperty("_starSky").objectReferenceValue as StarSkyView;
            if (sky == null)
            {
                var buttonStyle = viewSo.FindProperty("_cancelBuyButton").objectReferenceValue as Button;
                var labelStyle  = viewSo.FindProperty("_coinsLabel").objectReferenceValue as TextMeshProUGUI;
                // En la pantalla (padre de Panel_Room), no en el objeto del controlador (100 × 100)
                var roomPanel = viewSo.FindProperty("_roomPanel").objectReferenceValue as GameObject;
                Transform screen = roomPanel != null && roomPanel.transform.parent != null ? roomPanel.transform.parent : view.transform;
                sky = _buildSky(screen, skySprite, buttonStyle, labelStyle);
                controllerSo.FindProperty("_starSky").objectReferenceValue = sky;
            }
            if (controllerSo.FindProperty("_starCatalog").objectReferenceValue == null)
                controllerSo.FindProperty("_starCatalog").objectReferenceValue = catalog;
            controllerSo.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            Selection.activeGameObject = telescope.gameObject;
            Debug.Log("[StarCollectionUiBuilder] Telescopio y constelación montados en la Zona Segura. Guarda la escena.");
        }

        private static StarSkyView _buildSky(Transform screen, Sprite background, Button buttonStyle, TextMeshProUGUI labelStyle)
        {
            var root = _createRect("StarSky", screen);
            _stretch(root);
            var canvas = Undo.AddComponent<Canvas>(root.gameObject);
            canvas.overrideSorting = true;
            canvas.sortingOrder = 50;
            Undo.AddComponent<GraphicRaycaster>(root.gameObject);

            var bg = _createRect("Background", root);
            _stretch(bg);
            var bgImg = Undo.AddComponent<Image>(bg.gameObject);
            bgImg.sprite = background;
            bgImg.color = background != null ? Color.white : new Color(0.03f, 0.04f, 0.12f, 1f);
            bgImg.raycastTarget = true;   // tapa la habitación
            if (background != null) Undo.AddComponent<CoverImage>(bg.gameObject);

            var veil = _createRect("Veil", root);
            _stretch(veil);
            var veilImg = Undo.AddComponent<Image>(veil.gameObject);
            veilImg.color = new Color(0.02f, 0.03f, 0.1f, 0.55f);
            veilImg.raycastTarget = false;

            var area = _createRect("SkyArea", root);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(30f, 230f);
            area.offsetMax = new Vector2(-30f, -330f);

            var title = _createLabel("Title", root, labelStyle, "Constelación Lutra", 72f, Color.white);
            _anchorTop(title.rectTransform, -140f, 110f, 60f);
            title.raycastTarget = false;

            var subtitle = _createLabel("Subtitle", root, labelStyle, "Todas las estrellas que has pescado, juntas en el cielo",
                                        38f, new Color(0.85f, 0.9f, 1f, 1f));
            _anchorTop(subtitle.rectTransform, -250f, 70f, 80f);
            subtitle.raycastTarget = false;

            var close = _createButton("CloseButton", root, buttonStyle, "Volver");
            var closeRt = (RectTransform)close.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(0.5f, 0f);
            closeRt.pivot = new Vector2(0.5f, 0f);
            closeRt.sizeDelta = new Vector2(420f, 120f);
            closeRt.anchoredPosition = new Vector2(0f, 80f);

            var sky = Undo.AddComponent<StarSkyView>(root.gameObject);
            var so = new SerializedObject(sky);
            so.FindProperty("_root").objectReferenceValue          = root.gameObject;
            so.FindProperty("_skyArea").objectReferenceValue       = area;
            so.FindProperty("_closeButton").objectReferenceValue   = close;
            so.FindProperty("_titleLabel").objectReferenceValue    = title;
            so.FindProperty("_subtitleLabel").objectReferenceValue = subtitle;
            so.ApplyModifiedProperties();

            root.gameObject.SetActive(false);
            return sky;
        }

        // ── Helpers ────────────────────────────────────────────────────

        private static TextMeshProUGUI _createLabel(string name, Transform parent, TextMeshProUGUI style, string text, float size, Color color)
        {
            var rt = _createRect(name, parent);
            var label = Undo.AddComponent<TextMeshProUGUI>(rt.gameObject);
            if (style != null)
            {
                label.font = style.font;
                label.fontSharedMaterial = style.fontSharedMaterial;
            }
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static Button _createButton(string name, Transform parent, Button style, string text)
        {
            var rt = _createRect(name, parent);
            var img = Undo.AddComponent<Image>(rt.gameObject);
            var styleImg = style != null ? style.GetComponent<Image>() : null;
            _copyImage(styleImg, img, Color.white);
            var button = Undo.AddComponent<Button>(rt.gameObject);
            button.targetGraphic = img;
            if (style != null)
            {
                button.transition = style.transition;
                button.colors = style.colors;
            }

            var styleLabel = style != null ? style.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            var label = _createLabel("Text (TMP)", rt, styleLabel, text,
                                     styleLabel != null ? styleLabel.fontSize : 48f,
                                     styleLabel != null ? styleLabel.color : Color.black);
            _stretch(label.rectTransform);
            return button;
        }

        private static void _copyImage(Image style, Image target, Color fallbackColor)
        {
            if (style != null)
            {
                target.sprite = style.sprite;
                target.type   = style.type;
                target.pixelsPerUnitMultiplier = style.pixelsPerUnitMultiplier;
                target.color  = style.color;
            }
            else target.color = fallbackColor;
        }

        private static void _anchorTop(RectTransform rt, float y, float height, float sideMargin)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-sideMargin * 2f, height);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private static RectTransform _createRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, name);
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void _stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Sprite _loadSprite(string path)
            => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }
}
#endif
