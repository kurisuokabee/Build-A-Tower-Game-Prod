using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TowerSectionRelocator : MonoBehaviour
{
    private class PixelBracketVisual
    {
        public GameObject gameObject;
        public MeshFilter meshFilter;
        public MeshRenderer meshRenderer;
        public Mesh mesh;
        public MaterialPropertyBlock propertyBlock;
    }

    [SerializeField] private TowerBuilding tower;
    [SerializeField] private TowerSectionGhost ghostPrefab;

    [Header("Merge Visuals")]
    [SerializeField] private Color mergedBracketColor = new Color(0.25f, 0.9f, 1f, 0.95f);
    [SerializeField] private Color mergeAnchorColor = new Color(1f, 0.85f, 0.25f, 0.95f);
    [SerializeField] private Color selectedSourceColor = new Color(1f, 1f, 1f, 0.95f);
    [SerializeField] private Color insertionLineColor = new Color(0.35f, 1f, 0.45f, 0.98f);
    [SerializeField] private Color swapHighlightColor = new Color(0.35f, 1f, 0.45f, 0.95f);
    [SerializeField, Min(0.01f)] private float pixelSize = 0.08f;
    [SerializeField, Min(1)] private int bracketThicknessPixels = 1;
    [SerializeField, Min(1)] private int bracketHookPixels = 3;
    [SerializeField, Min(1)] private int insertionArrowPixels = 2;
    [SerializeField] private float bracketHorizontalPadding = 0.14f;
    [SerializeField] private int bracketSortingOrder = 95;
    [SerializeField] private Material bracketMaterialOverride;
    [SerializeField] private bool showBracketsOnlyInRelocationMode = false;

    private TowerSection selectedSection;
    private TowerSection mergeAnchorSection;
    private Camera mainCamera;

    private readonly List<TowerSection> selectedGroup = new();
    private readonly List<TowerSectionGhost> draggedGhosts = new();
    private readonly List<PixelBracketVisual> bracketPool = new();
    private readonly List<Vector3> meshVertices = new();
    private readonly List<int> meshTriangles = new();

    private PixelBracketVisual relocationPreviewVisual;
    private TowerSection lastPreviewTarget;
    private bool lastPreviewInsertBelow;
    private bool lastPreviewIsSwap;
    private bool hasActivePreview;

    private Material fallbackBracketMaterial;
    private TowerRelocationMode subscribedRelocationMode;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (tower == null)
            tower = TowerBuilding.Instance;

        if (tower != null)
            tower.OnTowerSectionsChanged += RefreshMergeVisuals;

        TrySubscribeRelocationMode();

        RefreshMergeVisuals();
    }

    private void Start()
    {
        TrySubscribeRelocationMode();
    }

    private void TrySubscribeRelocationMode()
    {
        if (subscribedRelocationMode != null || TowerRelocationMode.Instance == null)
            return;

        subscribedRelocationMode = TowerRelocationMode.Instance;
        subscribedRelocationMode.OnModeChanged += HandleModeChanged;
    }

    private void OnDisable()
    {
        if (tower != null)
            tower.OnTowerSectionsChanged -= RefreshMergeVisuals;

        if (subscribedRelocationMode != null)
        {
            subscribedRelocationMode.OnModeChanged -= HandleModeChanged;
            subscribedRelocationMode = null;
        }

        CancelAll();
        HideAllBrackets();
        HideRelocationPreview();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < bracketPool.Count; i++)
        {
            if (bracketPool[i]?.mesh != null)
                Destroy(bracketPool[i].mesh);
        }

        if (relocationPreviewVisual?.mesh != null)
            Destroy(relocationPreviewVisual.mesh);

        if (fallbackBracketMaterial != null)
            Destroy(fallbackBracketMaterial);
    }

    private void Update()
    {
        if (tower == null)
        {
            tower = TowerBuilding.Instance;

            if (tower != null)
            {
                tower.OnTowerSectionsChanged += RefreshMergeVisuals;
                RefreshMergeVisuals();
            }
        }

        if (TowerSectionUI.IsHoldingSection)
            return;

        if (TowerSectionUI.IgnoreRelocatorClick)
        {
            TowerSectionUI.ClearRelocatorClick();
            return;
        }

        if (TowerRelocationMode.Instance == null ||
            !TowerRelocationMode.Instance.IsRelocationMode)
        {
            if (selectedSection != null || mergeAnchorSection != null)
                CancelAll();

            return;
        }

        if (Mouse.current == null)
            return;

        bool shiftHeld = IsShiftHeld();

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (shiftHeld && !IsPointerOverUI())
            {
                TryUnmergeSection();
            }
            else
            {
                CancelAll();
            }

            return;
        }

        if (!Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (selectedSection != null)
            {
                UpdateGhosts();
                UpdateRelocationPreview();
            }

            return;
        }

        if (IsPointerOverUI())
        {
            if (selectedSection != null || mergeAnchorSection != null)
                CancelAll();

            return;
        }

        if (shiftHeld)
        {
            TryHandleMergeClick();
            return;
        }

        ClearMergeAnchor();

        if (selectedSection == null)
            TrySelectSection();
        else
            TryRelocateSection();

        if (selectedSection != null)
        {
            UpdateGhosts();
            UpdateRelocationPreview();
        }
    }

    private void HandleModeChanged(bool relocationEnabled)
    {
        if (!relocationEnabled)
            CancelAll();

        RefreshMergeVisuals();
    }

    private bool IsShiftHeld()
    {
        return Keyboard.current != null &&
               (Keyboard.current.leftShiftKey.isPressed ||
                Keyboard.current.rightShiftKey.isPressed);
    }

    private Vector3 MousePosition()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return Vector3.zero;

        Vector3 position = mainCamera.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        position.z = 0f;
        return position;
    }

    private void TryHandleMergeClick()
    {
        if (tower == null)
            return;

        CancelMove();

        TowerSection clicked = tower.GetSectionAtPosition(MousePosition());

        if (clicked == null)
        {
            ClearMergeAnchor();
            return;
        }

        if (mergeAnchorSection == null)
        {
            mergeAnchorSection = clicked;
            TextPopup.Instance?.ShowPopup("Shift+Click an adjacent section to merge!");
            RefreshMergeVisuals();
            return;
        }

        if (tower.AreInSameGroup(mergeAnchorSection, clicked))
        {
            ClearMergeAnchor();
            return;
        }

        if (tower.MergeAdjacentSections(mergeAnchorSection, clicked))
        {
            SoundFXManager.Instance?.PlaySound("InsertTower", 0.5f, 0.2f, 50);
            TextPopup.Instance?.ShowPopup("Sections Merged!");
            ClearMergeAnchor();
            RefreshMergeVisuals();
        }
        else
        {
            mergeAnchorSection = clicked;
            TextPopup.Instance?.ShowPopup("Only adjacent sections can be merged!");
            RefreshMergeVisuals();
        }
    }

    private void TryUnmergeSection()
    {
        if (tower == null)
            return;

        TowerSection clicked = tower.GetSectionAtPosition(MousePosition());

        if (clicked == null || !clicked.IsMerged)
            return;

        CancelAll();

        if (tower.UnmergeSectionGroup(clicked))
        {
            SoundFXManager.Instance?.PlaySound("SpawnTower", 0.45f, 0.2f, 50);
            TextPopup.Instance?.ShowPopup("Sections Unmerged!");
            RefreshMergeVisuals();
        }
    }

    private void TrySelectSection()
    {
        if (tower == null || ghostPrefab == null)
            return;

        Vector3 mousePosition = MousePosition();

        selectedSection = tower.GetSectionAtPosition(mousePosition);

        if (selectedSection == null)
            return;

        tower.GetSectionGroup(selectedSection, selectedGroup);

        if (selectedGroup.Count == 0)
        {
            selectedSection = null;
            return;
        }

        for (int i = 0; i < selectedGroup.Count; i++)
        {
            TowerSectionGhost ghost = Instantiate(ghostPrefab);
            ghost.SetSprite(selectedGroup[i]);
            ghost.SetAlpha(0.5f);
            draggedGhosts.Add(ghost);
        }

        UpdateGhosts();
        RefreshMergeVisuals();
    }

    private void UpdateGhosts()
    {
        if (draggedGhosts.Count == 0 || selectedGroup.Count == 0)
            return;

        Vector3 basePosition = MousePosition();

        float totalHeight = 0f;

        for (int i = 0; i < selectedGroup.Count; i++)
        {
            if (selectedGroup[i] != null)
                totalHeight += selectedGroup[i].height;
        }

        float currentY = totalHeight * 0.5f;

        for (int i = 0; i < draggedGhosts.Count && i < selectedGroup.Count; i++)
        {
            TowerSection section = selectedGroup[i];
            TowerSectionGhost ghost = draggedGhosts[i];

            if (section == null || ghost == null)
                continue;

            currentY -= section.height * 0.5f;

            ghost.transform.position = basePosition + new Vector3(0f, currentY, 0f);

            currentY -= section.height * 0.5f;
        }
    }

    private void UpdateRelocationPreview()
    {
        if (tower == null || selectedSection == null || IsPointerOverUI())
        {
            HideRelocationPreview();
            return;
        }

        Vector3 mousePosition = MousePosition();
        TowerSection targetSection = tower.GetSectionAtPosition(mousePosition);

        if (targetSection == null ||
            tower.AreInSameGroup(selectedSection, targetSection))
        {
            HideRelocationPreview();
            return;
        }

        bool isSwap = !selectedSection.IsMerged && !targetSection.IsMerged;

        if (isSwap)
        {
            if (hasActivePreview &&
                lastPreviewIsSwap &&
                lastPreviewTarget == targetSection)
            {
                return;
            }

            if (tower.GetSectionGroupRange(targetSection, out int tgtStart, out int tgtEnd))
            {
                PixelBracketVisual preview = GetOrCreateRelocationPreview();
                BuildPixelBracketMesh(
                    preview,
                    tower.Sections,
                    tgtStart,
                    tgtEnd,
                    swapHighlightColor,
                    bracketSortingOrder + 2
                );

                lastPreviewTarget = targetSection;
                lastPreviewIsSwap = true;
                lastPreviewInsertBelow = false;
                hasActivePreview = true;
            }

            return;
        }

        bool insertBelowTarget = IsCursorInLowerHalfOfGroup(
            targetSection,
            mousePosition.y
        );

        if (!WouldRelocationChangeOrder(
            selectedSection,
            targetSection,
            insertBelowTarget,
            out int groupStart,
            out int groupEnd))
        {
            HideRelocationPreview();
            return;
        }

        if (hasActivePreview &&
            !lastPreviewIsSwap &&
            lastPreviewTarget == targetSection &&
            lastPreviewInsertBelow == insertBelowTarget)
        {
            return;
        }

        PixelBracketVisual insertionPreview = GetOrCreateRelocationPreview();
        BuildPixelInsertionLineMesh(
            insertionPreview,
            tower.Sections,
            groupStart,
            groupEnd,
            insertBelowTarget,
            insertionLineColor,
            bracketSortingOrder + 2
        );

        lastPreviewTarget = targetSection;
        lastPreviewIsSwap = false;
        lastPreviewInsertBelow = insertBelowTarget;
        hasActivePreview = true;
    }

    private bool WouldRelocationChangeOrder(
        TowerSection source,
        TowerSection target,
        bool insertBelowTarget,
        out int tgtStart,
        out int tgtEnd)
    {
        tgtStart = -1;
        tgtEnd = -1;

        if (tower == null ||
            !tower.GetSectionGroupRange(source, out int srcStart, out int srcEnd) ||
            !tower.GetSectionGroupRange(target, out tgtStart, out tgtEnd))
        {
            return false;
        }

        int groupCount = srcEnd - srcStart + 1;
        int rawInsertIndex = insertBelowTarget ? tgtEnd + 1 : tgtStart;

        int adjustedInsertIndex = rawInsertIndex > srcStart
            ? rawInsertIndex - groupCount
            : rawInsertIndex;

        adjustedInsertIndex = Mathf.Clamp(
            adjustedInsertIndex,
            0,
            tower.Sections.Count - groupCount
        );

        return adjustedInsertIndex != srcStart;
    }

    private void TryRelocateSection()
    {
        if (tower == null || selectedSection == null)
            return;

        Vector3 mousePosition = MousePosition();

        TowerSection targetSection = tower.GetSectionAtPosition(mousePosition);

        if (targetSection == null ||
            tower.AreInSameGroup(selectedSection, targetSection))
        {
            return;
        }

        bool insertBelowTarget = IsCursorInLowerHalfOfGroup(
            targetSection,
            mousePosition.y
        );

        tower.RelocateSectionOrGroup(
            selectedSection,
            targetSection,
            insertBelowTarget
        );

        FinishMove();
        RefreshMergeVisuals();
    }

    private bool IsCursorInLowerHalfOfGroup(TowerSection target, float mouseY)
    {
        if (tower == null ||
            !tower.GetSectionGroupRange(target, out int startIndex, out int endIndex))
        {
            return mouseY < target.transform.position.y;
        }

        IReadOnlyList<TowerSection> allSections = tower.Sections;
        TowerSection topSection = allSections[startIndex];
        TowerSection bottomSection = allSections[endIndex];

        float groupTop = topSection.transform.position.y + topSection.height * 0.5f;
        float groupBottom = bottomSection.transform.position.y - bottomSection.height * 0.5f;
        float groupCenterY = (groupTop + groupBottom) * 0.5f;

        return mouseY < groupCenterY;
    }

    private void RefreshMergeVisuals()
    {
        HideAllBrackets();

        if (tower == null)
            return;

        bool relocationActive =
            TowerRelocationMode.Instance != null &&
            TowerRelocationMode.Instance.IsRelocationMode;

        if (showBracketsOnlyInRelocationMode && !relocationActive)
            return;

        IReadOnlyList<TowerSection> allSections = tower.Sections;
        int usedBrackets = 0;
        int index = 0;

        while (index < allSections.Count)
        {
            TowerSection section = allSections[index];

            if (section == null || !section.IsMerged)
            {
                index++;
                continue;
            }

            int groupId = section.MergeGroupId;
            int start = index;

            while (index + 1 < allSections.Count &&
                   allSections[index + 1] != null &&
                   allSections[index + 1].MergeGroupId == groupId)
            {
                index++;
            }

            int end = index;

            if (end > start)
            {
                bool isSelectedSource =
                    relocationActive &&
                    selectedSection != null &&
                    selectedSection.IsMerged &&
                    selectedSection.MergeGroupId == groupId;

                PixelBracketVisual visual = GetOrCreateBracket(usedBrackets++);
                BuildPixelBracketMesh(
                    visual,
                    allSections,
                    start,
                    end,
                    isSelectedSource ? selectedSourceColor : mergedBracketColor,
                    isSelectedSource ? bracketSortingOrder + 1 : bracketSortingOrder
                );
            }

            index++;
        }

        if (relocationActive &&
            selectedSection != null &&
            !selectedSection.IsMerged &&
            tower.GetSectionGroupRange(selectedSection, out int selStart, out int selEnd))
        {
            PixelBracketVisual visual = GetOrCreateBracket(usedBrackets++);
            BuildPixelBracketMesh(
                visual,
                allSections,
                selStart,
                selEnd,
                selectedSourceColor,
                bracketSortingOrder + 1
            );
        }

        if (relocationActive &&
            mergeAnchorSection != null &&
            tower.GetSectionGroupRange(mergeAnchorSection, out int anchorStart, out int anchorEnd))
        {
            PixelBracketVisual visual = GetOrCreateBracket(usedBrackets++);
            BuildPixelBracketMesh(
                visual,
                allSections,
                anchorStart,
                anchorEnd,
                mergeAnchorColor,
                bracketSortingOrder + 1
            );
        }
    }

    private void BuildPixelBracketMesh(
        PixelBracketVisual visual,
        IReadOnlyList<TowerSection> allSections,
        int startIndex,
        int endIndex,
        Color color,
        int sortingOrder)
    {
        TowerSection topSection = allSections[startIndex];
        TowerSection bottomSection = allSections[endIndex];

        if (topSection == null || bottomSection == null)
            return;

        float maxHalfWidth = 0f;

        for (int i = startIndex; i <= endIndex; i++)
        {
            if (allSections[i] != null)
                maxHalfWidth = Mathf.Max(maxHalfWidth, allSections[i].width * 0.5f);
        }

        float pixel = Mathf.Max(0.01f, pixelSize);
        int thickness = Mathf.Max(1, bracketThicknessPixels);
        int hook = Mathf.Max(1, bracketHookPixels);

        float centerX = topSection.transform.position.x;
        float topY = topSection.transform.position.y + topSection.height * 0.5f;
        float bottomY = bottomSection.transform.position.y - bottomSection.height * 0.5f;

        float leftEdge = centerX - maxHalfWidth - bracketHorizontalPadding;
        float rightEdge = centerX + maxHalfWidth + bracketHorizontalPadding;

        int minY = Mathf.RoundToInt(bottomY / pixel);
        int maxY = Mathf.RoundToInt(topY / pixel) - 1;

        if (maxY < minY + thickness * 2)
            maxY = minY + thickness * 2;

        int leftX = Mathf.RoundToInt(leftEdge / pixel);
        int rightX = Mathf.RoundToInt(rightEdge / pixel) - 1;

        meshVertices.Clear();
        meshTriangles.Clear();

        // Left '[' bracket
        AddPixelRect(leftX, minY, thickness, maxY - minY + 1, pixel);
        AddPixelRect(leftX + thickness, maxY - thickness + 1, hook, thickness, pixel);
        AddPixelRect(leftX + thickness, minY, hook, thickness, pixel);

        // Right ']' bracket
        int rightBarX = rightX - thickness + 1;
        AddPixelRect(rightBarX, minY, thickness, maxY - minY + 1, pixel);
        AddPixelRect(rightBarX - hook, maxY - thickness + 1, hook, thickness, pixel);
        AddPixelRect(rightBarX - hook, minY, hook, thickness, pixel);

        ApplyMeshToVisual(visual, color, sortingOrder);
    }

    private void BuildPixelInsertionLineMesh(
        PixelBracketVisual visual,
        IReadOnlyList<TowerSection> allSections,
        int startIndex,
        int endIndex,
        bool insertBelowTarget,
        Color color,
        int sortingOrder)
    {
        TowerSection topSection = allSections[startIndex];
        TowerSection bottomSection = allSections[endIndex];

        if (topSection == null || bottomSection == null)
            return;

        float maxHalfWidth = 0f;

        for (int i = startIndex; i <= endIndex; i++)
        {
            if (allSections[i] != null)
                maxHalfWidth = Mathf.Max(maxHalfWidth, allSections[i].width * 0.5f);
        }

        float pixel = Mathf.Max(0.01f, pixelSize);
        int thickness = Mathf.Max(1, bracketThicknessPixels);
        int arrowSize = Mathf.Max(1, insertionArrowPixels);

        float centerX = topSection.transform.position.x;
        float seamY = insertBelowTarget
            ? bottomSection.transform.position.y - bottomSection.height * 0.5f
            : topSection.transform.position.y + topSection.height * 0.5f;

        float leftEdge = centerX - maxHalfWidth - bracketHorizontalPadding;
        float rightEdge = centerX + maxHalfWidth + bracketHorizontalPadding;

        int barY = Mathf.RoundToInt(seamY / pixel) - (thickness / 2);
        int leftX = Mathf.RoundToInt(leftEdge / pixel);
        int rightX = Mathf.RoundToInt(rightEdge / pixel) - 1;

        if (rightX <= leftX)
            rightX = leftX + 2;

        meshVertices.Clear();
        meshTriangles.Clear();

        // Main horizontal insertion bar
        AddPixelRect(leftX, barY, rightX - leftX + 1, thickness, pixel);

        // Inward pixel chevrons on left '>' and right '<'
        for (int step = 1; step <= arrowSize; step++)
        {
            int leftChevronX = leftX - step;
            int rightChevronX = rightX + step;

            AddPixelRect(leftChevronX, barY + thickness - 1 + step, thickness, thickness, pixel);
            AddPixelRect(leftChevronX, barY - step, thickness, thickness, pixel);

            AddPixelRect(rightChevronX, barY + thickness - 1 + step, thickness, thickness, pixel);
            AddPixelRect(rightChevronX, barY - step, thickness, thickness, pixel);
        }

        ApplyMeshToVisual(visual, color, sortingOrder);
    }

    private void ApplyMeshToVisual(
        PixelBracketVisual visual,
        Color color,
        int sortingOrder)
    {
        visual.gameObject.transform.position = Vector3.zero;

        visual.mesh.Clear();
        visual.mesh.SetVertices(meshVertices);
        visual.mesh.SetTriangles(meshTriangles, 0);
        visual.mesh.RecalculateBounds();

        visual.meshRenderer.sortingOrder = sortingOrder;
        visual.meshRenderer.GetPropertyBlock(visual.propertyBlock);
        visual.propertyBlock.SetColor("_Color", color);
        visual.meshRenderer.SetPropertyBlock(visual.propertyBlock);
    }

    private void AddPixelRect(
        int startX,
        int startY,
        int widthPixels,
        int heightPixels,
        float size)
    {
        for (int x = 0; x < widthPixels; x++)
        {
            for (int y = 0; y < heightPixels; y++)
            {
                AddPixel((startX + x) * size, (startY + y) * size, size);
            }
        }
    }

    private void AddPixel(float x, float y, float size)
    {
        int index = meshVertices.Count;

        meshVertices.Add(new Vector3(x, y, 0f));
        meshVertices.Add(new Vector3(x + size, y, 0f));
        meshVertices.Add(new Vector3(x + size, y + size, 0f));
        meshVertices.Add(new Vector3(x, y + size, 0f));

        meshTriangles.Add(index);
        meshTriangles.Add(index + 1);
        meshTriangles.Add(index + 2);

        meshTriangles.Add(index);
        meshTriangles.Add(index + 2);
        meshTriangles.Add(index + 3);
    }

    private Material GetActiveBracketMaterial()
    {
        if (bracketMaterialOverride != null)
            return bracketMaterialOverride;

        if (fallbackBracketMaterial == null)
            fallbackBracketMaterial = new Material(Shader.Find("Sprites/Default"));

        return fallbackBracketMaterial;
    }

    private PixelBracketVisual CreateVisualObject(string objectName)
    {
        Material activeMaterial = GetActiveBracketMaterial();

        GameObject visualObject = new GameObject(objectName);
        visualObject.transform.SetParent(transform, false);

        MeshFilter filter = visualObject.AddComponent<MeshFilter>();
        MeshRenderer renderer = visualObject.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = objectName;
        filter.mesh = mesh;

        renderer.sharedMaterial = activeMaterial;
        renderer.sortingOrder = bracketSortingOrder;

        return new PixelBracketVisual
        {
            gameObject = visualObject,
            meshFilter = filter,
            meshRenderer = renderer,
            mesh = mesh,
            propertyBlock = new MaterialPropertyBlock()
        };
    }

    private PixelBracketVisual GetOrCreateBracket(int index)
    {
        Material activeMaterial = GetActiveBracketMaterial();

        while (bracketPool.Count <= index)
        {
            bracketPool.Add(
                CreateVisualObject($"PixelMergeBracket_{bracketPool.Count}")
            );
        }

        PixelBracketVisual visual = bracketPool[index];
        visual.meshRenderer.sharedMaterial = activeMaterial;
        visual.gameObject.SetActive(true);
        return visual;
    }

    private PixelBracketVisual GetOrCreateRelocationPreview()
    {
        Material activeMaterial = GetActiveBracketMaterial();

        if (relocationPreviewVisual == null)
            relocationPreviewVisual = CreateVisualObject("PixelRelocationPreview");

        relocationPreviewVisual.meshRenderer.sharedMaterial = activeMaterial;
        relocationPreviewVisual.gameObject.SetActive(true);
        return relocationPreviewVisual;
    }

    private void HideRelocationPreview()
    {
        if (relocationPreviewVisual?.gameObject != null)
            relocationPreviewVisual.gameObject.SetActive(false);

        lastPreviewTarget = null;
        lastPreviewInsertBelow = false;
        lastPreviewIsSwap = false;
        hasActivePreview = false;
    }

    private void HideAllBrackets()
    {
        for (int i = 0; i < bracketPool.Count; i++)
        {
            if (bracketPool[i]?.gameObject != null)
                bracketPool[i].gameObject.SetActive(false);
        }
    }

    private void ClearMergeAnchor()
    {
        if (mergeAnchorSection == null)
            return;

        mergeAnchorSection = null;
        RefreshMergeVisuals();
    }

    private void CancelMove()
    {
        for (int i = 0; i < draggedGhosts.Count; i++)
        {
            if (draggedGhosts[i] != null)
                Destroy(draggedGhosts[i].gameObject);
        }

        draggedGhosts.Clear();
        selectedGroup.Clear();
        selectedSection = null;

        HideRelocationPreview();
        RefreshMergeVisuals();
    }

    private void CancelAll()
    {
        CancelMove();
        ClearMergeAnchor();
    }

    private void FinishMove()
    {
        CancelMove();
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject();
    }
}