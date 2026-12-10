using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;


// The prefab is authored in its closed pose
// +X toward the leaves and the binding runns along local Z
public class Psalter : MonoBehaviour {
    // Named components of the Psalter's prefab
    public struct PsalterComponent {
        public const string Spine = "Spine";
        public const string BackCover = "BackCover";
        public const string FrontCoverPivot = "FrontCoverPivot";
        public const string FrontCover = "FrontCover";
        public const string FrontCoverCanvas = "Canvas";
        public const string LeafSpawnRef = "LeafSpawnRef";
    }
    // Psalter's components
    private GameObject spine;
    private GameObject backCover;
    private GameObject frontCoverPivot;
    private GameObject frontCover;
    private Canvas frontCoverCanvas;
    private GameObject leafSpawnRef;
    // Leaves and their pivots
    private List<Leaf> leaves;
    private List<Transform> leafPivots;
    // Track moving components: leaves, front cover, and spine
    private float openAmount = 0f;
    private int turnedLeafCount = 0;
    private float topLeafRotateAmount = 0f;
    private Vector3 closedSpinePosition;
    private Vector3 closedFrontCoverPivotPosition;
    private float appliedOpenAmount = -1f;
    private int appliedTurnedLeafCount = -1;
    private float appliedTopLeafRotateAmount = -1f;
    private bool animInProgress = false;
    private bool initialized = false;


    [SerializeField]
    private BaseMiracleDefinition[] testMiracles = Array.Empty<BaseMiracleDefinition>();
    //+Z points out of the shield, +Y points up.
    [SerializeField] private Transform castOrigin;
    private BaseMiracleEffect activeEffect;
    [SerializeField] private TraceRecognizer traceRecognizer;
    private BaseMiracleDefinition pendingMiracle;

    ////////////// Public section
    public GameObject leafPrefab;
    public bool isOpen { get; private set; }
    public GameObject frontCoverLayoutPrefab;
    public InputActionReference openAction;
    public InputActionReference closeAction;
    public InputActionReference nextPageAction;
    public InputActionReference previousPageAction;
    public InputActionReference castAction;
    public float openAnimDuration;
    public float closeAnimDuration;
    public float nextPageAnimDuration;
    public float previousPageAnimDuration;

    ////////////// Private helpers
    // Subscribe only while this is enabled
    private void BindAction(InputActionReference reference, Action<InputAction.CallbackContext> callback) {
        if (reference == null || reference.action == null) { return; }
        reference.action.performed += callback;
        reference.action.Enable();
    }

    private void UnbindAction(InputActionReference reference, Action<InputAction.CallbackContext> callback) {
        if (reference == null || reference.action == null) { return; }
        reference.action.performed -= callback;
    }

    private void OnOpenPerformed(InputAction.CallbackContext ctx) {
        if (initialized) { Open(openAnimDuration, () => {}); }
    }
    private void OnClosePerformed(InputAction.CallbackContext ctx) {
        if (initialized) { Close(closeAnimDuration, () => {}); }
    }
    private void OnNextPagePerformed(InputAction.CallbackContext ctx) {
        if (initialized) { NextPage(nextPageAnimDuration, () => {}); }
    }
    private void OnPreviousPagePerformed(InputAction.CallbackContext ctx) {
        if (initialized) { PreviousPage(previousPageAnimDuration, () => {}); }
    }
    private void OnCastPerformed(InputAction.CallbackContext ctx) {
        if (!TryCastCurrentMiracle()) {
            Debug.Log("Psalter: Gesture rejected. Check the current spread, gesture asset and recognizer.", this);
        }
    }

    // [ContextMenu("Cast Current Miracle (Play Mode)")]
    // private void TestCastCurrentMiracle() {
    //     if (Application.isPlaying) {
    //         BaseMiracleDefinition miracle = GetCurrentMiracle();
    //         if (miracle) { CastMiracle(miracle); }
    //     }
    // }

    private void ClearActiveEffect() {
        if (activeEffect) {
            activeEffect.gameObject.SetActive(false);
            Destroy(activeEffect.gameObject);
        }
        activeEffect = null;
    }

