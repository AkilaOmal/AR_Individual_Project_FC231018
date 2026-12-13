////using UnityEngine;

////public class ModuleManager : MonoBehaviour
////{
////    [SerializeField] PlacementController placement;
////    [SerializeField] BaseModule[] modulePrefabs; // index 0..4
////    BaseModule current;
////    int pendingIndex = -1;

////    void OnEnable() => placement.OnPlacePoseChosen += HandlePlace;
////    void OnDisable() => placement.OnPlacePoseChosen -= HandlePlace;

////    public void SelectModule(int index)
////    {
////        if (current) { current.OnHidden(); Destroy(current.gameObject); }
////        pendingIndex = index;
////        placement.PlacementEnabled = true;   // wait for user to tap a plane
////    }

////    void HandlePlace(Pose pose)
////    {
////        if (pendingIndex < 0) return;
////        current = Instantiate(modulePrefabs[pendingIndex], pose.position, pose.rotation);
////        current.OnShown();
////        placement.PlacementEnabled = false;
////        pendingIndex = -1;
////    }

////    public void ResetCurrent() { if (current) current.ResetModule(); }
////    public void BackToMenu() { if (current) { Destroy(current.gameObject); current = null; } }
////}using System;
//using UnityEngine;
//using System;
//using UnityEngine;

//public class ModuleManager : MonoBehaviour
//{
//    [SerializeField] PlacementController placement;
//    [SerializeField] BaseModule[] modulePrefabs;   // index 0..4

//    public BaseModule Current { get; private set; } = -1;
//    public event Action OnSelectionStarted;   // user picked a module, waiting for placement
//    public event Action OnModulePlaced;       // module appeared in the world
//    public event Action OnReturnedToMenu;

//    int pendingIndex = -1;

//    void Awake()
//    {
//        if (placement == null) placement = FindFirstObjectByType<PlacementController>();
//        if (placement == null) Debug.LogError("ModuleManager: no PlacementController found.", this);
//    }

//    void OnEnable() { if (placement != null) placement.OnPlacePoseChosen += HandlePlace; }
//    void OnDisable() { if (placement != null) placement.OnPlacePoseChosen -= HandlePlace; }

//    public void SelectModule(int index)
//    {
//        if (index < 0 || index >= modulePrefabs.Length || modulePrefabs[index] == null)
//        {
//            Debug.LogWarning($"Module {index + 1} is not assigned yet.");
//            return;
//        }
//        DestroyCurrent();
//        pendingIndex = index;
//        placement.PlacementEnabled = true;
//        OnSelectionStarted?.Invoke();
//    }

//    void HandlePlace(Pose pose)
//    {
//        if (pendingIndex < 0) return;
//        Current = Instantiate(modulePrefabs[pendingIndex], pose.position, pose.rotation);
//        CurrentIndex = pendingIndex;
//        Current.OnShown();
//        placement.PlacementEnabled = false;
//        pendingIndex = -1;
//        OnModulePlaced?.Invoke();
//    }

//    public void ResetCurrent() { if (Current) Current.ResetModule(); }

//    public void BackToMenu()
//    {
//        DestroyCurrent();
//        pendingIndex = -1;
//        placement.PlacementEnabled = false;
//        OnReturnedToMenu?.Invoke();
//    }

//    void DestroyCurrent()
//    {
//        if (Current) { Current.OnHidden(); Destroy(Current.gameObject); Current = null; }
//        CurrentIndex = -1;
//    }
//}
using System;
using UnityEngine;

public class ModuleManager : MonoBehaviour
{
    [SerializeField] private PlacementController placement;
    [SerializeField] private BaseModule[] modulePrefabs;   // index 0..4

    public BaseModule Current { get; private set; }
    public int CurrentIndex { get; private set; } = -1;

    public event Action OnSelectionStarted;
    public event Action OnModulePlaced;
    public event Action OnReturnedToMenu;

    private int pendingIndex = -1;
    private Vector3 placedScale;
    private float scaleMultiplier = 1f;

    private const float MinScaleMultiplier = 0.25f;
    private const float MaxScaleMultiplier = 4f;
    private const float ScrollScaleStep = 1.1f;

    private void Awake()
    {
        if (placement == null)
            placement = FindFirstObjectByType<PlacementController>();

        if (placement == null)
            Debug.LogError("ModuleManager: no PlacementController found.", this);
    }

    private void OnEnable()
    {
        if (placement != null) placement.OnPlacePoseChosen += HandlePlace;
    }

    private void OnDisable()
    {
        if (placement != null) placement.OnPlacePoseChosen -= HandlePlace;
    }

    private void Update()
    {
        if (Current == null) return;

#if UNITY_EDITOR
        float scroll = Input.mouseScrollDelta.y;
        if (!Mathf.Approximately(scroll, 0f))
            ScaleCurrent(Mathf.Pow(ScrollScaleStep, scroll));
#else
        if (Input.touchCount != 2) return;

        Touch first = Input.GetTouch(0);
        Touch second = Input.GetTouch(1);
        if (first.phase != TouchPhase.Moved && second.phase != TouchPhase.Moved)
            return;
        if (IsStartingOrEnding(first) || IsStartingOrEnding(second))
            return;

        float previousDistance = Vector2.Distance(first.position - first.deltaPosition,
            second.position - second.deltaPosition);
        float currentDistance = Vector2.Distance(first.position, second.position);
        if (previousDistance > 1f && currentDistance > 1f)
            ScaleCurrent(currentDistance / previousDistance);
#endif
    }

#if !UNITY_EDITOR
    private static bool IsStartingOrEnding(Touch touch)
    {
        return touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Ended ||
            touch.phase == TouchPhase.Canceled;
    }
#endif

    private void ScaleCurrent(float factor)
    {
        scaleMultiplier = Mathf.Clamp(scaleMultiplier * factor, MinScaleMultiplier, MaxScaleMultiplier);
        Current.transform.localScale = placedScale * scaleMultiplier;
    }

    public void SelectModule(int index)
    {
        if (index < 0 || index >= modulePrefabs.Length || modulePrefabs[index] == null)
        {
            Debug.LogWarning("Module " + (index + 1) + " is not assigned yet.");
            return;
        }

        DestroyCurrent();
        pendingIndex = index;
        placement.PlacementEnabled = true;

        if (OnSelectionStarted != null) OnSelectionStarted();
    }

    private void HandlePlace(Pose pose)
    {
        if (pendingIndex < 0) return;     // nothing waiting
        if (Current != null) return;      // already placed

        Current = Instantiate(modulePrefabs[pendingIndex], pose.position, pose.rotation);
        CurrentIndex = pendingIndex;
        Current.OnShown();
        placedScale = Current.transform.localScale;
        scaleMultiplier = 1f;

        placement.PlacementEnabled = false;
        pendingIndex = -1;

        if (OnModulePlaced != null) OnModulePlaced();
    }

    public void ResetCurrent()
    {
        if (Current != null) Current.ResetModule();
    }

    public void BackToMenu()
    {
        DestroyCurrent();
        pendingIndex = -1;
        if (placement != null) placement.PlacementEnabled = false;

        if (OnReturnedToMenu != null) OnReturnedToMenu();
    }

    private void DestroyCurrent()
    {
        if (Current != null)
        {
            Current.OnHidden();
            Destroy(Current.gameObject);
            Current = null;
        }
        CurrentIndex = -1;
    }
}
