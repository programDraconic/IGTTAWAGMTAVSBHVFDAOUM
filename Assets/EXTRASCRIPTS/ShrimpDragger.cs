using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Click and drag any physics object in the scene (the menu shrimp) with the mouse.
// Hold the left button on a shrimp to grab it, move to drag it, release to let go.
// It keeps its speed on release, so you can fling shrimp around.
//
// Put it on any object in the main menu scene (the ShrimpSpawner object is fine).
// Only objects with a Rigidbody2D can be grabbed; the invisible walls can't.
public class ShrimpDragger : MonoBehaviour
{
    [SerializeField] private Camera menuCamera;            // leave empty to use the main camera
    [SerializeField] private LayerMask draggableLayers = ~0;

    [Header("Feel")]
    [SerializeField] private float maxForce = 1500f;       // how hard it pulls (higher = stiffer, can shove the pile)
    [SerializeField, Range(0f, 1f)] private float damping = 0.7f;   // lower = bouncier, higher = smoother
    [SerializeField] private float frequency = 5f;         // how quickly it follows the mouse

    private TargetJoint2D joint;

    void Start()
    {
        if (menuCamera == null) menuCamera = Camera.main;
        if (menuCamera == null)
        {
            Debug.LogWarning("ShrimpDragger: no camera found (assign one, or tag one MainCamera).");
            enabled = false;
        }
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 screen = mouse.position.ReadValue();
        Vector2 world = menuCamera.ScreenToWorldPoint(screen);

        if (mouse.leftButton.wasPressedThisFrame)
            TryGrab(world);
        else if (mouse.leftButton.wasReleasedThisFrame)
            Release();

        if (joint != null)
            joint.target = world;
    }

    private void TryGrab(Vector2 world)
    {
        // Don't grab through a button or other clickable UI (like the logo button).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Collider2D hit = Physics2D.OverlapPoint(world, draggableLayers);
        if (hit == null) return;

        Rigidbody2D body = hit.attachedRigidbody;
        if (body == null || body.bodyType != RigidbodyType2D.Dynamic) return;

        joint = body.gameObject.AddComponent<TargetJoint2D>();
        joint.autoConfigureTarget = false;
        joint.anchor = body.transform.InverseTransformPoint(world);   // hold it where you clicked
        joint.target = world;
        joint.maxForce = maxForce;
        joint.dampingRatio = damping;
        joint.frequency = frequency;
    }

    private void Release()
    {
        if (joint != null) Destroy(joint);
        joint = null;
    }

    void OnDisable()
    {
        Release();
    }
}