    private bool CastMiracle(BaseMiracleDefinition miracle) {
        if (!miracle.effect || !miracle.effect.gameObject.activeSelf || !miracle.effect.enabled) {
            Debug.LogWarning($"Psalter: {miracle.miracleName} needs an active, enabled effect prefab.", this);
            return false;
        }

        Transform origin = castOrigin ? castOrigin : transform;
        if (!origin.gameObject.activeInHierarchy) {
            Debug.LogWarning("Psalter: Cast Origin is inactive.", this);
            return false;
        }
        // The effect prefab is an instance, never shared runtime state on the asset.
        BaseMiracleEffect effect = Instantiate(miracle.effect, origin, false);
        effect.transform.localPosition = Vector3.zero;
        effect.transform.localRotation = Quaternion.identity;
        ClearActiveEffect();
        activeEffect = effect;
        effect.Cast();
        Debug.Log($"Psalter: Cast {miracle.miracleName}.", this);
        return true;
    }

    // Calculate proper pose and apply it
    private void ApplyBookPose() {
        openAmount = Mathf.Clamp01(openAmount);
        turnedLeafCount = Mathf.Clamp(turnedLeafCount, 0, leaves.Count);
        topLeafRotateAmount = Mathf.Clamp01(topLeafRotateAmount);
        if (turnedLeafCount == leaves.Count) { topLeafRotateAmount = 0f; }

        Quaternion spineRotation = Quaternion.AngleAxis(90f * openAmount, Vector3.forward);
        Quaternion coverRotation = Quaternion.AngleAxis(180f * openAmount, Vector3.forward);

        // Avoid a prefab hierarchy change by keeping the spine a root child 
        Vector3 spineHinge = closedSpinePosition;
        spineHinge.y = backCover.transform.localPosition.y;

        // For the `Psalter`'s prefab, the closed spine touches the back cover at +X
        Vector3 spineContactOffset = new Vector3(
            spine.transform.localScale.x / 2f,
            closedSpinePosition.y - spine.transform.localScale.y / 2f - spineHinge.y,
            0f
        );
        float hingeShiftX = spineContactOffset.x - (spineRotation * spineContactOffset).x;
        Vector3 movedSpineHinge = spineHinge + Vector3.right * hingeShiftX;

        spine.transform.localRotation = spineRotation;
        spine.transform.localPosition = movedSpineHinge + spineRotation * (closedSpinePosition - spineHinge);

        Vector3 closedSpineCorner = closedSpinePosition + new Vector3(
            spine.transform.localScale.x / 2f,
            spine.transform.localScale.y / 2f,
            0f
        );
        Vector3 spineCorner = movedSpineHinge + spineRotation * (closedSpineCorner - spineHinge);
        Vector3 coverInnerEdgeOffset = frontCover.transform.localPosition;
        coverInnerEdgeOffset.x -= frontCover.transform.localScale.x / 2f;
        Vector3 closedCoverJoint = closedFrontCoverPivotPosition + coverInnerEdgeOffset;
        
        float jointOffset = Mathf.Lerp(
            closedCoverJoint.y - closedSpineCorner.y,
            spine.transform.localScale.x / 2f,
            openAmount
        );
        Vector3 coverJoint = spineCorner + coverRotation * (Vector3.up * jointOffset);
        coverJoint.z = closedCoverJoint.z;

        frontCoverPivot.transform.localRotation = coverRotation;
        frontCoverPivot.transform.localPosition = coverJoint - coverRotation * coverInnerEdgeOffset;

        UpdateLeafPositions(coverRotation);
        isOpen = openAmount >= 1f;
        appliedOpenAmount = openAmount;
        appliedTurnedLeafCount = turnedLeafCount;
        appliedTopLeafRotateAmount = topLeafRotateAmount;
    }

