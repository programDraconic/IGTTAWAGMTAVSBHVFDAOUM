using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Main menu toy: each click on the logo button drops a few shrimp from above the
// screen. They fall, collide and pile up at the bottom. Put this on an empty
// GameObject in the main menu scene and point the logo button's On Click at
// SpawnShrimp().
//
// It also builds invisible walls (floor and left/right sides) just outside the
// camera view so shrimp pile up on screen instead of falling away or sliding off.
public class MenuShrimpSpawner : MonoBehaviour
{
    [Header("Shrimp")]
    [SerializeField] private GameObject shrimpPrefab;       // the prefab asset (see setup notes)
    [SerializeField] private int shrimpPerClick = 5;
    [SerializeField] private float secondsBetweenShrimp = 0.06f;   // staggers a burst so it looks like rain
    [SerializeField] private int maxShrimp = 150;           // oldest ones are removed past this
    [SerializeField] private Vector2 sizeRange = new Vector2(0.8f, 1.2f);   // random size multiplier
    [SerializeField] private float maxSpin = 180f;          // random spin in degrees per second
    [SerializeField] private float spawnHeightAboveScreen = 1.5f;
    [SerializeField] private float sideMargin = 0.5f;       // keeps spawns off the very edges

    [Header("Walls (invisible)")]
    [SerializeField] private Camera menuCamera;             // leave empty to use the main camera
    [SerializeField] private bool buildFloor = true;
    [SerializeField] private bool buildSideWalls = true;
    [SerializeField] private float floorRaise = 0f;         // lift the floor above the bottom edge if shrimp look sunk

    private const float WallThickness = 2f;

    private readonly Queue<GameObject> spawned = new Queue<GameObject>();
    private Transform floor, leftWall, rightWall;
    private int lastScreenWidth, lastScreenHeight;

    void Start()
    {
        if (menuCamera == null) menuCamera = Camera.main;

        if (menuCamera == null || !menuCamera.orthographic)
        {
            Debug.LogWarning("MenuShrimpSpawner: needs an Orthographic camera (assign it, or tag one MainCamera).");
            enabled = false;
            return;
        }

        BuildWalls();
        LayoutWalls();
    }

    void Update()
    {
        // The window can be resized: keep the walls on the screen edges.
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            LayoutWalls();
    }

    // Wire the logo button's On Click to this.
    public void SpawnShrimp()
    {
        if (shrimpPrefab == null)
        {
            Debug.LogWarning("MenuShrimpSpawner: assign the shrimp prefab.");
            return;
        }
        if (!enabled) return;

        StartCoroutine(SpawnBurst());
    }

    // Optional: wire to a button to clear the pile.
    public void ClearShrimp()
    {
        while (spawned.Count > 0)
        {
            GameObject shrimp = spawned.Dequeue();
            if (shrimp != null) Destroy(shrimp);
        }
    }

    private IEnumerator SpawnBurst()
    {
        for (int i = 0; i < shrimpPerClick; i++)
        {
            SpawnOne();
            if (secondsBetweenShrimp > 0f) yield return new WaitForSeconds(secondsBetweenShrimp);
        }
    }

    private void SpawnOne()
    {
        float halfH = menuCamera.orthographicSize;
        float halfW = halfH * menuCamera.aspect;
        Vector3 center = menuCamera.transform.position;

        float x = center.x + Random.Range(-halfW + sideMargin, halfW - sideMargin);
        float y = center.y + halfH + spawnHeightAboveScreen;

        GameObject shrimp = Instantiate(shrimpPrefab, new Vector3(x, y, 0f),
                                        Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));

        float size = Random.Range(sizeRange.x, sizeRange.y);
        shrimp.transform.localScale *= size;

        Rigidbody2D body = shrimp.GetComponent<Rigidbody2D>();
        if (body != null)
            body.angularVelocity = Random.Range(-maxSpin, maxSpin);

        spawned.Enqueue(shrimp);
        while (spawned.Count > maxShrimp)
        {
            GameObject oldest = spawned.Dequeue();
            if (oldest != null) Destroy(oldest);
        }
    }

    // ---------- Walls ----------

    private void BuildWalls()
    {
        if (buildFloor) floor = CreateWall("ShrimpFloor");
        if (buildSideWalls)
        {
            leftWall = CreateWall("ShrimpWallLeft");
            rightWall = CreateWall("ShrimpWallRight");
        }
    }

    private Transform CreateWall(string wallName)
    {
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(transform, false);
        wall.AddComponent<BoxCollider2D>();
        return wall.transform;
    }

    private void LayoutWalls()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        float halfH = menuCamera.orthographicSize;
        float halfW = halfH * menuCamera.aspect;
        Vector3 c = menuCamera.transform.position;

        // Tall enough to cover from below the floor to above the spawn height.
        float wallHeight = halfH * 2f + spawnHeightAboveScreen * 2f + 20f;

        if (floor != null)
        {
            floor.position = new Vector3(c.x, c.y - halfH - WallThickness * 0.5f + floorRaise, 0f);
            floor.GetComponent<BoxCollider2D>().size = new Vector2(halfW * 2f + WallThickness * 2f, WallThickness);
        }
        if (leftWall != null)
        {
            leftWall.position = new Vector3(c.x - halfW - WallThickness * 0.5f, c.y, 0f);
            leftWall.GetComponent<BoxCollider2D>().size = new Vector2(WallThickness, wallHeight);
        }
        if (rightWall != null)
        {
            rightWall.position = new Vector3(c.x + halfW + WallThickness * 0.5f, c.y, 0f);
            rightWall.GetComponent<BoxCollider2D>().size = new Vector2(WallThickness, wallHeight);
        }
    }
}