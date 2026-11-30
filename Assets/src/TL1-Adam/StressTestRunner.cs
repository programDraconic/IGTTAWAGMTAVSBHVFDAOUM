using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Stress-test tooling, kept OUT of the main runner. Put this in a dedicated
// stress scene (or on a debug object), never in RuntimeEnvironment.
public class StressTestRunner : MonoBehaviour
{
    [SerializeField] private GameObject stressPrefab;        // the StressDummy PREFAB
    [SerializeField] private TMP_Text numberOfObjectsViewer;
    [SerializeField] private TMP_Text fpsCounter;
    [SerializeField] private bool autoStart = false;
    [SerializeField] private int targetFps = 60;             // stop once fps drops to this...
    [SerializeField] private int minObjects = 20;            // ...and at least this many exist
    [SerializeField] private int spawnPerFrame = 1;
    [SerializeField] private float spawnRadius = 8f;
    [SerializeField] private float fpsSampleSeconds = 0.25f;
    [SerializeField] private bool uncapFrameRate = true;
    [SerializeField] private bool showDebugGui = true;

    private readonly List<GameObject> spawned = new List<GameObject>();
    private bool running;
    private bool haveFps;
    private int currentFps;
    private float fpsTimer;
    private int fpsFrames;
    private int prevVSync;
    private int prevTargetFrameRate;

    void Start()
    {
        if (autoStart) StartStressTest();
        RefreshHud();
    }

    void Update()
    {
        SampleFps();
        UpdateStressTest();
    }

    public void StartStressTest()
    {
        if (stressPrefab == null)
        {
            Debug.LogWarning("StressTestRunner: assign the StressDummy prefab.");
            return;
        }
        if (running) return;

        if (uncapFrameRate)
        {
            prevVSync = QualitySettings.vSyncCount;
            prevTargetFrameRate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }
        running = true;
    }

    public void StopStressTest()
    {
        if (!running) return;
        running = false;

        if (uncapFrameRate)
        {
            QualitySettings.vSyncCount = prevVSync;
            Application.targetFrameRate = prevTargetFrameRate;
        }
    }

    public void ClearSpawned()
    {
        for (int i = 0; i < spawned.Count; i++)
            if (spawned[i] != null) Destroy(spawned[i]);
        spawned.Clear();
        RefreshHud();
    }

    void SampleFps()
    {
        fpsTimer += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsTimer < fpsSampleSeconds) return;

        currentFps = Mathf.RoundToInt(fpsFrames / fpsTimer);
        haveFps = true;
        fpsTimer = 0f;
        fpsFrames = 0;
        RefreshHud();
    }

    void UpdateStressTest()
    {
        if (!running) return;

        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner == null || !runner.Session.CurrentState.RunsSimulation) return;   // only while Playing

        if (haveFps && currentFps <= targetFps && spawned.Count >= minObjects)
        {
            Debug.Log("Stress test stopped: " + spawned.Count + " objects at ~" + currentFps + " fps.");
            StopStressTest();
            return;
        }

        for (int i = 0; i < spawnPerFrame; i++) SpawnOne();
        RefreshHud();
    }

    void SpawnOne()
    {
        Vector3 pos = transform.position + (Vector3)(Random.insideUnitCircle * spawnRadius);
        spawned.Add(Instantiate(stressPrefab, pos, Quaternion.identity));
    }

    void RefreshHud()
    {
        if (numberOfObjectsViewer != null)
            numberOfObjectsViewer.SetText("{0}", spawned.Count);
        if (fpsCounter != null && haveFps)
            fpsCounter.SetText("fps: {0}", currentFps);
    }

    void OnDestroy()
    {
        StopStressTest();
    }

    void OnGUI()
    {
        if (!showDebugGui || stressPrefab == null) return;

        if (GUI.Button(new Rect(20, 90, 160, 30), "Spawn 100"))
        {
            for (int i = 0; i < 100; i++) SpawnOne();
            RefreshHud();
        }
        if (GUI.Button(new Rect(20, 130, 160, 30), running ? "Stop stress test" : "Start stress test"))
        {
            if (running) StopStressTest(); else StartStressTest();
        }
        if (GUI.Button(new Rect(20, 170, 160, 30), "Clear spawned"))
            ClearSpawned();
    }
}