    // Update all leaf positions w.r.t the front cover's rotation and the current top unturned leaf's rotation amount
    private void UpdateLeafPositions(Quaternion cover_rotation) {
        float leafHeight = leafPrefab.transform.localScale.y;
        float backCoverTop = backCover.transform.localPosition.y + backCover.transform.localScale.y / 2f;
        float frontCoverBottomOffset = frontCover.transform.localPosition.y - frontCover.transform.localScale.y / 2f;

        int topLeafIndex = leaves.Count - turnedLeafCount - 1;
        for (int i = 0; i < leafPivots.Count; i++) {
            Transform pivot = leafPivots[i];
            if (i >= leaves.Count - turnedLeafCount) {
                // Turned leaves follow the front cover's inside face
                // The first turned leaf is closest to the cover
                int stackIndex = leaves.Count - 1 - i;
                Vector3 offset = Vector3.up * (
                    frontCoverBottomOffset - (stackIndex + 0.5f) * leafHeight
                );
                pivot.localPosition = frontCoverPivot.transform.localPosition + cover_rotation * offset;
                pivot.localRotation = cover_rotation;
            } else {
                // Unturned leaves stay on the back cover
                Vector3 pivotPosition = closedFrontCoverPivotPosition;
                pivotPosition.y = backCoverTop + (i + 0.5f) * leafHeight;
                pivot.localPosition = pivotPosition;
                pivot.localRotation = Quaternion.identity;

                if (i == topLeafIndex && topLeafRotateAmount > 0f) {
                    // Interpolate to the next slot on the turned stack
                    // Keeps both endpoints identical to the regular stacked poses
                    Vector3 offset = Vector3.up * (
                        frontCoverBottomOffset - (turnedLeafCount + 0.5f) * leafHeight
                    );
                    Vector3 turnedPosition = frontCoverPivot.transform.localPosition + cover_rotation * offset;
                    pivot.localPosition = Vector3.Lerp(
                        pivotPosition, turnedPosition, topLeafRotateAmount
                    );
                    pivot.localRotation = Quaternion.AngleAxis(
                        180f * openAmount * topLeafRotateAmount, Vector3.forward
                    );
                }
            }
        }
    }

    // Update Psalter's thickness to number of leaves present
    private void UpdateBookThickness() {
        float leafHeight = leafPrefab.transform.localScale.y;
        float stackHeight = leaves.Count * leafHeight;
        float backCoverHeight = backCover.transform.localScale.y;
        float frontCoverHeight = frontCover.transform.localScale.y;

        float backCoverTop = backCover.transform.localPosition.y + backCoverHeight / 2f;
        float backCoverBottom = backCoverTop - backCoverHeight;

        // hinge height from the cover's closed-state offset
        float frontCoverBottomOffset = frontCover.transform.localPosition.y - frontCoverHeight / 2f;
        Vector3 pivotPosition = closedFrontCoverPivotPosition;
        pivotPosition.y = backCoverTop + stackHeight - frontCoverBottomOffset;
        closedFrontCoverPivotPosition = pivotPosition;

        // Span from the bottom of the back cover to the top of the front cover when closed
        float frontCoverTop = backCoverTop + stackHeight + frontCoverHeight;
        Vector3 spineScale = spine.transform.localScale;
        spineScale.y = frontCoverTop - backCoverBottom;
        spine.transform.localScale = spineScale;

        Vector3 spinePosition = closedSpinePosition;
        spinePosition.y = backCoverBottom + spineScale.y / 2f;
        closedSpinePosition = spinePosition;
        ApplyBookPose();
    }

