using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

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

 // UI text component to display count of "PickUp" objects collected.
 public TextMeshProUGUI countText;

 // UI object to display winning text.
 public GameObject winTextObject;

 // Start is called before the first frame update.
 void Start()
    {
 // Get and store the Rigidbody component attached to the player.
        rb = GetComponent<Rigidbody>();

 // Initialize count to zero.
        count = 0;

 // Update the count display.
        SetCountText();

 // Initially set the win text to be inactive.
        winTextObject.SetActive(false);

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

 // Update checks for a left mouse click on the ground each frame.
 void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return;

 // Ignore clicks that land on UI elements (buttons, text, etc.).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;

 // Only accept flat surfaces at floor level so obstacles above the ground are ignored.
        if (Physics.Raycast(ray, out hit, 1000f)
            && IsGround(hit)
            && hit.normal.y > 0.5f
            && hit.point.y <= floorHeight + 0.5f)
            SetDestination(hit.point);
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

 // FixedUpdate is called once per fixed frame-rate frame.
 void FixedUpdate() 
    {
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

        Material poleMaterial = CreateMaterial(new Color(0.25f, 0.25f, 0.28f));
        Material clothMaterial = CreateMaterial(new Color(0.9f, 0.15f, 0.15f));
        if (poleMaterial != null)
            pole.GetComponent<Renderer>().sharedMaterial = poleMaterial;
        if (clothMaterial != null)
            cloth.GetComponent<Renderer>().sharedMaterial = clothMaterial;

        flag = root.transform;
        flag.gameObject.SetActive(false);
    }

 // Creates a simple lit material that works with the URP shader.
 Material CreateMaterial(Color color)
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

        return material;
    }

 
 void OnTriggerEnter(Collider other) 
    {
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
 // Update the count text with the current count.
        countText.text = "Count: " + count.ToString();

 // Check if the count has reached or exceeded the win condition.
 if (count >= 12)
        {
 // Display the win text.
            winTextObject.SetActive(true);

 // Destroy the enemy GameObject.
            Destroy(GameObject.FindGameObjectWithTag("Enemy"));
        }
    }

private void OnCollisionEnter(Collision collision)
{
 if (collision.gameObject.CompareTag("Enemy"))
    {
 // Destroy the current object
        Destroy(gameObject); 
 
 // Update the winText to display "You Lose!"
        winTextObject.gameObject.SetActive(true);
        winTextObject.GetComponent<TextMeshProUGUI>().text = "You Lose!";
 
    }

}


}
