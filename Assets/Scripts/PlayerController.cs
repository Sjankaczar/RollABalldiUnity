using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
 // Rigidbody of the player.
 private Rigidbody rb; 

 // Variable to keep track of collected "PickUp" objects.
 private int count;

 // Movement along X and Y axes.
 private float movementX;
 private float movementY;

 // Speed at which the player moves.
 public float speed = 10f;

 // Speed used while automatically moving toward a clicked position.
 public float clickMoveSpeed = 12f;

 // Distance (horizontal) at which the player counts as having arrived.
 public float arriveThreshold = 0.5f;

 // Current destination from a click, and whether we are moving toward one.
 private Vector3 targetPosition;
 private bool hasTarget;

 // Flag marker shown at the clicked position, and cached references.
 private Transform flag;
 private Camera mainCamera;
 private Transform groundRoot;
 private float floorHeight;

 // Temporary blockade wall spawned by right-click.
 public float wallLifetime = 2f;
 public float wallWidth = 4f;
 public float wallHeight = 2f;
 public float wallThickness = 0.2f;
 private GameObject wall;
 private Material wallMaterial;

 // Runtime UI that shows the count and the win/lose screen.
 private GameUI ui;

 // Number of pickups required to win.
 private const int TotalPickups = 12;

 // Stops input and movement once the run has ended.
 private bool gameOver;

 // Start is called before the first frame update.
 void Start()
    {
 // Get and store the Rigidbody component attached to the player.
        rb = GetComponent<Rigidbody>();

 // Initialize count to zero.
        count = 0;

 // Create the runtime UI and show the initial count.
        ui = FindFirstObjectByType<GameUI>();
        if (ui == null)
            ui = new GameObject("GameUI").AddComponent<GameUI>();

        SetCountText();

 // Cache the camera and the ground hierarchy, then build the hidden flag marker.
        mainCamera = Camera.main;
        GameObject groundObject = GameObject.Find("Ground");
        groundRoot = groundObject != null ? groundObject.transform : null;
        floorHeight = groundRoot != null ? groundRoot.position.y : 0f;
        CreateFlag();
    }
 
 // This function is called when a move input is detected.
 void OnMove(InputValue movementValue)
    {
 // Convert the input value into a Vector2 for movement.
        Vector2 movementVector = movementValue.Get<Vector2>();

 // Store the X and Y components of the movement.
        movementX = movementVector.x; 
        movementY = movementVector.y; 
    }

 // Update handles left-click movement and right-click wall placement.
 void Update()
    {
        if (gameOver)
            return;

        if (Mouse.current == null)
            return;

 // Ignore clicks that land on UI elements (buttons, text, etc.).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

 // Right click spawns the temporary blockade wall.
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryPlaceWall();
            return;
        }

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        Vector3 groundPoint;
        if (TryGetGroundPoint(out groundPoint))
            SetDestination(groundPoint);
    }

 // Returns true and the world point when the cursor is over the flat floor.
 bool TryGetGroundPoint(out Vector3 point)
    {
        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

 // Only accept flat surfaces at floor level so obstacles above the ground are ignored.
        if (Physics.Raycast(ray, out hit, 1000f)
            && IsGround(hit)
            && hit.normal.y > 0.5f
            && hit.point.y <= floorHeight + 0.5f)
        {
            point = hit.point;
            return true;
        }

        point = Vector3.zero;
        return false;
    }

 // Returns true when the hit collider belongs to the ground or one of its children.
 bool IsGround(RaycastHit hit)
    {
        if (groundRoot == null)
            return true;

        return hit.collider.transform == groundRoot || hit.collider.transform.IsChildOf(groundRoot);
    }

 // Places the flag at the clicked position and starts moving toward it.
 void SetDestination(Vector3 point)
    {
        targetPosition = point;
        hasTarget = true;

        if (flag != null)
        {
            flag.position = point;
            flag.gameObject.SetActive(true);
        }
    }

 // Spawns one temporary wall at the clicked point, perpendicular to the enemy's facing.
 void TryPlaceWall()
    {
        Vector3 point;
        if (!TryGetGroundPoint(out point))
            return;

 // Keep only one wall at a time, replacing the previous one if still alive.
        if (wall != null)
            Destroy(wall);

 // The wall's broad side faces the enemy, so it blocks their path forward.
        Vector3 enemyForward = Vector3.forward;
        EnemyMovement enemy = FindFirstObjectByType<EnemyMovement>();
        if (enemy != null)
        {
            enemyForward = enemy.transform.forward;
            enemyForward.y = 0f;
        }
        if (enemyForward.sqrMagnitude < 0.001f)
            enemyForward = Vector3.forward;
        enemyForward.Normalize();

        GameObject newWall = new GameObject("BlockadeWall");
        newWall.transform.position = point + Vector3.up * (wallHeight * 0.5f);
        newWall.transform.rotation = Quaternion.LookRotation(enemyForward, Vector3.up);

        BoxCollider wallCollider = newWall.AddComponent<BoxCollider>();
        wallCollider.center = Vector3.zero;
        wallCollider.size = new Vector3(wallWidth, wallHeight, wallThickness);

 // Carve the navmesh so the NavMeshAgent enemy routes around the wall.
        NavMeshObstacle obstacle = newWall.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.zero;
        obstacle.size = new Vector3(wallWidth, wallHeight, wallThickness);
        obstacle.carving = true;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Visual";
        visual.transform.SetParent(newWall.transform, false);
        visual.transform.localScale = new Vector3(wallWidth, wallHeight, wallThickness);

 // The root already has the collider, so remove the primitive's own collider.
        Collider visualCollider = visual.GetComponent<Collider>();
        visualCollider.enabled = false;
        Destroy(visualCollider);

        if (wallMaterial == null)
            wallMaterial = CreateMaterial(new Color(0f, 0.9f, 1f), new Color(0f, 0.9f, 1f), 2f);
        if (wallMaterial != null)
            visual.GetComponent<Renderer>().sharedMaterial = wallMaterial;

        wall = newWall;
        Destroy(newWall, wallLifetime);
    }

 // FixedUpdate is called once per fixed frame-rate frame.
 void FixedUpdate() 
    {
        if (gameOver)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

 // While a destination is set, drive the player toward it instead of keyboard input.
        if (hasTarget)
        {
            Vector3 toTarget = targetPosition - rb.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance <= arriveThreshold)
            {
 // Stop at the destination and hide the flag.
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                hasTarget = false;
                if (flag != null)
                    flag.gameObject.SetActive(false);
            }
            else
            {
                Vector3 velocity = (toTarget / distance) * clickMoveSpeed;
                rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
            }

            return;
        }

 // Create a 3D movement vector using the X and Y inputs.
        Vector3 movement = new Vector3 (movementX, 0.0f, movementY);

 // Apply force to the Rigidbody to move the player.
        rb.AddForce(movement * speed); 
    }

 // Builds a simple flag marker once; it stays hidden until a destination is clicked.
 void CreateFlag()
    {
        GameObject root = new GameObject("MoveFlag");

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(root.transform, false);
        pole.transform.localScale = new Vector3(0.06f, 1f, 0.06f);
        pole.transform.localPosition = new Vector3(0f, 1f, 0f);
        Destroy(pole.GetComponent<Collider>());

        GameObject cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cloth.name = "Cloth";
        cloth.transform.SetParent(root.transform, false);
        cloth.transform.localScale = new Vector3(0.5f, 0.3f, 0.03f);
        cloth.transform.localPosition = new Vector3(0.25f, 1.75f, 0f);
        Destroy(cloth.GetComponent<Collider>());

        Material poleMaterial = CreateMaterial(new Color(0.03f, 0.06f, 0.04f));
        Material clothMaterial = CreateMaterial(new Color(0f, 1f, 0.4f), new Color(0f, 1f, 0.4f), 2.5f);
        if (poleMaterial != null)
            pole.GetComponent<Renderer>().sharedMaterial = poleMaterial;
        if (clothMaterial != null)
            cloth.GetComponent<Renderer>().sharedMaterial = clothMaterial;

        flag = root.transform;
        flag.gameObject.SetActive(false);
    }

 // Creates a simple lit material that works with the URP shader.
 Material CreateMaterial(Color color, Color? emission = null, float emissionIntensity = 1f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return null;

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        if (emission.HasValue && emissionIntensity > 0f && material.HasProperty("_EmissionColor"))
        {
            Color glow = emission.Value;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",
                new Color(glow.r * emissionIntensity, glow.g * emissionIntensity, glow.b * emissionIntensity, 1f));
        }

        return material;
    }

 
 void OnTriggerEnter(Collider other) 
    {
        if (gameOver)
            return;

 // Check if the object the player collided with has the "PickUp" tag.
 if (other.gameObject.CompareTag("PickUp")) 
        {
 // Deactivate the collided object (making it disappear).
            other.gameObject.SetActive(false);

 // Increment the count of "PickUp" objects collected.
            count = count + 1;

 // Update the count display.
            SetCountText();
        }
    }

 // Function to update the displayed count of "PickUp" objects collected.
 void SetCountText() 
    {
 // Update the runtime count readout.
        if (ui != null)
            ui.SetCount(count, TotalPickups);

 // Check if the count has reached the win condition.
 if (count >= TotalPickups)
        {
            gameOver = true;
            hasTarget = false;
            if (flag != null)
                flag.gameObject.SetActive(false);

            if (ui != null)
                ui.ShowWin(count, TotalPickups);

 // Destroy the enemy so it cannot interfere with the end screen.
            EnemyMovement enemy = FindFirstObjectByType<EnemyMovement>();
            if (enemy != null)
                Destroy(enemy.gameObject);
        }
    }

private void OnCollisionEnter(Collision collision)
{
 if (collision.gameObject.CompareTag("Enemy") && !gameOver)
    {
        gameOver = true;
        hasTarget = false;
        if (flag != null)
            flag.gameObject.SetActive(false);

        if (ui != null)
            ui.ShowLose(count, TotalPickups);

 // Destroy the player; the UI was created separately so it survives.
        Destroy(gameObject); 
    }

}


}