    /*
    Instead of depending on setting needed reference points
    from the inspector via serialized public `GameObject`
    fields, set them based on name of child components

    also initialize input
    */
    private void Initialize() {
        if (initialized && leaves != null) { return; }
        initialized = false;

        for (int i = 0; i < transform.childCount; i++) {
            GameObject child = transform.GetChild(i).gameObject;
            switch (child.name) {
                case PsalterComponent.Spine: {
                    spine = child;
                    break;
                }
                case PsalterComponent.BackCover: {
                    backCover = child;
                    break;
                }
                case PsalterComponent.FrontCoverPivot: {
                    frontCoverPivot = child;
                    break;
                }
                case PsalterComponent.LeafSpawnRef: {
                    leafSpawnRef = child;
                    break;
                }
                
            }
        }
        // FrontCover is nested beneath its hinge, not beneath the root
        // A general solution would require a full recursive search
        if (frontCoverPivot != null) {
            Transform cover = frontCoverPivot.transform.Find(PsalterComponent.FrontCover);
            if (cover != null) {
                frontCover = cover.gameObject;
                frontCoverCanvas = cover.Find(PsalterComponent.FrontCoverCanvas).GetComponent<Canvas>();
            }
        }

        if (spine == null || backCover == null || frontCoverPivot == null || frontCover == null || frontCoverCanvas == null || leafSpawnRef == null || leafPrefab == null) {
            Debug.LogError("Psalter: Missing a required child or leaf prefab.", this);
            return;
        }

        leaves = new List<Leaf>();
        leafPivots = new List<Transform>();
        closedSpinePosition = spine.transform.localPosition;
        closedFrontCoverPivotPosition = frontCoverPivot.transform.localPosition;
        isOpen = false;
        animInProgress = false;
        // Finish and update thickness
        initialized = true;
        UpdateBookThickness();
    }

    // Number the physical page faces in reading order, starting from 1
    private void UpdatePageNumbers() {
        for (int i = 0; i < leaves.Count; i++) {
            int frontPageNumber = 2 * (leaves.Count - 1 - i) + 1;
            BasePsalterLeafContent? f = leaves[i].GetFrontContent();
            BasePsalterLeafContent? b = leaves[i].GetBackContent();
            if (f) { f.SetPageNumber(frontPageNumber); }
            if (b) { b.SetPageNumber(frontPageNumber + 1); }
        }
    }

    private void SetOpenAmount(float amount) {
        if (!initialized || leaves == null) { Initialize(); }
        if (!initialized) { return; }

        openAmount = Mathf.Clamp01(amount);
        ApplyBookPose();
    }

    // Use `SetTurnedLeafCount` to commit turn
    private void SetTopLeafRotateAmount(float amount) {
        if (!initialized || leaves == null) { Initialize(); }
        if (!initialized) { return; }
        if (turnedLeafCount >= leaves.Count) { return; }

        topLeafRotateAmount = Mathf.Clamp01(amount);
        ApplyBookPose();
    }

    private void SetTurnedLeafCount(int count) {
        if (!initialized || leaves == null) { Initialize(); }
        if (!initialized) { return; }
        // The highest-index leaf is the first one seen when opened
        count = Mathf.Clamp(count, 0, leaves.Count);
        if (count != turnedLeafCount) { topLeafRotateAmount = 0f; }
        turnedLeafCount = count;
        ApplyBookPose();
    }

    // The top of the closed stack is the beginning of the book.
    // Adding at the bottom lets AddMiracle append in reading order.
    private Leaf? CreateEmptyLeaf(bool atTop) {
        if (!initialized || leaves == null) { Initialize(); }
        if (!initialized) { return null; }
        if (!leafPrefab.GetComponent<Leaf>()) {
            Debug.LogError("Psalter: Leaf prefab is missing its Leaf component.", this);
            return null;
        }

        float leafHeight = leafPrefab.transform.localScale.y;
        float backCoverTop = backCover.transform.localPosition.y + backCover.transform.localScale.y / 2f;

        // Existing leaves determine the height of the new leaf's center
        int leafIndex = leaves.Count;
        float stackHeight = leafIndex * leafHeight;
        float leafCenterY = backCoverTop + stackHeight + leafHeight / 2f;
        
        GameObject newPivot = new GameObject($"LeafPivot{leafIndex}");
        newPivot.transform.SetParent(transform, false);
        Vector3 pivotPosition = closedFrontCoverPivotPosition;
        pivotPosition.y = leafCenterY;
        newPivot.transform.localPosition = pivotPosition;

        // `LeafSpawnRef` gives leaf's center in Psalter's local space
        Vector3 spawnPosition = leafSpawnRef.transform.localPosition;
        spawnPosition.y = leafCenterY;
        leafSpawnRef.transform.localPosition = spawnPosition;

        GameObject spawnedLeaf = Instantiate(leafPrefab, newPivot.transform, false);
        spawnedLeaf.transform.localPosition = spawnPosition - pivotPosition;
        
        Leaf l = spawnedLeaf.GetComponent<Leaf>();
        /*
        Appending adds a leaf at the top of the closed stack. If some
        leaves have already been turned, the new leaf precedes them, so
        include it in the turned stack without changing their identities
        */
        if (atTop) {
            if (turnedLeafCount > 0) { turnedLeafCount++; }
            else { topLeafRotateAmount = 0f; }
            leaves.Add(l);
            leafPivots.Add(newPivot.transform);
        } else {
            // Keep existing turned leaves turned; the new leaf is unturned.
            leaves.Insert(0, l);
            leafPivots.Insert(0, newPivot.transform);
            for (int i = 0; i < leafPivots.Count; i++) {
                leafPivots[i].name = $"LeafPivot{i}";
            }
        }
        UpdatePageNumbers();
        UpdateBookThickness();
        return l;
    }

    // turn to left => direction = true
    // turn to right => direction = false
    private IEnumerator AnimateTopLeafFlip(float duration, bool direction, Action callback) {
        if (!isOpen) { yield break; }
        if (!direction && turnedLeafCount == 0) { yield break; }
        if (direction && turnedLeafCount >= leaves.Count) { yield break; }
        if (animInProgress) { yield break; }
        if (leaves.Count == 0) { yield break; }

        CancelPendingGesture();

        // When turning right, make the previously turned leaf the active leaf before animating
        if (!direction) {
            SetTurnedLeafCount(turnedLeafCount - 1);
            SetTopLeafRotateAmount(1f);
        }

        float timeElapsed = 0;
        float start = (direction) ? 0f : 1f;
        float end = (direction) ? 1f : 0f;
        animInProgress = true;
        while (timeElapsed < duration) {
            float amt = Mathf.Lerp(
                start, end, timeElapsed / duration
            );
            SetTopLeafRotateAmount(amt);
            timeElapsed += Time.deltaTime;

            yield return null;
        }

        SetTopLeafRotateAmount(end);

        // When turning left, commit the turn after
        if (direction) { SetTurnedLeafCount(turnedLeafCount + 1); }
        animInProgress = false;
        callback();
    }

    private IEnumerator AnimateFrontCoverFlip(float duration, bool direction, Action callback) {
        if (direction && isOpen) { yield break; }
        if (!direction && !isOpen) { yield break; }
        if (animInProgress) { yield break; }
        CancelPendingGesture();
        float timeElapsed = 0;
        float start = (direction) ? 0f : 1;
        float end = (direction) ? 1f : 0f;
        animInProgress = true;
        while (timeElapsed < duration) {
            float amt = Mathf.Lerp(start, end, timeElapsed / duration);
            SetOpenAmount(amt);
            timeElapsed += Time.deltaTime;

            yield return null;
        }
        SetOpenAmount(end);
        animInProgress = false;
        callback();
    }
    
    ////////////// Public endpoints
    public void SetFrontCover(string title, string subtitle) {
        Canvas c = frontCoverCanvas;
        foreach (Transform child in c.transform) {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        PsalterFrontCoverContent r = Instantiate(frontCoverLayoutPrefab, c.transform).GetComponent<PsalterFrontCoverContent>();
        r.SetTitle(title);
        r.SetSubtitle(subtitle);
    }
    
    // Create a new empty leaf on top of the stack
    public void CreateEmptyLeaf() { CreateEmptyLeaf(true); }

    public void AddMiracle(BaseMiracleDefinition m) {
        if (!initialized || leaves == null) { Initialize(); }
        if (!initialized) { return; }
        if (!m) {
            Debug.LogError("Psalter: Cannot add a null Miracle.", this);
            return;
        }
        if (animInProgress) {
            Debug.LogWarning("Psalter: Cannot add a Miracle during a book animation.", this);
            return;
        }
        if (!m.graphic) {
            Debug.LogWarning("Psalter: Miracle has no graphic assigned.", this);
        }
        Leaf template = leafPrefab.GetComponent<Leaf>();
        if (!template || !template.HasMiracleLayouts()) {
            Debug.LogError("Psalter: Assign the Miracle layouts on LeafPrefab.", this);
            return;
        }

        // The last leaf's unused back becomes the next spread's left page.
        // Create a starter leaf if the book is empty (or that face is occupied).
        Leaf? left = leaves.Count == 0 ? null : leaves[0];
        if (!left || left.GetBackContent()) { left = CreateEmptyLeaf(false); }
        if (!left) { return; }

        Leaf? right = CreateEmptyLeaf(false);
        if (!right) { return; }

        // A spread is the back of a turned leaf and the front of the next leaf.
        PsalterLeafMiracleGraphic? graphic = left.SetBackMiracleGraphic(m.graphic);
        PsalterLeafMiracleInfo? info = right.SetFrontMiracleInfo(m);
        if (!graphic || !info) {
            Debug.LogError("Psalter: Could not create both Miracle pages.", this);
        } else {
            info.SetPairedGraphic(graphic);
        }
        UpdatePageNumbers();
    }

    public BaseMiracleDefinition? GetCurrentMiracle() {
        if (!isActiveAndEnabled || !initialized || leaves == null || !isOpen || animInProgress) { return null; }
        if (turnedLeafCount <= 0 || turnedLeafCount >= leaves.Count) { return null; }

        int rightIndex = leaves.Count - turnedLeafCount - 1;
        PsalterLeafMiracleInfo info = leaves[rightIndex].GetFrontContent() as PsalterLeafMiracleInfo;
        PsalterLeafMiracleGraphic graphic = leaves[rightIndex + 1].GetBackContent() as PsalterLeafMiracleGraphic;
        // Do not cast an incomplete or mismatched spread
        if (!info || !graphic || !info.Miracle || info.PairedGraphic != graphic) { return null; }
        return info.Miracle;
    }

    // Arm the selected Miracle; actual casting occurs only on completion.
    public bool TryCastCurrentMiracle() {
        BaseMiracleDefinition? miracle = GetCurrentMiracle();
        if (!miracle || !miracle.gestureDefinition || !traceRecognizer || pendingMiracle) { return false; }
        pendingMiracle = miracle;
        if (!traceRecognizer.Begin(miracle.gestureDefinition, transform, OnGestureFinished)) {
            pendingMiracle = null;
            return false;
        }
        return true;
    }

    private void OnGestureFinished(GestureResult result) {
        BaseMiracleDefinition miracle = pendingMiracle;
        pendingMiracle = null;
        if (result == GestureResult.Completed && miracle && GetCurrentMiracle() == miracle) {
            CastMiracle(miracle);
        }
    }

    private void CancelPendingGesture() {
        if (!pendingMiracle) { return; }
        pendingMiracle = null;
        if (traceRecognizer) { traceRecognizer.Cancel(); }
    }

    // Trusted compatibility endpoint for external callers that already validate gestures.
    // public bool TryCastCurrentMiracle(MiracleGesture gesture) {
    //     BaseMiracleDefinition? miracle = GetCurrentMiracle();
    //     return miracle && miracle.gesture == gesture && CastMiracle(miracle);
    // }

    public Leaf GetLeaf(int stack_index) {
        if (!initialized || leaves == null) { Initialize(); }
        if (stack_index < 0 || stack_index > leaves.Count - 1) { throw new System.ArgumentException("Invalid 'stack_index'"); }
        return leaves[stack_index];
    }
    public void SetEquipped(bool equipped) {
        if (!equipped) {
            enabled = false;

            // Ensure the Psalter is closed when unequipped
            if (initialized) {
                SetOpenAmount(0f);
            }
        } else {
            enabled = true;
        }
    }
    // Remove a leaf by its zero-based index in the closed stack
    public void RemoveLeaf(int stack_index) {
        if (!initialized || leaves == null) { Initialize(); }
        if (!initialized) { return; }
        if (stack_index < 0 || stack_index >= leaves.Count) {
            Debug.LogWarning($"RemoveLeaf: Invalid stack index {stack_index}.", this);
            return;
        }

        int topLeafIndex = leaves.Count - turnedLeafCount - 1;
        if (stack_index > topLeafIndex) { turnedLeafCount--; }
        else if (stack_index == topLeafIndex) { topLeafRotateAmount = 0f; }

        // Destroy the pivot
        GameObject removedPivot = leafPivots[stack_index].gameObject;
        removedPivot.SetActive(false);
        Destroy(removedPivot);
        leaves.RemoveAt(stack_index);
        leafPivots.RemoveAt(stack_index);

        // Update pivot names
        for (int i = stack_index; i < leafPivots.Count; i++) {
            leafPivots[i].name = $"LeafPivot{i}";
        }

        UpdatePageNumbers();

        // Keep the spawn reference at the top leaf's closed height
        // If the stack is empty, keep at the first leaf's spawn height 
        float leafHeight = leafPrefab.transform.localScale.y;
        float backCoverTop = backCover.transform.localPosition.y + backCover.transform.localScale.y / 2f;
        Vector3 spawnPosition = leafSpawnRef.transform.localPosition;
        spawnPosition.y = backCoverTop + (Mathf.Max(0, leaves.Count - 1) + 0.5f) * leafHeight;
        leafSpawnRef.transform.localPosition = spawnPosition;

        UpdateBookThickness();
    }

    // Open the Psalter's front cover
    public void Open(float duration, Action onAnimComplete) { StartCoroutine(AnimateFrontCoverFlip(duration, true, onAnimComplete)); }
    // Close the Psalter's front cover
    public void Close(float duration, Action onAnimComplete) { StartCoroutine(AnimateFrontCoverFlip(duration, false, onAnimComplete)); }
    // Turn to next page
    public void NextPage(float duration, Action onAnimComplete) { StartCoroutine(AnimateTopLeafFlip(duration, true, onAnimComplete)); }
    // Return to previous page
    public void PreviousPage(float duration, Action onAnimComplete) { StartCoroutine(AnimateTopLeafFlip(duration, false, onAnimComplete)); }
    
    // MonoBehavior specifics
    void Awake() {
        Initialize();

        if (!initialized) { return; }

        SetFrontCover("Psalterium", "Ordo Benedictinus");

        if (testMiracles != null) {
            foreach (BaseMiracleDefinition m in testMiracles) {
                AddMiracle(m);
            }
        }

        if (leaves.Count >= 2) {
            SetTurnedLeafCount(1);
        }
    }
    void OnEnable() {
        if (initialized) { ApplyBookPose(); }
        BindAction(openAction, OnOpenPerformed);
        BindAction(closeAction, OnClosePerformed);
        BindAction(nextPageAction, OnNextPagePerformed);
        BindAction(previousPageAction, OnPreviousPagePerformed);
        BindAction(castAction, OnCastPerformed);
    }

    void OnDisable() {
        CancelPendingGesture();
        UnbindAction(openAction, OnOpenPerformed);
        UnbindAction(closeAction, OnClosePerformed);
        UnbindAction(nextPageAction, OnNextPagePerformed);
        UnbindAction(previousPageAction, OnPreviousPagePerformed);
        UnbindAction(castAction, OnCastPerformed);
        ClearActiveEffect();
        if (animInProgress) {
            StopAllCoroutines();
            openAmount = openAmount >= 0.5f ? 1f : 0f;
            if (topLeafRotateAmount >= 0.5f && leaves != null && turnedLeafCount < leaves.Count) {
                turnedLeafCount++;
            }
            topLeafRotateAmount = 0f;
            animInProgress = false;
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        
    }

    // Update is called once per frame
    void Update() {
        if (pendingMiracle && GetCurrentMiracle() != pendingMiracle) { CancelPendingGesture(); }
    }
}
